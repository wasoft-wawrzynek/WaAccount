import { useState, useEffect } from 'react';
import { useTranslation } from 'react-i18next';
import { compactInputClass, tableCellClass, tableHeaderClass } from '../../../shared/styles';
import { IconButton } from '../../../../../components/ui/IconButton';
import { formatDate } from '../../../shared/helpers';

interface EditableRateRow {
  key: string;
  ratePercent: string;
  effectiveDate: string | null;
}

interface Props {
  draftRows: EditableRateRow[];
  draftFirstDate: string;
  cadenceInMonths: number | null;
  bankMargin: number | null;
  isEditMode: boolean;
  onFirstDateChange: (value: string) => void;
  onRateChange: (key: string, value: string) => void;
  onRateBlur: (key: string) => void;
  onRemoveRow: (key: string) => void;
  onAddRow: () => void;
}

const rateCellClass = 'px-4 py-[9px] align-middle h-[58px]';

const formatPercentDisplay = (value: string): string => {
  const parsed = Number.parseFloat(value);
  return Number.isFinite(parsed) ? `${parsed.toFixed(2)}%` : '--';
};

const formatTotalRateDisplay = (wiborPercent: string, bankMargin: number | null): string => {
  if (bankMargin === null) return '--';
  const parsed = Number.parseFloat(wiborPercent);
  return Number.isFinite(parsed) ? `${(parsed + bankMargin * 100).toFixed(2)}%` : '--';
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

const staticCellTextClass = 'inline-flex h-10 items-center text-dark-700 dark:text-gray-300 font-medium whitespace-nowrap';

export function RateChangesTable({
  draftRows,
  draftFirstDate,
  cadenceInMonths,
  bankMargin,
  isEditMode,
  onFirstDateChange,
  onRateChange,
  onRateBlur,
  onRemoveRow,
  onAddRow,
}: Props) {
  const { t } = useTranslation();
  const [expandedKeys, setExpandedKeys] = useState<Set<string>>(() => new Set());

  useEffect(() => {
    if (!isEditMode) {
      setExpandedKeys(new Set());
    }
  }, [isEditMode]);

  const toggleExpanded = (key: string) => {
    if (isEditMode) return;
    setExpandedKeys((prev) => {
      const next = new Set(prev);
      if (next.has(key)) { next.delete(key); } else { next.add(key); }
      return next;
    });
  };

  const getEffectiveDateForRow = (row: EditableRateRow, index: number): string | null => {
    if (index === 0) return draftFirstDate || null;
    if (cadenceInMonths !== null) return addMonthsToInputDate(draftFirstDate, cadenceInMonths * index);
    return row.effectiveDate;
  };

  return (
    <>
      {/* Mobile card layout */}
      <div className="md:hidden space-y-2">
        {draftRows.map((row, index) => {
          const displayDate = getEffectiveDateForRow(row, index);
          const isExpanded = isEditMode || expandedKeys.has(row.key);
          return (
            <div key={row.key} className="rounded-xl border border-primary-600/10 dark:border-primary-500/10 bg-light-50/50 dark:bg-black/20 overflow-hidden">
              {/* Summary row — always visible */}
              <button
                type="button"
                onClick={() => toggleExpanded(row.key)}
                disabled={isEditMode}
                className="w-full flex items-center justify-between px-4 py-3 text-left"
                aria-expanded={isExpanded}
              >
                <span className="text-sm font-medium text-dark-700 dark:text-gray-300">
                  {displayDate ? formatDate(displayDate) : t('mortgage.rateChange.autoDateLabel')}
                </span>
                <div className="flex items-center gap-2">
                  <span className="font-semibold text-dark-900 dark:text-white text-sm">{formatPercentDisplay(row.ratePercent)}</span>
                  {!isEditMode && (
                    <svg className={`w-4 h-4 text-dark-400 dark:text-gray-500 transition-transform shrink-0${isExpanded ? ' rotate-180' : ''}`} fill="none" viewBox="0 0 24 24" stroke="currentColor">
                      <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M19 9l-7 7-7-7" />
                    </svg>
                  )}
                </div>
              </button>
              {/* Detail section */}
              {isExpanded && (
                <div className="px-4 pb-4 pt-2 space-y-3 border-t border-primary-600/10 dark:border-primary-500/10">
                  <div className="flex items-center justify-between gap-2">
                    <span className="text-xs font-bold text-dark-700 dark:text-gray-300 uppercase tracking-wide shrink-0">
                      {t('mortgage.rateChange.history.effectiveDate')}
                    </span>
                    {isEditMode && index === 0 ? (
                      <div className="flex items-center gap-2">
                        <input
                          type="date"
                          value={draftFirstDate}
                          onChange={(e) => onFirstDateChange(e.target.value)}
                          className={`${compactInputClass} w-auto`}
                          aria-label={t('mortgage.rateChange.firstRateDateLabel')}
                          required
                        />
                        <div className="relative group">
                          <button
                            type="button"
                            className="w-5 h-5 shrink-0 rounded-full border border-light-400 dark:border-dark-500 text-light-700 dark:text-gray-300 text-[11px] font-bold leading-none inline-flex items-center justify-center hover:border-primary-500/60 transition-colors"
                            aria-label={t('mortgage.rateChange.firstDateOnlyHint')}
                          >
                            i
                          </button>
                          <div className="pointer-events-none absolute right-0 top-[120%] z-20 hidden w-64 rounded-lg bg-dark-900 text-white text-xs font-medium px-3 py-2 shadow-xl group-hover:block group-focus-within:block dark:bg-black">
                            {t('mortgage.rateChange.firstDateOnlyHint')}
                          </div>
                        </div>
                      </div>
                    ) : (
                      <span className="text-dark-700 dark:text-gray-300 font-medium">
                        {displayDate ? formatDate(displayDate) : t('mortgage.rateChange.autoDateLabel')}
                      </span>
                    )}
                  </div>
                  <div className="flex items-center justify-between gap-2">
                    <span className="text-xs font-bold text-dark-700 dark:text-gray-300 uppercase tracking-wide">
                      {t('mortgage.rateChange.history.wiborRate')}
                    </span>
                    {isEditMode ? (
                      <div className="relative w-28">
                        <input
                          type="number"
                          value={row.ratePercent}
                          onChange={(e) => onRateChange(row.key, e.target.value)}
                          onBlur={() => onRateBlur(row.key)}
                          min="0"
                          step="0.01"
                          className={`${compactInputClass} pr-8 text-right`}
                          required
                        />
                        <span className="absolute right-3 top-1/2 -translate-y-1/2 text-light-500 dark:text-gray-500 font-bold">%</span>
                      </div>
                    ) : (
                      <span className="font-semibold text-dark-900 dark:text-white">
                        {formatPercentDisplay(row.ratePercent)}
                      </span>
                    )}
                  </div>
                  <div className="flex items-center justify-between">
                    <span className="text-xs font-bold text-dark-700 dark:text-gray-300 uppercase tracking-wide">
                      {t('mortgage.rateChange.history.totalRate')}
                    </span>
                    <span className="font-medium text-dark-700 dark:text-gray-300">
                      {formatTotalRateDisplay(row.ratePercent, bankMargin)}
                    </span>
                  </div>
                  {isEditMode && (
                    <div className="flex justify-end pt-1">
                      <IconButton
                        variant="danger"
                        onClick={() => onRemoveRow(row.key)}
                        aria-label={t('mortgage.rateChange.removeRowButton')}
                      >
                        <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                          <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M19 7l-.867 12.142A2 2 0 0116.138 21H7.862a2 2 0 01-1.995-1.858L5 7m5 4v6m4-6v6m1-10V4a1 1 0 00-1-1h-4a1 1 0 00-1 1v3M4 7h16" />
                        </svg>
                      </IconButton>
                    </div>
                  )}
                </div>
              )}
            </div>
          );
        })}
        {draftRows.length === 0 && !isEditMode && (
          <div className="px-4 py-8 text-center text-dark-500 dark:text-gray-400 font-semibold">
            {t('mortgage.rateChange.empty')}
          </div>
        )}
      </div>

      {/* Desktop table layout */}
      <div className="hidden md:block overflow-x-auto">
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
                        onChange={(e) => onFirstDateChange(e.target.value)}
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
                          onChange={(e) => onRateChange(row.key, e.target.value)}
                          onBlur={() => onRateBlur(row.key)}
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
                    <IconButton
                      variant="danger"
                      onClick={() => onRemoveRow(row.key)}
                      aria-label={t('mortgage.rateChange.removeRowButton')}
                    >
                      <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                        <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M19 7l-.867 12.142A2 2 0 0116.138 21H7.862a2 2 0 01-1.995-1.858L5 7m5 4v6m4-6v6m1-10V4a1 1 0 00-1-1h-4a1 1 0 00-1 1v3M4 7h16" />
                      </svg>
                    </IconButton>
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
                <IconButton
                  variant="primary"
                  onClick={onAddRow}
                  aria-label={t('mortgage.rateChange.addRowButton')}
                >
                  <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                    <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M12 4v16m8-8H4" />
                  </svg>
                </IconButton>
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
    </>
  );
}
