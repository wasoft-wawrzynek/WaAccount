
import { useEffect, useMemo, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { getRateChanges, setInterestRates } from '../../../api/mortgage/endpoints';
import type { RateChangesResult, InterestRateChange } from '../../../api/mortgage/models';
import type { ApiError } from '../../../api';
import { EditorViewHeader } from '../shared/components/EditorViewHeader';
import { ErrorAlert, LoadingSpinner } from '../shared/components/EditorCommon';
import { formatDate, toInputDate, fromInputDateToIso } from '../shared/helpers';
import { compactInputClass, tableCellClass, tableHeaderClass } from '../shared/styles';

interface Props {
  mortgageId: number;
  onBack: () => void;
  onSuccess: () => void;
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
  if (rows.length < 2 || !rows[0].effectiveDate || !rows[1].effectiveDate) {
    return null;
  }

  const first = new Date(rows[0].effectiveDate);
  const second = new Date(rows[1].effectiveDate);
  if (Number.isNaN(first.getTime()) || Number.isNaN(second.getTime())) {
    return null;
  }

  const monthDiff = (second.getUTCFullYear() - first.getUTCFullYear()) * 12 + (second.getUTCMonth() - first.getUTCMonth());
  return monthDiff > 0 ? monthDiff : null;
};

const addMonthsToInputDate = (inputDate: string, monthsToAdd: number): string | null => {
  if (!inputDate) return null;

  const match = inputDate.match(/^(\d{4})-(\d{2})-(\d{2})$/);
  if (!match) return null;

  const utcDate = new Date(Date.UTC(Number.parseInt(match[1], 10), Number.parseInt(match[2], 10) - 1, Number.parseInt(match[3], 10)));
  if (Number.isNaN(utcDate.getTime())) return null;

  utcDate.setUTCMonth(utcDate.getUTCMonth() + monthsToAdd);
  const y = utcDate.getUTCFullYear();
  const m = String(utcDate.getUTCMonth() + 1).padStart(2, '0');
  const d = String(utcDate.getUTCDate()).padStart(2, '0');
  return `${y}-${m}-${d}`;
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

const formatPercentDisplay = (value: string): string => {
  const parsed = Number.parseFloat(value);
  return Number.isFinite(parsed) ? `${parsed.toFixed(2)}%` : '--';
};

const formatTotalRateDisplay = (wiborPercent: string, bankMargin: number | null): string => {
  if (bankMargin === null) return '--';
  const parsed = Number.parseFloat(wiborPercent);
  return Number.isFinite(parsed) ? `${(parsed + bankMargin * 100).toFixed(2)}%` : '--';
};

// Taller than standard tableCellClass to accommodate the fixed-height date/rate inputs
const rateCellClass = 'px-4 py-[9px] align-middle h-[58px]';

export function RateChangesView({ mortgageId, onBack, onSuccess }: Props) {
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

  const getEffectiveDateForRow = (row: EditableRateRow, index: number): string | null => {
    if (index === 0) return draftFirstDate || null;
    if (cadenceInMonths !== null) return addMonthsToInputDate(draftFirstDate, cadenceInMonths * index);
    return row.effectiveDate;
  };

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

  const staticCellTextClass = 'inline-flex h-10 items-center text-dark-700 dark:text-gray-300 font-medium whitespace-nowrap';

  if (loading) return <LoadingSpinner />;

  return (
    <div className="space-y-6">
      <EditorViewHeader
        title={t('mortgage.rateChange.title')}
        onBack={onBack}
        isEditMode={isEditMode}
        saving={saving}
        hasUnsavedChanges={hasUnsavedChanges}
        onEnterEditMode={handleEnterEditMode}
        onDiscard={handleDiscardChanges}
        onSave={handleSave}
      />

      <div className="overflow-x-auto">
        <table className="w-full text-sm table-fixed">
          <colgroup>
            <col className="w-[230px]" />
            <col className="w-[150px]" />
            <col className="w-[150px]" />
            <col className="w-[72px]" />
          </colgroup>
          <thead>
            <tr className="border-b border-primary-600/20 dark:border-primary-500/20">
              <th className={tableHeaderClass}>{t('mortgage.rateChange.history.effectiveDate')}</th>
              <th className="px-4 py-2.5 text-right font-bold text-dark-700 dark:text-gray-300 whitespace-nowrap">{t('mortgage.rateChange.history.wiborRate')}</th>
              <th className="px-4 py-2.5 text-right font-bold text-dark-700 dark:text-gray-300 whitespace-nowrap">{t('mortgage.rateChange.history.totalRate')}</th>
              <th className="px-4 py-2.5 text-right whitespace-nowrap" aria-hidden="true" />
            </tr>
          </thead>
          <tbody>
            {draftRows.map((row, index) => {
              const displayDate = getEffectiveDateForRow(row, index);

              return (
                <tr key={row.key} className="border-t border-primary-600/10 dark:border-primary-500/10">
                  <td className={rateCellClass}>
                    {isEditMode && index === 0 ? (
                      <div className="inline-flex h-10 items-center gap-2">
                        <input
                          type="date"
                          value={draftFirstDate}
                          onChange={(e) => setDraftFirstDate(e.target.value)}
                          className={`${compactInputClass} w-[154px]`}
                          aria-label={t('mortgage.rateChange.firstRateDateLabel')}
                          required
                        />
                        <div className="relative group">
                          <button
                            type="button"
                            className="w-5 h-5 rounded-full border border-light-400 dark:border-dark-500 text-light-700 dark:text-gray-300 text-[11px] font-bold leading-none inline-flex items-center justify-center hover:border-primary-500/60 transition-colors"
                            aria-label={t('mortgage.rateChange.firstDateOnlyHint')}
                          >
                            i
                          </button>
                          <div className="pointer-events-none absolute left-1/2 top-[120%] z-20 hidden w-64 -translate-x-1/2 rounded-lg bg-dark-900 text-white text-xs font-medium px-3 py-2 shadow-xl group-hover:block group-focus-within:block dark:bg-black">
                            {t('mortgage.rateChange.firstDateOnlyHint')}
                          </div>
                        </div>
                      </div>
                    ) : (
                      <span className={staticCellTextClass}>
                        {displayDate ? formatDate(displayDate) : t('mortgage.rateChange.autoDateLabel')}
                      </span>
                    )}
                  </td>
                  <td className={`${rateCellClass} text-right`}>
                    {isEditMode ? (
                      <div className="ml-auto w-40">
                        <div className="relative">
                          <input
                            type="number"
                            value={row.ratePercent}
                            onChange={(e) => handleRateChange(row.key, e.target.value)}
                            onBlur={() => handleRateBlur(row.key)}
                            min="0"
                            step="0.01"
                            className={`${compactInputClass} pr-8 text-right`}
                            required
                          />
                          <span className="absolute right-3 top-1/2 -translate-y-1/2 text-light-500 dark:text-gray-500 font-bold">%</span>
                        </div>
                      </div>
                    ) : (
                      <span className="inline-flex h-10 items-center justify-end font-semibold text-dark-900 dark:text-white">
                        {formatPercentDisplay(row.ratePercent)}
                      </span>
                    )}
                  </td>
                  <td className={`${rateCellClass} text-right`}>
                    <span className="inline-flex h-10 items-center justify-end font-medium text-dark-700 dark:text-gray-300">
                      {formatTotalRateDisplay(row.ratePercent, bankMargin)}
                    </span>
                  </td>
                  <td className={`${rateCellClass} text-right`}>
                    {isEditMode ? (
                      <button
                        type="button"
                        onClick={() => handleRemoveRow(row.key)}
                        className="h-10 w-10 inline-flex items-center justify-center rounded-xl text-red-500 hover:bg-red-100/50 dark:hover:bg-red-500/10 transition-colors"
                        aria-label={t('mortgage.rateChange.removeRowButton')}
                      >
                        <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                          <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M19 7l-.867 12.142A2 2 0 0116.138 21H7.862a2 2 0 01-1.995-1.858L5 7m5 4v6m4-6v6m1-10V4a1 1 0 00-1-1h-4a1 1 0 00-1 1v3M4 7h16" />
                        </svg>
                      </button>
                    ) : (
                      <span className="inline-block h-10 w-10" aria-hidden="true" />
                    )}
                  </td>
                </tr>
              );
            })}

            {isEditMode && (
              <tr className="border-t border-primary-600/10 dark:border-primary-500/10">
                <td className={rateCellClass}>
                  <button
                    type="button"
                    onClick={handleAddRow}
                    className="h-10 w-10 inline-flex items-center justify-center rounded-xl border border-primary-600/30 dark:border-primary-500/30 text-primary-700 dark:text-primary-300 hover:border-primary-600/60 dark:hover:border-primary-500/60 transition-colors"
                    aria-label={t('mortgage.rateChange.addRowButton')}
                  >
                    <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                      <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M12 4v16m8-8H4" />
                    </svg>
                  </button>
                </td>
                <td className={tableCellClass} />
                <td className={tableCellClass} />
                <td className={tableCellClass} />
              </tr>
            )}

            {draftRows.length === 0 && !isEditMode && (
              <tr>
                <td colSpan={4} className="px-4 py-8 text-center text-dark-500 dark:text-gray-400 font-semibold">
                  {t('mortgage.rateChange.empty')}
                </td>
              </tr>
            )}
          </tbody>
        </table>
      </div>

      <ErrorAlert message={error} />
    </div>
  );
}
