import { useEffect, useMemo, useState } from 'react';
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
import { MobileEditorFab } from '../../../shared/components/MobileEditorFab';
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

  const load = async () => {
    setLoading(true);
    setError('');
    try {
      const data = await getOverpayments(mortgageId);
      setOverpayments(data);
    } catch (err) {
      setError((err as ApiError).message || t('common.error'));
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    let isActive = true;
    const loadInitial = async () => {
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
    void loadInitial();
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
      await load();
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

      {!loading && (
        <MobileEditorFab
          isEditMode={isEditMode}
          saving={saving}
          hasUnsavedChanges={hasUnsavedChanges}
          onEnterEditMode={handleEnterEditMode}
          onDiscard={handleDiscard}
          onSave={handleSave}
          onAdd={() => setShowAddModal(true)}
          addAriaLabel={t('mortgage.overpayment.addModal.title')}
        />
      )}

      {showAddModal && (
        <AddOverpaymentModal
          mortgageId={mortgageId}
          onSuccess={() => { setShowAddModal(false); load(); onSuccess(); }}
          onCancel={() => setShowAddModal(false)}
        />
      )}
    </div>
  );
}
