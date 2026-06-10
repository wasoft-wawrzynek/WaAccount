
import { useEffect, useMemo, useState } from 'react';
import { createPortal } from 'react-dom';
import { useTranslation } from 'react-i18next';
import { getRateChanges, setInterestRates } from '../../../../../api/mortgage/endpoints';
import type { RateChangesResult, InterestRateChange } from '../../../../../api/mortgage/models';
import type { ApiError } from '../../../../../api';
import { EditorViewHeader } from '../../../shared/components/EditorViewHeader';
import { ErrorAlert, LoadingSpinner } from '../../../shared/components/EditorCommon';
import { toInputDate, fromInputDateToIso } from '../../../shared/helpers';
import { RateChangesTable } from './RateChangesTable';
import { AddRateChangeModal } from './AddRateChangeModal';

interface Props {
  mortgageId: number;
  onBack: () => void;
  onSuccess: () => void;
  hideBackButton?: boolean;
}

interface EditableRateRow {
  key: string;
  ratePercent: string;
  effectiveDate: string | null;
}

const normalizePercent = (value: number): string => (value * 100).toFixed(2);

const inferCadenceInMonths = (rows: EditableRateRow[]): number | null => {
  if (rows.length < 2 || !rows[0].effectiveDate || !rows[1].effectiveDate) return null;
  const first = new Date(rows[0].effectiveDate);
  const second = new Date(rows[1].effectiveDate);
  if (Number.isNaN(first.getTime()) || Number.isNaN(second.getTime())) return null;
  const monthDiff = (second.getUTCFullYear() - first.getUTCFullYear()) * 12 + (second.getUTCMonth() - first.getUTCMonth());
  return monthDiff > 0 ? monthDiff : null;
};

const mapRateChangesToRows = (source: InterestRateChange[]): EditableRateRow[] =>
  [...source]
    .sort((a, b) => new Date(a.effectiveDate).getTime() - new Date(b.effectiveDate).getTime())
    .map((item, index) => ({
      key: `existing-${item.id}-${index}`,
      ratePercent: normalizePercent(item.newWiborRate),
      effectiveDate: toInputDate(item.effectiveDate)
    }));

const toComparableNumber = (value: string): number | null => {
  const parsed = Number.parseFloat(value);
  return Number.isFinite(parsed) ? parsed : null;
};

