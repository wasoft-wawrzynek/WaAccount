import { useEffect, useMemo, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import {
  addOverpayment,
  deleteOverpayment,
  getMortgageSchedule,
  updateOverpayment
} from '../../api/mortgage/endpoints';
import type { MortgageSchedule } from '../../api/mortgage/models';
import type { ApiError } from '../../api';
import { EditorViewHeader } from './components/EditorViewHeader';
import { BusySpinnerIcon, ErrorAlert } from './components/EditorCommon';
import { formatCurrency, formatDate, fromInputDateToIso } from './helpers/editorFormatters';
import {
  cloneOverpaymentDraft,
  createNewOverpaymentDraft,
  hasOverpaymentsDraftChanges,
  mapOverpaymentsToDraftRows,
  type EditableOverpayment
} from './helpers/overpaymentsHelpers';

interface Props {
  mortgageId: number;
  schedule: MortgageSchedule | null;
  onBack: () => void;
  onSuccess: () => void;
}

export function OverpaymentsView({ mortgageId, schedule, onBack, onSuccess }: Props) {
  const { t } = useTranslation();
  const [currentSchedule, setCurrentSchedule] = useState<MortgageSchedule | null>(schedule);
  const [loading, setLoading] = useState(schedule === null);
  const [saving, setSaving] = useState(false);
  const [isEditMode, setIsEditMode] = useState(false);
  const [error, setError] = useState('');
  const [baselineRows, setBaselineRows] = useState<EditableOverpayment[]>([]);
  const [draftRows, setDraftRows] = useState<EditableOverpayment[]>([]);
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

    const mappedRows = mapOverpaymentsToDraftRows(currentSchedule.overpayments);
    setBaselineRows(mappedRows);
    setDraftRows(cloneOverpaymentDraft(mappedRows));
    setIsEditMode(false);
  }, [currentSchedule]);

  const hasUnsavedChanges = useMemo(() => hasOverpaymentsDraftChanges(baselineRows, draftRows), [baselineRows, draftRows]);

  const visibleRows = useMemo(
    () => draftRows.filter((row) => !row.isDeleted),
    [draftRows]
  );

  const handleEnterEditMode = () => {
    setError('');
    setIsEditMode(true);
  };

  const handleDiscard = () => {
    setDraftRows(cloneOverpaymentDraft(baselineRows));
    setError('');
    setIsEditMode(false);
  };

  const handleAddRow = () => {
    setDraftRows((prev) => [...prev, createNewOverpaymentDraft(`new-${nextRowId.current++}`)]);
  };

  const handleAmountChange = (rowKey: string, value: string) => {
    setDraftRows((prev) => prev.map((row) => (row.key === rowKey ? { ...row, amount: value } : row)));
  };

  const handleDateChange = (rowKey: string, value: string) => {
    setDraftRows((prev) => prev.map((row) => (row.key === rowKey ? { ...row, paymentDate: value } : row)));
  };

  const handleAmountBlur = (rowKey: string) => {
    setDraftRows((prev) => prev.map((row) => {
      if (row.key !== rowKey) {
        return row;
      }

      const parsed = Number.parseFloat(row.amount);
      if (!Number.isFinite(parsed)) {
        return row;
      }

      return { ...row, amount: parsed.toFixed(2) };
    }));
  };

  const handleRemove = (rowKey: string) => {
    setDraftRows((prev) => {
      const row = prev.find((candidate) => candidate.key === rowKey);
      if (!row) {
        return prev;
      }

      if (row.id === null) {
        return prev.filter((candidate) => candidate.key !== rowKey);
      }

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

    if (invalidAmount) {
      setError(t('mortgage.overpayment.validation.amountPositive'));
      return;
    }

    const baselineById = new Map(
      baselineRows
        .filter((row) => row.id !== null)
        .map((row) => [row.id as number, row])
    );

    setSaving(true);
    setError('');

    try {
      for (const row of draftRows) {
        if (!row.isDeleted || row.id === null) {
          continue;
        }

        await deleteOverpayment(mortgageId, row.id);
      }

      for (const row of activeRows) {
        const parsedAmount = Number.parseFloat(row.amount);
        const payload = {
          amount: parsedAmount,
          paymentDate: fromInputDateToIso(row.paymentDate)
        };

        if (row.id === null) {
          await addOverpayment(mortgageId, payload);
          continue;
        }

        const baseline = baselineById.get(row.id);
        if (!baseline) {
          continue;
        }

        const baselineAmount = Number.parseFloat(baseline.amount);
        const amountChanged = Number(parsedAmount.toFixed(2)) !== Number(baselineAmount.toFixed(2));
        const dateChanged = row.paymentDate !== baseline.paymentDate;

        if (amountChanged || dateChanged) {
          await updateOverpayment(mortgageId, row.id, payload);
        }
      }

      onSuccess();
    } catch (err) {
      setError((err as ApiError).message || t('common.error'));
    } finally {
      setSaving(false);
    }
  };

  const compactInputClass = 'h-10 w-full px-3 bg-light-100/40 dark:bg-black/30 border border-light-300 dark:border-dark-600 rounded-lg focus:ring-2 focus:ring-primary-600/30 dark:focus:ring-primary-500/50 focus:border-primary-600 dark:focus:border-primary-500 text-dark-900 dark:text-white placeholder-light-500 dark:placeholder-gray-500 transition-all duration-200 text-sm font-medium';
  const cellClass = 'px-4 py-2.5 align-middle';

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
    <div className="space-y-5">
      <EditorViewHeader title={t('mortgage.overpayment.title')} onBack={onBack} />

      <div className="overflow-x-auto">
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
              <th className="px-4 py-2.5 text-left font-bold text-dark-700 dark:text-gray-300">{t('mortgage.overpayment.history.paymentDate')}</th>
              <th className="px-4 py-2.5 text-right font-bold text-dark-700 dark:text-gray-300">{t('mortgage.overpayment.history.amount')}</th>
              <th className="px-4 py-2.5 text-right font-bold text-dark-700 dark:text-gray-300">{t('mortgage.overpayment.history.interest')}</th>
              <th className="px-4 py-2.5 text-right font-bold text-dark-700 dark:text-gray-300">{t('mortgage.overpayment.history.principalReduction')}</th>
              <th className="px-4 py-2.5" aria-hidden="true" />
            </tr>
          </thead>
          <tbody>
            {visibleRows.map((row) => (
              <tr key={row.key} className="border-t border-primary-600/10 dark:border-primary-500/10">
                <td className={cellClass}>
                  {isEditMode ? (
                    <input
                      type="date"
                      value={row.paymentDate}
                      onChange={(e) => handleDateChange(row.key, e.target.value)}
                      className={compactInputClass}
                      required
                    />
                  ) : (
                    <span className="text-dark-700 dark:text-gray-300 font-medium">{formatDate(row.paymentDate)}</span>
                  )}
                </td>
                <td className={`${cellClass} text-right`}>
                  {isEditMode ? (
                    <div className="ml-auto w-40 relative">
                      <input
                        type="number"
                        min="0.01"
                        step="0.01"
                        value={row.amount}
                        onChange={(e) => handleAmountChange(row.key, e.target.value)}
                        onBlur={() => handleAmountBlur(row.key)}
                        className={`${compactInputClass} pr-8 text-right`}
                        required
                      />
                      <span className="absolute right-3 top-1/2 -translate-y-1/2 text-light-500 dark:text-gray-500 font-bold">zł</span>
                    </div>
                  ) : (
                    <span className="font-semibold text-dark-900 dark:text-white">{formatCurrency(Number.parseFloat(row.amount))}</span>
                  )}
                </td>
                <td className={`${cellClass} text-right text-red-600 dark:text-red-400`}>
                  {formatCurrency(row.accruedInterest)}
                </td>
                <td className={`${cellClass} text-right text-green-600 dark:text-green-400`}>
                  {formatCurrency(row.principalReduction)}
                </td>
                <td className={`${cellClass} text-right`}>
                  {isEditMode ? (
                    <button
                      type="button"
                      onClick={() => handleRemove(row.key)}
                      className="h-10 w-10 inline-flex items-center justify-center rounded-xl text-red-500 hover:bg-red-100/50 dark:hover:bg-red-500/10 transition-colors"
                      aria-label={t('mortgage.overpayment.removeRowButton')}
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
            ))}

            {isEditMode && (
              <tr className="border-t border-primary-600/10 dark:border-primary-500/10">
                <td className={cellClass}>
                  <button
                    type="button"
                    onClick={handleAddRow}
                    className="h-10 w-10 inline-flex items-center justify-center rounded-xl border border-primary-600/30 dark:border-primary-500/30 text-primary-700 dark:text-primary-300 hover:border-primary-600/60 dark:hover:border-primary-500/60 transition-colors"
                    aria-label={t('mortgage.overpayment.addRowButton')}
                  >
                    <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                      <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M12 4v16m8-8H4" />
                    </svg>
                  </button>
                </td>
                <td className={cellClass}><span>&nbsp;</span></td>
                <td className={cellClass}><span>&nbsp;</span></td>
                <td className={cellClass}><span>&nbsp;</span></td>
                <td className={cellClass}><span>&nbsp;</span></td>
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

      <div className="flex min-h-10 items-center justify-between gap-3 flex-wrap">
        <div>
          {isEditMode && hasUnsavedChanges && (
            <span className="text-xs font-bold uppercase tracking-wide text-amber-700 dark:text-amber-300">
              {t('mortgage.overpayment.unsavedChanges')}
            </span>
          )}
        </div>
        <div className="flex items-center gap-3">
          {isEditMode ? (
            <>
              <button
                type="button"
                onClick={handleDiscard}
                disabled={saving}
                className="px-4 py-2 rounded-xl border border-light-400 dark:border-dark-500 text-sm font-bold text-dark-700 dark:text-gray-300 hover:border-light-500 dark:hover:border-dark-400 transition-all disabled:opacity-50"
              >
                {t('common.discard')}
              </button>
              <button
                type="button"
                onClick={handleSave}
                disabled={saving || !hasUnsavedChanges}
                className="px-4 py-2 rounded-xl bg-gradient-to-r from-primary-500 to-primary-400 text-black text-sm font-black hover:from-primary-400 hover:to-primary-500 transition-all disabled:opacity-50 inline-flex items-center gap-2"
              >
                {saving ? (
                  <>
                    <BusySpinnerIcon />
                    <span>{t('common.processing')}</span>
                  </>
                ) : (
                  <span>{t('common.save')}</span>
                )}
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

      <ErrorAlert message={error} />
    </div>
  );
}
