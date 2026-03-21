
import { useEffect, useMemo, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { getMortgageSchedule, setInterestRates } from '../../api/mortgage/endpoints';
import type { MortgageSchedule } from '../../api/mortgage/models';
import type { ApiError } from '../../api';

interface Props {
  mortgageId: number;
  schedule: MortgageSchedule | null;
  onBack: () => void;
  onSuccess: () => void;
}

interface EditableRateRow {
  key: string;
  ratePercent: string;
  effectiveDate: string | null;
}

const toInputDate = (value: string): string => {
  const isoDatePrefixMatch = value.match(/^(\d{4}-\d{2}-\d{2})/);
  if (isoDatePrefixMatch) {
    return isoDatePrefixMatch[1];
  }

  const date = new Date(value);
  if (Number.isNaN(date.getTime())) {
    return '';
  }

  const year = date.getUTCFullYear();
  const month = String(date.getUTCMonth() + 1).padStart(2, '0');
  const day = String(date.getUTCDate()).padStart(2, '0');
  return `${year}-${month}-${day}`;
};

const fromInputDateToIso = (value: string): string =>
  `${value}T00:00:00.000Z`;

const formatDate = (dateStr: string): string => {
  const isoDatePrefixMatch = dateStr.match(/^(\d{4})-(\d{2})-(\d{2})/);
  if (isoDatePrefixMatch) {
    const [, year, month, day] = isoDatePrefixMatch;
    return `${day}.${month}.${year}`;
  }

  const date = new Date(dateStr);
  if (Number.isNaN(date.getTime())) {
    return dateStr;
  }

  const year = date.getUTCFullYear();
  const month = String(date.getUTCMonth() + 1).padStart(2, '0');
  const day = String(date.getUTCDate()).padStart(2, '0');
  return `${day}.${month}.${year}`;
};

const normalizePercent = (value: number): string => {
  return (value * 100).toFixed(2);
};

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
  if (!inputDate) {
    return null;
  }

  const match = inputDate.match(/^(\d{4})-(\d{2})-(\d{2})$/);
  if (!match) {
    return null;
  }

  const year = Number.parseInt(match[1], 10);
  const month = Number.parseInt(match[2], 10);
  const day = Number.parseInt(match[3], 10);

  const utcDate = new Date(Date.UTC(year, month - 1, day));
  if (Number.isNaN(utcDate.getTime())) {
    return null;
  }

  utcDate.setUTCMonth(utcDate.getUTCMonth() + monthsToAdd);
  const nextYear = utcDate.getUTCFullYear();
  const nextMonth = String(utcDate.getUTCMonth() + 1).padStart(2, '0');
  const nextDay = String(utcDate.getUTCDate()).padStart(2, '0');
  return `${nextYear}-${nextMonth}-${nextDay}`;
};

const mapScheduleToRows = (source: MortgageSchedule): EditableRateRow[] =>
  [...source.interestRateChanges]
    .sort((a, b) => new Date(a.effectiveDate).getTime() - new Date(b.effectiveDate).getTime())
    .map((item, index) => ({
      key: `existing-${item.id}-${index}`,
      ratePercent: normalizePercent(item.newWiborRate),
      effectiveDate: toInputDate(item.effectiveDate)
    }));

const toComparableNumber = (value: string): number | null => {
  const parsed = Number.parseFloat(value);
  if (!Number.isFinite(parsed)) {
    return null;
  }

  return parsed;
};

const formatPercentDisplay = (value: string): string => {
  const parsed = Number.parseFloat(value);
  if (!Number.isFinite(parsed)) {
    return '--';
  }

  return `${parsed.toFixed(2)}%`;
};

const formatTotalRateDisplay = (wiborPercent: string, bankMargin: number | null): string => {
  if (bankMargin === null) {
    return '--';
  }

  const parsed = Number.parseFloat(wiborPercent);
  if (!Number.isFinite(parsed)) {
    return '--';
  }

  return `${(parsed + bankMargin * 100).toFixed(2)}%`;
};

