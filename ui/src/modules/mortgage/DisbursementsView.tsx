import { useEffect, useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import {
  getMortgageSchedule,
  setDisbursementDate
} from '../../api/mortgage/endpoints';
import type { MortgageSchedule } from '../../api/mortgage/models';
import type { ApiError } from '../../api';
import { EditorViewHeader } from './components/EditorViewHeader';
import { BusySpinnerIcon, ErrorAlert } from './components/EditorCommon';
import { formatCurrency, formatDate, fromInputDateToIso } from './helpers/editorFormatters';
import {
  cloneDisbursementDraft,
  hasDisbursementDraftChanges,
  mapDisbursementsToDraftRows,
  type EditableDisbursement
} from './helpers/disbursementsHelpers';

interface Props {
  mortgageId: number;
  schedule: MortgageSchedule | null;
  onBack: () => void;
  onSuccess: () => void;
}

export function DisbursementsView({ mortgageId, schedule, onBack, onSuccess }: Props) {
  const { t } = useTranslation();
  const [currentSchedule, setCurrentSchedule] = useState<MortgageSchedule | null>(schedule);
  const [loading, setLoading] = useState(schedule === null);
  const [saving, setSaving] = useState(false);
  const [isEditMode, setIsEditMode] = useState(false);
  const [error, setError] = useState('');
  const [baselineRows, setBaselineRows] = useState<EditableDisbursement[]>([]);
  const [draftRows, setDraftRows] = useState<EditableDisbursement[]>([]);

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

    const mappedRows = mapDisbursementsToDraftRows(currentSchedule.disbursements);
    setBaselineRows(mappedRows);
    setDraftRows(cloneDisbursementDraft(mappedRows));
    setIsEditMode(false);
  }, [currentSchedule]);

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
      <EditorViewHeader title={t('mortgage.trancheDisbursement.title')} onBack={onBack} />

      <div className="overflow-x-auto">
        <table className="w-full text-sm table-fixed">
          <colgroup>
            <col className="w-[210px]" />
            <col className="w-[220px]" />
            <col className="w-[72px]" />
          </colgroup>
          <thead>
            <tr className="border-b border-primary-600/20 dark:border-primary-500/20">
              <th className="px-4 py-2.5 text-left font-bold text-dark-700 dark:text-gray-300">{t('mortgage.trancheDisbursement.history.amount')}</th>
              <th className="px-4 py-2.5 text-left font-bold text-dark-700 dark:text-gray-300">{t('mortgage.trancheDisbursement.history.disbursementDate')}</th>
              <th className="px-4 py-2.5" aria-hidden="true" />
            </tr>
          </thead>
          <tbody>
            {draftRows.map((row) => (
              <tr key={row.id} className="border-t border-primary-600/10 dark:border-primary-500/10">
                <td className={cellClass}>
                  <span className="font-semibold text-dark-900 dark:text-white">{formatCurrency(row.amount)}</span>
                </td>
                <td className={cellClass}>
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
                <td className={`${cellClass} text-right`}>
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

      <div className="flex min-h-10 items-center justify-between gap-3 flex-wrap">
        <div>
          {isEditMode && hasUnsavedChanges && (
            <span className="text-xs font-bold uppercase tracking-wide text-amber-700 dark:text-amber-300">
              {t('mortgage.trancheDisbursement.unsavedChanges')}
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
