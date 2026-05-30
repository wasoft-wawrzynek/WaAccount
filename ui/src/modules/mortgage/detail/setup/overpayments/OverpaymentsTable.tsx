import { useState, useEffect } from 'react';
import { useTranslation } from 'react-i18next';
import { compactInputClass, tableCellClass, tableHeaderClass } from '../../../shared/styles';
import { IconButton } from '../../../../../components/ui/IconButton';
import { formatCurrency, formatDate } from '../../../shared/helpers';
import type { EditableOverpayment } from './helpers';

interface Props {
  visibleRows: EditableOverpayment[];
  isEditMode: boolean;
  onDateChange: (key: string, value: string) => void;
  onAmountChange: (key: string, value: string) => void;
  onAmountBlur: (key: string) => void;
  onRemove: (key: string) => void;
  onAddRow: () => void;
}

export function OverpaymentsTable({
  visibleRows,
  isEditMode,
  onDateChange,
  onAmountChange,
  onAmountBlur,
  onRemove,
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

  return (
    <>
      {/* Mobile card layout */}
      <div className="md:hidden space-y-2">
        {visibleRows.map((row) => {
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
                <span className="text-sm font-medium text-dark-700 dark:text-gray-300">{formatDate(row.paymentDate)}</span>
                <div className="flex items-center gap-2">
                  <span className="font-semibold text-dark-900 dark:text-white text-sm">{formatCurrency(Number.parseFloat(row.amount))}</span>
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
                  <div className="flex items-center justify-between">
                    <span className="text-xs font-bold text-dark-700 dark:text-gray-300 uppercase tracking-wide">
                      {t('mortgage.overpayment.history.paymentDate')}
                    </span>
                    {isEditMode ? (
                      <input
                        type="date"
                        value={row.paymentDate}
                        onChange={(e) => onDateChange(row.key, e.target.value)}
                        className={`${compactInputClass} w-auto`}
                        required
                      />
                    ) : (
                      <span className="text-dark-700 dark:text-gray-300 font-medium">{formatDate(row.paymentDate)}</span>
                    )}
                  </div>
                  <div className="flex items-center justify-between">
                    <span className="text-xs font-bold text-dark-700 dark:text-gray-300 uppercase tracking-wide">
                      {t('mortgage.overpayment.history.amount')}
                    </span>
                    {isEditMode ? (
                      <div className="relative w-36">
                        <input
                          type="number"
                          min="0.01"
                          step="0.01"
                          value={row.amount}
                          onChange={(e) => onAmountChange(row.key, e.target.value)}
                          onBlur={() => onAmountBlur(row.key)}
                          className={`${compactInputClass} pr-8 text-right`}
                          required
                        />
                        <span className="absolute right-3 top-1/2 -translate-y-1/2 text-light-500 dark:text-gray-500 font-bold">zł</span>
                      </div>
                    ) : (
                      <span className="font-semibold text-dark-900 dark:text-white">{formatCurrency(Number.parseFloat(row.amount))}</span>
                    )}
                  </div>
                  <div className="flex items-center justify-between">
                    <span className="text-xs font-bold text-dark-700 dark:text-gray-300 uppercase tracking-wide">
                      {t('mortgage.overpayment.history.interest')}
                    </span>
                    <span className="text-red-600 dark:text-red-400 font-medium">{formatCurrency(row.accruedInterest)}</span>
                  </div>
                  <div className="flex items-center justify-between">
                    <span className="text-xs font-bold text-dark-700 dark:text-gray-300 uppercase tracking-wide">
                      {t('mortgage.overpayment.history.principalReduction')}
                    </span>
                    <span className="text-green-600 dark:text-green-400 font-medium">{formatCurrency(row.principalReduction)}</span>
                  </div>
                  {isEditMode && (
                    <div className="flex justify-end pt-1">
                      <IconButton
                        variant="danger"
                        onClick={() => onRemove(row.key)}
                        aria-label={t('mortgage.overpayment.removeRowButton')}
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
        {visibleRows.length === 0 && !isEditMode && (
          <div className="px-4 py-8 text-center text-dark-500 dark:text-gray-400 font-semibold">
            {t('mortgage.overpayment.empty')}
          </div>
        )}
      </div>

      {/* Desktop table layout */}
      <div className="hidden md:block overflow-x-auto">
      <table className="w-full text-sm table-fixed">
        <colgroup>
          <col className="w-[220px]" />
          <col className="w-[170px]" />
          <col className="w-[180px]" />
          <col className="w-[180px]" />
          <col className="w-[72px]" />
        </colgroup>
        <thead>
          <tr className="border-b border-primary-600/20 dark:border-primary-500/20">
            <th className={tableHeaderClass}>{t('mortgage.overpayment.history.paymentDate')}</th>
            <th className="px-4 py-2.5 text-right font-bold text-dark-700 dark:text-gray-300">{t('mortgage.overpayment.history.amount')}</th>
            <th className="px-4 py-2.5 text-right font-bold text-dark-700 dark:text-gray-300">{t('mortgage.overpayment.history.interest')}</th>
            <th className="px-4 py-2.5 text-right font-bold text-dark-700 dark:text-gray-300">{t('mortgage.overpayment.history.principalReduction')}</th>
            <th className="px-4 py-2.5" aria-hidden="true" />
          </tr>
        </thead>
        <tbody>
          {visibleRows.map((row) => (
            <tr key={row.key} className="border-t border-primary-600/10 dark:border-primary-500/10">
              <td className={tableCellClass}>
                {isEditMode ? (
                  <input
                    type="date"
                    value={row.paymentDate}
                    onChange={(e) => onDateChange(row.key, e.target.value)}
                    className={compactInputClass}
                    required
                  />
                ) : (
                  <span className="text-dark-700 dark:text-gray-300 font-medium">{formatDate(row.paymentDate)}</span>
                )}
              </td>
              <td className={`${tableCellClass} text-right`}>
                {isEditMode ? (
                  <div className="ml-auto w-40 relative">
                    <input
                      type="number"
                      min="0.01"
                      step="0.01"
                      value={row.amount}
                      onChange={(e) => onAmountChange(row.key, e.target.value)}
                      onBlur={() => onAmountBlur(row.key)}
                      className={`${compactInputClass} pr-8 text-right`}
                      required
                    />
                    <span className="absolute right-3 top-1/2 -translate-y-1/2 text-light-500 dark:text-gray-500 font-bold">zł</span>
                  </div>
                ) : (
                  <span className="font-semibold text-dark-900 dark:text-white">{formatCurrency(Number.parseFloat(row.amount))}</span>
                )}
              </td>
              <td className={`${tableCellClass} text-right text-red-600 dark:text-red-400`}>
                {formatCurrency(row.accruedInterest)}
              </td>
              <td className={`${tableCellClass} text-right text-green-600 dark:text-green-400`}>
                {formatCurrency(row.principalReduction)}
              </td>
              <td className={`${tableCellClass} text-right`}>
                {isEditMode ? (
                  <IconButton
                    variant="danger"
                    onClick={() => onRemove(row.key)}
                    aria-label={t('mortgage.overpayment.removeRowButton')}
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
          ))}

          {isEditMode && (
            <tr className="border-t border-primary-600/10 dark:border-primary-500/10">
              <td className={tableCellClass}>
                <IconButton
                  variant="primary"
                  onClick={onAddRow}
                  aria-label={t('mortgage.overpayment.addRowButton')}
                >
                  <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                    <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M12 4v16m8-8H4" />
                  </svg>
                </IconButton>
              </td>
              <td className={tableCellClass} />
              <td className={tableCellClass} />
              <td className={tableCellClass} />
              <td className={tableCellClass} />
            </tr>
          )}

          {visibleRows.length === 0 && !isEditMode && (
            <tr>
              <td colSpan={5} className="px-4 py-8 text-center text-dark-500 dark:text-gray-400 font-semibold">
                {t('mortgage.overpayment.empty')}
              </td>
            </tr>
          )}
        </tbody>
      </table>
    </div>
    </>
  );
}