export function AddRateChangeView({ mortgageId, schedule, onBack, onSuccess }: Props) {
  const { t } = useTranslation();
  const [currentSchedule, setCurrentSchedule] = useState<MortgageSchedule | null>(schedule);
  const [loading, setLoading] = useState(schedule === null);
  const [saving, setSaving] = useState(false);
  const [isEditMode, setIsEditMode] = useState(false);
  const [error, setError] = useState('');
  const [draftRows, setDraftRows] = useState<EditableRateRow[]>([]);
  const [draftFirstDate, setDraftFirstDate] = useState('');
  const [baselineRows, setBaselineRows] = useState<EditableRateRow[]>([]);
  const [baselineFirstDate, setBaselineFirstDate] = useState('');
  const nextRowId = useRef(1);

  useEffect(() => {
    if (schedule) {
      setCurrentSchedule(schedule);
      setLoading(false);
    }
  }, [schedule]);

  useEffect(() => {
    if (schedule !== null) {
      return;
    }

    let isActive = true;
    const load = async () => {
      setLoading(true);
      setError('');
      try {
        const data = await getMortgageSchedule(mortgageId);
        if (!isActive) {
          return;
        }

        setCurrentSchedule(data);
      } catch (err) {
        if (isActive) {
          setError((err as ApiError).message || t('common.error'));
        }
      } finally {
        if (isActive) {
          setLoading(false);
        }
      }
    };

    void load();
    return () => {
      isActive = false;
    };
  }, [mortgageId, schedule, t]);

  useEffect(() => {
    if (!currentSchedule) {
      return;
    }

    const rows = mapScheduleToRows(currentSchedule);
    const firstDate = rows[0]?.effectiveDate ?? '';
    setBaselineRows(rows);
    setBaselineFirstDate(firstDate);
    setDraftRows(rows);
    setDraftFirstDate(firstDate);
    setIsEditMode(false);
  }, [currentSchedule]);

  const cadenceInMonths = useMemo(() => inferCadenceInMonths(baselineRows), [baselineRows]);
  const bankMargin = useMemo(() => currentSchedule?.entries[0]?.bankMargin ?? null, [currentSchedule]);

  const hasUnsavedChanges = useMemo(() => {
    if (draftFirstDate !== baselineFirstDate) {
      return true;
    }

    if (draftRows.length !== baselineRows.length) {
      return true;
    }

    return draftRows.some((row, index) => {
      const baselineRow = baselineRows[index];
      if (!baselineRow) {
        return true;
      }

      return toComparableNumber(row.ratePercent) !== toComparableNumber(baselineRow.ratePercent);
    });
  }, [baselineFirstDate, baselineRows, draftFirstDate, draftRows]);

  const getEffectiveDateForRow = (row: EditableRateRow, index: number): string | null => {
    if (index === 0) {
      return draftFirstDate || null;
    }

    if (cadenceInMonths !== null) {
      return addMonthsToInputDate(draftFirstDate, cadenceInMonths * index);
    }

    return row.effectiveDate;
  };

  const handleAddRow = () => {
    setDraftRows((prev) => [
      ...prev,
      {
        key: `new-${nextRowId.current++}`,
        ratePercent: '',
        effectiveDate: null
      }
    ]);
  };

  const handleRemoveRow = (rowKey: string) => {
    setDraftRows((prev) => prev.filter((row) => row.key !== rowKey));
  };

  const handleRateChange = (rowKey: string, value: string) => {
    setDraftRows((prev) => prev.map((row) => (row.key === rowKey ? { ...row, ratePercent: value } : row)));
  };

  const handleRateBlur = (rowKey: string) => {
    setDraftRows((prev) => prev.map((row) => {
      if (row.key !== rowKey) {
        return row;
      }

      const parsed = Number.parseFloat(row.ratePercent);
      if (!Number.isFinite(parsed)) {
        return row;
      }

      return {
        ...row,
        ratePercent: parsed.toFixed(2)
      };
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
    if (draftRows.length === 0) {
      setError(t('mortgage.rateChange.atLeastOneRate'));
      return;
    }

    if (!draftFirstDate) {
      setError(t('mortgage.rateChange.firstRateDateRequired'));
      return;
    }

    const parsedRates: number[] = [];
    for (const row of draftRows) {
      const parsedPercent = Number.parseFloat(row.ratePercent);
      if (!Number.isFinite(parsedPercent) || parsedPercent < 0) {
        setError(t('mortgage.rateChange.invalidRate'));
        return;
      }

      parsedRates.push(parsedPercent / 100);
    }

    setSaving(true);
    setError('');
    try {
      await setInterestRates(mortgageId, {
        firstRateDate: fromInputDateToIso(draftFirstDate),
        rates: parsedRates
      });
      onSuccess();
    } catch (err) {
      setError((err as ApiError).message || t('common.error'));
    } finally {
      setSaving(false);
    }
  };

  const compactInputClass = 'h-10 w-full px-3 bg-light-100/40 dark:bg-black/30 border border-light-300 dark:border-dark-600 rounded-lg focus:ring-2 focus:ring-primary-600/30 dark:focus:ring-primary-500/50 focus:border-primary-600 dark:focus:border-primary-500 text-dark-900 dark:text-white placeholder-light-500 dark:placeholder-gray-500 transition-all duration-200 text-sm font-medium';
  const cellClass = 'px-4 py-[9px] align-middle h-[58px]';
  const staticCellTextClass = 'inline-flex h-10 items-center text-dark-700 dark:text-gray-300 font-medium whitespace-nowrap';
  const dateFieldClass = 'inline-flex h-10 w-[154px] items-center rounded-lg border border-light-300 dark:border-dark-600 bg-light-100/40 dark:bg-black/30 px-3 text-sm font-medium text-dark-900 dark:text-white';

  if (loading) {
    return (
      <div className="flex items-center justify-center py-12">
        <svg className="animate-spin h-8 w-8 text-primary-500" fill="none" viewBox="0 0 24 24">
          <circle className="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" strokeWidth="4" />
          <path className="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4zm2 5.291A7.962 7.962 0 014 12H0c0 3.042 1.135 5.824 3 7.938l3-2.647z" />
        </svg>
      </div>
    );
  }

  return (
    <div className="space-y-6">
      <div className="flex items-center gap-4 flex-wrap">
        <button
          type="button"
          onClick={onBack}
          className="w-10 h-10 rounded-xl bg-white/40 dark:bg-dark-800/50 border border-primary-600/30 dark:border-primary-500/20 hover:border-primary-600/60 dark:hover:border-primary-500/40 flex items-center justify-center transition-all"
        >
          <svg className="w-4 h-4 text-dark-700 dark:text-gray-300" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M15 19l-7-7 7-7" />
          </svg>
        </button>
        <h2 className="text-2xl font-black text-dark-900 dark:text-primary-400">
          {t('mortgage.rateChange.title')}
        </h2>
        <div className="flex-1" />
      </div>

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
              <th className="px-4 py-2.5 text-left font-bold text-dark-700 dark:text-gray-300 whitespace-nowrap">{t('mortgage.rateChange.history.effectiveDate')}</th>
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
                  <td className={cellClass}>
                    {isEditMode && index === 0 ? (
                      <div className="inline-flex h-10 items-center gap-2">
                        <div className="relative rounded-lg focus-within:ring-2 focus-within:ring-primary-600/30 dark:focus-within:ring-primary-500/50">
                          <span className={dateFieldClass}>
                            {draftFirstDate ? formatDate(draftFirstDate) : '--'}
                          </span>
                          <input
                            type="date"
                            value={draftFirstDate}
                            onChange={(e) => setDraftFirstDate(e.target.value)}
                            className="absolute inset-0 h-10 w-[154px] cursor-pointer opacity-0"
                            aria-label={t('mortgage.rateChange.firstRateDateLabel')}
                            required
                          />
                        </div>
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
                  <td className={`${cellClass} text-right`}>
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
                  <td className={`${cellClass} text-right`}>
                    <span className="inline-flex h-10 items-center justify-end font-medium text-dark-700 dark:text-gray-300">
                      {formatTotalRateDisplay(row.ratePercent, bankMargin)}
                    </span>
                  </td>
                  <td className={`${cellClass} text-right`}>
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
                <td className={cellClass}>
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
                <td className={cellClass}>
                  <span className="text-dark-400 dark:text-gray-500 text-sm">&nbsp;</span>
                </td>
                <td className={cellClass}>
                  <span className="text-dark-400 dark:text-gray-500 text-sm">&nbsp;</span>
                </td>
                <td className={`${cellClass} text-right`}>
                  <span className="inline-block h-10 w-10" aria-hidden="true" />
                </td>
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

      <div className="flex min-h-10 items-center justify-between gap-3 flex-wrap">
        <div>
          {isEditMode && hasUnsavedChanges && (
            <span className="text-xs font-bold uppercase tracking-wide text-amber-700 dark:text-amber-300">
              {t('mortgage.rateChange.unsavedChanges')}
            </span>
          )}
        </div>
        <div className="flex items-center gap-3">
          {isEditMode ? (
            <>
              <button
                type="button"
                onClick={handleDiscardChanges}
                disabled={saving}
                className="px-4 py-2 rounded-xl border border-light-400 dark:border-dark-500 text-sm font-bold text-dark-700 dark:text-gray-300 hover:border-light-500 dark:hover:border-dark-400 transition-all disabled:opacity-50"
              >
                {t('common.discard')}
              </button>
              <button
                type="button"
                onClick={handleSave}
                disabled={saving || !hasUnsavedChanges}
                className="px-4 py-2 rounded-xl bg-gradient-to-r from-primary-500 to-primary-400 text-black text-sm font-black hover:from-primary-400 hover:to-primary-500 transition-all disabled:opacity-50"
              >
                {saving ? t('common.processing') : t('common.save')}
              </button>
            </>
          ) : (
            <button
              type="button"
              onClick={handleEnterEditMode}
              className="px-4 py-2 rounded-xl border border-primary-600/40 dark:border-primary-500/40 text-sm font-bold text-dark-700 dark:text-gray-200 hover:border-primary-600/70 dark:hover:border-primary-500/70 transition-all"
            >
              {t('common.edit')}
            </button>
          )}
        </div>
      </div>

      {error && (
        <div className="p-4 bg-red-100/60 dark:bg-red-500/10 border-2 border-red-400/50 dark:border-red-500/50 rounded-xl">
          <p className="text-red-700 dark:text-red-300 font-semibold">{error}</p>
        </div>
      )}
    </div>
  );
}

