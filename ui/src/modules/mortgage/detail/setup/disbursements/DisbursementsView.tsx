import { useEffect, useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import {
  getDisbursements,
  setDisbursementDate
} from '../../../../../api/mortgage/endpoints';
import type { ApiError } from '../../../../../api';
import { EditorViewHeader } from '../../../shared/components/EditorViewHeader';
import { ErrorAlert, LoadingSpinner } from '../../../shared/components/EditorCommon';
import { MobileEditorFab } from '../../../shared/components/MobileEditorFab';
import { formatCurrency, formatDate, fromInputDateToIso } from '../../../shared/helpers';
import {
  cloneDisbursementDraft,
  hasDisbursementDraftChanges,
  mapDisbursementsToDraftRows,
  type EditableDisbursement
} from './helpers';
import { compactInputClass, tableCellClass, tableHeaderClass } from '../../../shared/styles';

interface Props {
  mortgageId: number;
  onBack: () => void;
  onSuccess: () => void;
  hideBackButton?: boolean;
}

export function DisbursementsView({ mortgageId, onBack, onSuccess, hideBackButton = false }: Props) {
  const { t } = useTranslation();
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [isEditMode, setIsEditMode] = useState(false);
  const [error, setError] = useState('');
  const [baselineRows, setBaselineRows] = useState<EditableDisbursement[]>([]);
  const [draftRows, setDraftRows] = useState<EditableDisbursement[]>([]);
  const [expandedIds, setExpandedIds] = useState<Set<number>>(() => new Set());

  useEffect(() => {
    if (!isEditMode) {
      setExpandedIds(new Set());
    }
  }, [isEditMode]);

  const toggleExpanded = (id: number) => {
    setExpandedIds((prev) => {
      const next = new Set(prev);
      if (next.has(id)) { next.delete(id); } else { next.add(id); }
      return next;
    });
  };

  useEffect(() => {
    let isActive = true;
    const load = async () => {
      setLoading(true);
      setError('');
      try {
        const data = await getDisbursements(mortgageId);
        if (!isActive) {
          return;
        }

        const mappedRows = mapDisbursementsToDraftRows(data);
        setBaselineRows(mappedRows);
        setDraftRows(cloneDisbursementDraft(mappedRows));
        setIsEditMode(false);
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
  }, [mortgageId, t]);

  const hasUnsavedChanges = useMemo(() => hasDisbursementDraftChanges(draftRows), [draftRows]);

  const handleDateChange = (id: number, value: string) => {
    setDraftRows((prev) => prev.map((row) => (row.id === id ? { ...row, draftDate: value } : row)));
  };

  const handleClearDate = (id: number) => {
    setDraftRows((prev) => prev.map((row) => (row.id === id ? { ...row, draftDate: '' } : row)));
  };

  const handleEnterEditMode = () => {
    setError('');
    setIsEditMode(true);
  };

  const handleDiscard = () => {
    setDraftRows(cloneDisbursementDraft(baselineRows));
    setError('');
    setIsEditMode(false);
  };

  const handleSave = async () => {
    setSaving(true);
    setError('');

    try {
      for (const row of draftRows) {
        if (row.baselineDate === row.draftDate) {
          continue;
        }

        if (!row.draftDate) {
          await setDisbursementDate(mortgageId, row.id, { disbursementDate: null });
          continue;
        }

        await setDisbursementDate(mortgageId, row.id, {
          disbursementDate: fromInputDateToIso(row.draftDate)
        });
      }

      // Update baseline to reflect saved state
      const updatedBaseline = draftRows.map(row => ({
        ...row,
        baselineDate: row.draftDate
      }));
      setBaselineRows(updatedBaseline);
      setDraftRows(cloneDisbursementDraft(updatedBaseline));
      setIsEditMode(false);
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
        title={t('mortgage.trancheDisbursement.title')}
        onBack={onBack}
        hideBackButton={hideBackButton}
        isEditMode={isEditMode}
        saving={saving}
        hasUnsavedChanges={hasUnsavedChanges}
        onEnterEditMode={handleEnterEditMode}
        onDiscard={handleDiscard}
        onSave={handleSave}
      />
      {loading ? (
        <LoadingSpinner />
      ) : (
        <>
          {/* Mobile card layout */}
          <div className="md:hidden space-y-2">
            {draftRows.map((row) => {
              const isExpanded = expandedIds.has(row.id);
              return (
                <div key={row.id} className="rounded-xl border border-primary-600/10 dark:border-primary-500/10 bg-light-50/50 dark:bg-black/20 overflow-hidden">
                  {/* Summary row — always visible */}
                  <button
                    type="button"
                    onClick={() => toggleExpanded(row.id)}
                    className="w-full flex items-center justify-between px-4 py-3 text-left"
                    aria-expanded={isExpanded}
                  >
                    <span className="font-semibold text-dark-900 dark:text-white text-sm">{formatCurrency(row.amount)}</span>
                    <div className="flex items-center gap-2">
                      <span className="text-sm font-medium text-dark-700 dark:text-gray-300">{formatDate(row.draftDate)}</span>
                      <svg className={`w-4 h-4 text-dark-400 dark:text-gray-500 transition-transform shrink-0${isExpanded ? ' rotate-180' : ''}`} fill="none" viewBox="0 0 24 24" stroke="currentColor">
                        <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M19 9l-7 7-7-7" />
                      </svg>
                    </div>
                  </button>
                  {/* Detail section */}
                  {isExpanded && (
                    <div className="px-4 pb-4 pt-2 space-y-3 border-t border-primary-600/10 dark:border-primary-500/10">
                      <div className="flex items-center justify-between">
                        <span className="text-xs font-bold text-dark-700 dark:text-gray-300 uppercase tracking-wide">
                          {t('mortgage.trancheDisbursement.history.amount')}
                        </span>
                        <span className="font-semibold text-dark-900 dark:text-white">{formatCurrency(row.amount)}</span>
                      </div>
                      <div className="flex items-center justify-between gap-2">
                        <span className="text-xs font-bold text-dark-700 dark:text-gray-300 uppercase tracking-wide">
                          {t('mortgage.trancheDisbursement.history.disbursementDate')}
                        </span>
                        {isEditMode ? (
                          <div className="flex items-center gap-2">
                            <input
                              type="date"
                              value={row.draftDate}
                              onChange={(e) => handleDateChange(row.id, e.target.value)}
                              className={`${compactInputClass} w-auto`}
                            />
                            <button
                              type="button"
                              onClick={() => handleClearDate(row.id)}
                              disabled={!row.draftDate}
                              className="h-10 w-10 shrink-0 inline-flex items-center justify-center rounded-xl text-red-500 hover:bg-red-100/50 dark:hover:bg-red-500/10 transition-colors disabled:opacity-50"
                              aria-label={t('mortgage.trancheDisbursement.clearDateButton')}
                            >
                              <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 18L18 6M6 6l12 12" />
                              </svg>
                            </button>
                          </div>
                        ) : (
                          <span className="text-dark-700 dark:text-gray-300 font-medium">{formatDate(row.draftDate)}</span>
                        )}
                      </div>
                    </div>
                  )}
                </div>
              );
            })}
            {draftRows.length === 0 && (
              <div className="px-4 py-8 text-center text-dark-500 dark:text-gray-400 font-semibold">
                {t('mortgage.trancheDisbursement.empty')}
              </div>
            )}
          </div>

          {/* Desktop table layout */}
          <div className="hidden md:block overflow-x-auto">
            <table className="w-full text-sm table-fixed">
              <colgroup>
                <col className="w-[210px]" />
                <col className="w-[220px]" />
                <col className="w-[72px]" />
              </colgroup>
              <thead>
                <tr className="border-b border-primary-600/20 dark:border-primary-500/20">
                  <th className={tableHeaderClass}>{t('mortgage.trancheDisbursement.history.amount')}</th>
                  <th className={tableHeaderClass}>{t('mortgage.trancheDisbursement.history.disbursementDate')}</th>
                  <th className="px-4 py-2.5" aria-hidden="true" />
                </tr>
              </thead>
              <tbody>
                {draftRows.map((row) => (
                  <tr key={row.id} className="border-t border-primary-600/10 dark:border-primary-500/10">
                    <td className={tableCellClass}>
                      <span className="font-semibold text-dark-900 dark:text-white">{formatCurrency(row.amount)}</span>
                    </td>
                    <td className={tableCellClass}>
                      {isEditMode ? (
                        <input
                          type="date"
                          value={row.draftDate}
                          onChange={(e) => handleDateChange(row.id, e.target.value)}
                          className={compactInputClass}
                        />
                      ) : (
                        <span className="text-dark-700 dark:text-gray-300 font-medium">{formatDate(row.draftDate)}</span>
                      )}
                    </td>
                    <td className={`${tableCellClass} text-right`}>
                      {isEditMode ? (
                        <button
                          type="button"
                          onClick={() => handleClearDate(row.id)}
                          disabled={!row.draftDate}
                          className="h-10 w-10 inline-flex items-center justify-center rounded-xl text-red-500 hover:bg-red-100/50 dark:hover:bg-red-500/10 transition-colors disabled:opacity-50"
                          aria-label={t('mortgage.trancheDisbursement.clearDateButton')}
                        >
                          <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 18L18 6M6 6l12 12" />
                          </svg>
                        </button>
                      ) : (
                        <span className="inline-block h-10 w-10" aria-hidden="true" />
                      )}
                    </td>
                  </tr>
                ))}

                {draftRows.length === 0 && (
                  <tr>
                    <td colSpan={3} className="px-4 py-8 text-center text-dark-500 dark:text-gray-400 font-semibold">
                      {t('mortgage.trancheDisbursement.empty')}
                    </td>
                  </tr>
                )}
              </tbody>
            </table>
          </div>
        </>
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
        />
      )}
    </div>
  );
}
