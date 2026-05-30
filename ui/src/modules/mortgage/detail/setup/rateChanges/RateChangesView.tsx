
import { useEffect, useMemo, useRef, useState } from 'react';
import { createPortal } from 'react-dom';
import { useTranslation } from 'react-i18next';
import { getRateChanges, setInterestRates } from '../../../../../api/mortgage/endpoints';
import type { RateChangesResult, InterestRateChange } from '../../../../../api/mortgage/models';
import type { ApiError } from '../../../../../api';
import { EditorViewHeader } from '../../../shared/components/EditorViewHeader';
import { ErrorAlert, LoadingSpinner } from '../../../shared/components/EditorCommon';
import { toInputDate, fromInputDateToIso } from '../../../shared/helpers';
import { RateChangesTable } from './RateChangesTable';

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

const getTodayInputDate = (): string => new Date().toISOString().slice(0, 10);

const createEmptyRateRow = (key: string): EditableRateRow => ({
  key,
  ratePercent: '',
  effectiveDate: null
});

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
  const [error, setError] = useState('');
  const [draftRows, setDraftRows] = useState<EditableRateRow[]>([]);
  const [draftFirstDate, setDraftFirstDate] = useState('');
  const [baselineRows, setBaselineRows] = useState<EditableRateRow[]>([]);
  const [baselineFirstDate, setBaselineFirstDate] = useState('');
  const nextRowId = useRef(1);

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

  const handleAddRow = () => {
    if (!draftFirstDate) setDraftFirstDate(getTodayInputDate());
    setDraftRows((prev) => [...prev, createEmptyRateRow(`new-${nextRowId.current++}`)]);
  };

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
    if (draftRows.length === 0) {
      if (!draftFirstDate) setDraftFirstDate(getTodayInputDate());
      setDraftRows([createEmptyRateRow(`new-${nextRowId.current++}`)]);
    }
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
          onAddRow={handleAddRow}
        />
      )}
      <ErrorAlert message={error} />

      {/* Sticky bottom controls — mobile only */}
      {!loading && createPortal(
        isEditMode ? (
          <div className="fixed bottom-0 inset-x-0 z-[9999] md:hidden">
            <div className="mx-3 mb-4 flex items-center gap-2 rounded-2xl bg-white/80 dark:bg-dark-800/90 backdrop-blur-xl border border-primary-600/20 dark:border-primary-500/20 shadow-2xl shadow-black/20 px-3 py-3">
              <button
                type="button"
                onClick={handleAddRow}
                disabled={saving}
                className="h-11 w-11 shrink-0 inline-flex items-center justify-center rounded-xl border border-primary-600/30 dark:border-primary-500/30 text-primary-700 dark:text-primary-400 hover:bg-primary-600/10 dark:hover:bg-primary-500/10 active:scale-95 transition-all disabled:opacity-40"
                aria-label={t('mortgage.rateChange.addRowButton')}
              >
                <svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M12 4v16m8-8H4" />
                </svg>
              </button>
              <div className="flex-1" />
              <button
                type="button"
                onClick={handleDiscardChanges}
                disabled={saving}
                className="h-11 px-4 rounded-xl border border-light-300 dark:border-dark-600 text-dark-700 dark:text-gray-300 text-sm font-semibold hover:bg-light-100 dark:hover:bg-dark-700 active:scale-95 transition-all disabled:opacity-40"
              >
                {t('common.discard')}
              </button>
              <button
                type="button"
                onClick={handleSave}
                disabled={saving || !hasUnsavedChanges}
                className="h-11 px-5 rounded-xl bg-primary-600 dark:bg-primary-500 text-white text-sm font-semibold hover:bg-primary-700 dark:hover:bg-primary-400 active:scale-95 transition-all disabled:opacity-40 inline-flex items-center gap-2"
              >
                {saving ? (
                  <>
                    <svg className="animate-spin w-4 h-4" fill="none" viewBox="0 0 24 24">
                      <circle className="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" strokeWidth="4" />
                      <path className="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4zm2 5.291A7.962 7.962 0 014 12H0c0 3.042 1.135 5.824 3 7.938l3-2.647z" />
                    </svg>
                    {t('common.processing')}
                  </>
                ) : t('common.save')}
              </button>
            </div>
          </div>
        ) : (
          <div className="fixed bottom-6 right-6 z-[9999] md:hidden">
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
          </div>
        ),
        document.body
      )}
    </div>
  );
}
