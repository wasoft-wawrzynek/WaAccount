import { useEffect, useMemo, useState } from 'react';
import { createPortal } from 'react-dom';
import { useTranslation } from 'react-i18next';
import {
  deleteOverpayment,
  getOverpayments,
  updateOverpayment
} from '../../../../../api/mortgage/endpoints';
import type { Overpayment } from '../../../../../api/mortgage/models';
import type { ApiError } from '../../../../../api';
import { EditorViewHeader } from '../../../shared/components/EditorViewHeader';
import { ErrorAlert, LoadingSpinner } from '../../../shared/components/EditorCommon';
import { fromInputDateToIso } from '../../../shared/helpers';
import {
  cloneOverpaymentDraft,
  hasOverpaymentsDraftChanges,
  mapOverpaymentsToDraftRows,
  type EditableOverpayment
} from './helpers';
import { OverpaymentsTable } from './OverpaymentsTable';
import { AddOverpaymentModal } from './AddOverpaymentModal';

interface Props {
  mortgageId: number;
  onBack: () => void;
  onSuccess: () => void;
  hideBackButton?: boolean;
}

export function OverpaymentsView({ mortgageId, onBack, onSuccess, hideBackButton = false }: Props) {
  const { t } = useTranslation();
  const [overpayments, setOverpayments] = useState<Overpayment[] | null>(null);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [isEditMode, setIsEditMode] = useState(false);
  const [showAddModal, setShowAddModal] = useState(false);
  const [error, setError] = useState('');
  const [baselineRows, setBaselineRows] = useState<EditableOverpayment[]>([]);
  const [draftRows, setDraftRows] = useState<EditableOverpayment[]>([]);

  useEffect(() => {
    let isActive = true;
    const load = async () => {
      setLoading(true);
      setError('');
      try {
        const data = await getOverpayments(mortgageId);
        if (!isActive) return;
        setOverpayments(data);
      } catch (err) {
        if (isActive) setError((err as ApiError).message || t('common.error'));
      } finally {
        if (isActive) setLoading(false);
      }
    };
    void load();
    return () => { isActive = false; };
  }, [mortgageId, t]);

  useEffect(() => {
    if (!overpayments) return;
    const mappedRows = mapOverpaymentsToDraftRows(overpayments);
    setBaselineRows(mappedRows);
    setDraftRows(cloneOverpaymentDraft(mappedRows));
    setIsEditMode(false);
  }, [overpayments]);

  const hasUnsavedChanges = useMemo(() => hasOverpaymentsDraftChanges(baselineRows, draftRows), [baselineRows, draftRows]);

  const visibleRows = useMemo(
    () => draftRows.filter((row) => !row.isDeleted),
    [draftRows]
  );

  const handleEnterEditMode = () => { setError(''); setIsEditMode(true); };

  const handleDiscard = () => {
    setDraftRows(cloneOverpaymentDraft(baselineRows));
    setError('');
    setIsEditMode(false);
  };

  const handleAmountChange = (rowKey: string, value: string) => {
    setDraftRows((prev) => prev.map((row) => (row.key === rowKey ? { ...row, amount: value } : row)));
  };

  const handleDateChange = (rowKey: string, value: string) => {
    setDraftRows((prev) => prev.map((row) => (row.key === rowKey ? { ...row, paymentDate: value } : row)));
  };

  const handleAmountBlur = (rowKey: string) => {
    setDraftRows((prev) => prev.map((row) => {
      if (row.key !== rowKey) return row;
      const parsed = Number.parseFloat(row.amount);
      return Number.isFinite(parsed) ? { ...row, amount: parsed.toFixed(2) } : row;
    }));
  };

  const handleRemove = (rowKey: string) => {
    setDraftRows((prev) => {
      const row = prev.find((candidate) => candidate.key === rowKey);
      if (!row) return prev;
      if (row.id === null) return prev.filter((candidate) => candidate.key !== rowKey);
      return prev.map((candidate) =>
        candidate.key === rowKey ? { ...candidate, isDeleted: true } : candidate
      );
    });
  };

  const handleSave = async () => {
    const activeRows = draftRows.filter((row) => !row.isDeleted);
    if (activeRows.some((row) => !row.paymentDate)) {
      setError(t('mortgage.overpayment.validation.dateRequired'));
      return;
    }
    const invalidAmount = activeRows.some((row) => {
      const parsed = Number.parseFloat(row.amount);
      return !Number.isFinite(parsed) || parsed <= 0;
    });
    if (invalidAmount) { setError(t('mortgage.overpayment.validation.amountPositive')); return; }

    const baselineById = new Map(
      baselineRows.filter((row) => row.id !== null).map((row) => [row.id as number, row])
    );

    setSaving(true);
    setError('');
    try {
      for (const row of draftRows) {
        if (!row.isDeleted || row.id === null) continue;
        await deleteOverpayment(mortgageId, row.id);
      }
      for (const row of activeRows) {
        const parsedAmount = Number.parseFloat(row.amount);
        const payload = { amount: parsedAmount, paymentDate: fromInputDateToIso(row.paymentDate) };
        const baseline = baselineById.get(row.id as number);
        if (!baseline) continue;
        const amountChanged = Number(parsedAmount.toFixed(2)) !== Number(Number.parseFloat(baseline.amount).toFixed(2));
        const dateChanged = row.paymentDate !== baseline.paymentDate;
        if (amountChanged || dateChanged) await updateOverpayment(mortgageId, row.id as number, payload);
      }
      onSuccess();
    } catch (err) {
      setError((err as ApiError).message || t('common.error'));
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className={`space-y-5${isEditMode ? ' pb-24 md:pb-0' : ''}`}>
      <EditorViewHeader
        title={t('mortgage.overpayment.title')}
        onBack={onBack}
        hideBackButton={hideBackButton}
        isEditMode={isEditMode}
        saving={saving}
        hasUnsavedChanges={hasUnsavedChanges}
        onEnterEditMode={handleEnterEditMode}
        onDiscard={handleDiscard}
        onSave={handleSave}
        onQuickAdd={() => setShowAddModal(true)}
      />
      {loading ? (
        <LoadingSpinner />
      ) : (
        <OverpaymentsTable
          visibleRows={visibleRows}
          isEditMode={isEditMode}
          onDateChange={handleDateChange}
          onAmountChange={handleAmountChange}
          onAmountBlur={handleAmountBlur}
          onRemove={handleRemove}
        />
      )}
      <ErrorAlert message={error} />

      {/* Sticky bottom controls — mobile only */}
      {!loading && createPortal(
        isEditMode ? (
          <div className="fixed bottom-6 right-4 z-[9999] md:hidden flex flex-row items-center gap-3">
            <button
              type="button"
              onClick={handleDiscard}
              disabled={saving}
              className="h-12 w-12 inline-flex items-center justify-center rounded-2xl bg-white/80 dark:bg-dark-800/90 backdrop-blur-xl border border-red-500/20 dark:border-red-400/20 shadow-xl shadow-black/20 text-red-600 dark:text-red-400 hover:bg-red-50 dark:hover:bg-red-500/10 active:scale-95 transition-all disabled:opacity-40"
              aria-label={t('common.discard')}
            >
              <svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 18L18 6M6 6l12 12" />
              </svg>
            </button>
            <button
              type="button"
              onClick={handleSave}
              disabled={saving || !hasUnsavedChanges}
              className="h-12 w-12 inline-flex items-center justify-center rounded-2xl bg-green-600 dark:bg-green-500 shadow-xl shadow-green-600/30 dark:shadow-green-500/30 text-white active:scale-95 transition-all disabled:opacity-40"
              aria-label={t('common.save')}
            >
              {saving ? (
                <svg className="animate-spin w-5 h-5" fill="none" viewBox="0 0 24 24">
                  <circle className="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" strokeWidth="4" />
                  <path className="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4zm2 5.291A7.962 7.962 0 014 12H0c0 3.042 1.135 5.824 3 7.938l3-2.647z" />
                </svg>
              ) : (
                <svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M5 13l4 4L19 7" />
                </svg>
              )}
            </button>
          </div>
        ) : (
          <div className="fixed bottom-6 right-4 z-[9999] md:hidden flex flex-row items-center gap-3">
            <button
              type="button"
              onClick={handleEnterEditMode}
              className="h-12 w-12 inline-flex items-center justify-center rounded-2xl bg-white/80 dark:bg-dark-800/90 backdrop-blur-xl border border-primary-600/20 dark:border-primary-500/20 shadow-xl shadow-black/20 text-primary-700 dark:text-primary-400 hover:bg-primary-600/10 dark:hover:bg-primary-500/10 active:scale-95 transition-all"
              aria-label={t('common.edit')}
            >
              <svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M16.862 3.487a2.25 2.25 0 113.182 3.182L8.25 18.463 3 21l2.537-5.25L16.862 3.487z" />
              </svg>
            </button>
            <button
              type="button"
              onClick={() => setShowAddModal(true)}
              className="h-12 w-12 inline-flex items-center justify-center rounded-2xl bg-primary-600 dark:bg-primary-500 shadow-xl shadow-primary-600/30 dark:shadow-primary-500/30 text-black active:scale-95 transition-all"
              aria-label={t('mortgage.overpayment.addModal.title')}
            >
              <svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M12 4v16m8-8H4" />
              </svg>
            </button>
          </div>
        ),
        document.body
      )}

      {showAddModal && (
        <AddOverpaymentModal
          mortgageId={mortgageId}
          onSuccess={() => { setShowAddModal(false); onSuccess(); }}
          onCancel={() => setShowAddModal(false)}
        />
      )}
    </div>
  );
}