export function RateChangesView({ mortgageId, onBack, onSuccess, hideBackButton = false }: Props) {
  const { t } = useTranslation();
  const [rateChangesResult, setRateChangesResult] = useState<RateChangesResult | null>(null);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [isEditMode, setIsEditMode] = useState(false);
  const [showAddModal, setShowAddModal] = useState(false);
  const [error, setError] = useState('');
  const [draftRows, setDraftRows] = useState<EditableRateRow[]>([]);
  const [draftFirstDate, setDraftFirstDate] = useState('');
  const [baselineRows, setBaselineRows] = useState<EditableRateRow[]>([]);
  const [baselineFirstDate, setBaselineFirstDate] = useState('');

  useEffect(() => {
    let isActive = true;
    const load = async () => {
      setLoading(true);
      setError('');
      try {
        const data = await getRateChanges(mortgageId);
        if (isActive) setRateChangesResult(data);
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
    if (!rateChangesResult) return;
    const rows = mapRateChangesToRows(rateChangesResult.rateChanges);
    const firstDate = rows[0]?.effectiveDate ?? '';
    setBaselineRows(rows);
    setBaselineFirstDate(firstDate);
    setDraftRows(rows);
    setDraftFirstDate(firstDate);
    setIsEditMode(false);
  }, [rateChangesResult]);

  const cadenceInMonths = useMemo(() => inferCadenceInMonths(baselineRows), [baselineRows]);
  const bankMargin = useMemo(() => rateChangesResult?.bankMargin ?? null, [rateChangesResult]);

  const hasUnsavedChanges = useMemo(() => {
    if (draftFirstDate !== baselineFirstDate) return true;
    if (draftRows.length !== baselineRows.length) return true;
    return draftRows.some((row, index) => {
      const baselineRow = baselineRows[index];
      return !baselineRow || toComparableNumber(row.ratePercent) !== toComparableNumber(baselineRow.ratePercent);
    });
  }, [baselineFirstDate, baselineRows, draftFirstDate, draftRows]);

  const handleRemoveRow = (rowKey: string) => {
    setDraftRows((prev) => prev.filter((row) => row.key !== rowKey));
  };

  const handleRateChange = (rowKey: string, value: string) => {
    setDraftRows((prev) => prev.map((row) => (row.key === rowKey ? { ...row, ratePercent: value } : row)));
  };

  const handleRateBlur = (rowKey: string) => {
    setDraftRows((prev) => prev.map((row) => {
      if (row.key !== rowKey) return row;
      const parsed = Number.parseFloat(row.ratePercent);
      return Number.isFinite(parsed) ? { ...row, ratePercent: parsed.toFixed(2) } : row;
    }));
  };

  const handleDiscardChanges = () => {
    setDraftRows(baselineRows);
    setDraftFirstDate(baselineFirstDate);
    setError('');
    setIsEditMode(false);
  };

  const handleEnterEditMode = () => {
    setError('');
    setIsEditMode(true);
  };

  const handleSave = async () => {
    if (draftRows.length === 0) { setError(t('mortgage.rateChange.atLeastOneRate')); return; }
    if (!draftFirstDate) { setError(t('mortgage.rateChange.firstRateDateRequired')); return; }

    const parsedRates: number[] = [];
    for (const row of draftRows) {
      const parsedPercent = Number.parseFloat(row.ratePercent);
      if (!Number.isFinite(parsedPercent) || parsedPercent < 0) { setError(t('mortgage.rateChange.invalidRate')); return; }
      parsedRates.push(parsedPercent / 100);
    }

    setSaving(true);
    setError('');
    try {
      await setInterestRates(mortgageId, { firstRateDate: fromInputDateToIso(draftFirstDate), rates: parsedRates });
      onSuccess();
    } catch (err) {
      setError((err as ApiError).message || t('common.error'));
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className={`space-y-6${isEditMode ? ' pb-24 md:pb-0' : ''}`}>
      <EditorViewHeader
        title={t('mortgage.rateChange.title')}
        onBack={onBack}
        hideBackButton={hideBackButton}
        isEditMode={isEditMode}
        saving={saving}
        hasUnsavedChanges={hasUnsavedChanges}
        onEnterEditMode={handleEnterEditMode}
        onDiscard={handleDiscardChanges}
        onSave={handleSave}
        onQuickAdd={() => setShowAddModal(true)}
      />
      {loading ? (
        <LoadingSpinner />
      ) : (
        <RateChangesTable
          draftRows={draftRows}
          draftFirstDate={draftFirstDate}
          cadenceInMonths={cadenceInMonths}
          bankMargin={bankMargin}
          isEditMode={isEditMode}
          onFirstDateChange={setDraftFirstDate}
          onRateChange={handleRateChange}
          onRateBlur={handleRateBlur}
          onRemoveRow={handleRemoveRow}
        />
      )}
      <ErrorAlert message={error} />

      {/* Sticky bottom controls — mobile only */}
      {!loading && createPortal(
        isEditMode ? (
          <div className="fixed bottom-6 right-4 z-[9999] md:hidden flex flex-row items-center gap-3">
            <button
              type="button"
              onClick={handleDiscardChanges}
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
              aria-label={t('mortgage.rateChange.addModal.title')}
            >
              <svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M12 4v16m8-8H4" />
              </svg>
            </button>
          </div>
        ),
        document.body
      )}

      {showAddModal && rateChangesResult && (
        <AddRateChangeModal
          mortgageId={mortgageId}
          existingRateChanges={rateChangesResult.rateChanges}
          cadenceInMonths={cadenceInMonths}
          onSuccess={() => { setShowAddModal(false); onSuccess(); }}
          onCancel={() => setShowAddModal(false)}
        />
      )}
    </div>
  );
}
