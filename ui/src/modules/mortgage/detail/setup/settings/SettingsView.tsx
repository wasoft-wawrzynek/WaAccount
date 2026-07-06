import { useEffect, useState } from 'react';
import { createPortal } from 'react-dom';
import { useTranslation } from 'react-i18next';
import { getMortgageSettings, updateMortgageSettings } from '../../../../../api/mortgage/endpoints';
import type { ApiError } from '../../../../../api';
import { EditorViewHeader } from '../../../shared/components/EditorViewHeader';
import { ErrorAlert, LoadingSpinner } from '../../../shared/components/EditorCommon';
import { inputClass, labelClass } from '../../../shared/styles';

interface Props {
  mortgageId: number;
  onBack: () => void;
  onSuccess: () => void;
  hideBackButton?: boolean;
}

export function SettingsView({ mortgageId, onBack, onSuccess, hideBackButton = false }: Props) {
  const { t } = useTranslation();

  const [loading, setLoading] = useState(true);
  const [isEditMode, setIsEditMode] = useState(false);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');

  const [baselineValue, setBaselineValue] = useState('');
  const [draftValue, setDraftValue] = useState('');

  useEffect(() => {
    let isActive = true;
    const load = async () => {
      setLoading(true);
      setError('');
      try {
        const data = await getMortgageSettings(mortgageId);
        if (!isActive) return;
        const value = data.targetMonthlyPayment != null ? String(data.targetMonthlyPayment) : '';
        setBaselineValue(value);
        setDraftValue(value);
      } catch (err) {
        if (isActive) setError((err as ApiError).message || t('common.error'));
      } finally {
        if (isActive) setLoading(false);
      }
    };
    void load();
    return () => { isActive = false; };
  }, [mortgageId, t]);

  const hasUnsavedChanges = draftValue !== baselineValue;

  const handleEnterEditMode = () => {
    setError('');
    setIsEditMode(true);
  };

  const handleDiscard = () => {
    setDraftValue(baselineValue);
    setError('');
    setIsEditMode(false);
  };

  const handleSave = async () => {
    const trimmed = draftValue.trim();
    const parsed = trimmed === '' ? null : Number.parseFloat(trimmed);

    if (parsed !== null && (!Number.isFinite(parsed) || parsed <= 0)) {
      setError(t('mortgage.settings.validation.amountPositive'));
      return;
    }

    setSaving(true);
    setError('');
    try {
      await updateMortgageSettings(mortgageId, { targetMonthlyPayment: parsed });
      setBaselineValue(draftValue);
      setIsEditMode(false);
      onSuccess();
    } catch (err) {
      setError((err as ApiError).message || t('common.error'));
    } finally {
      setSaving(false);
    }
  };

  if (loading) {
    return <LoadingSpinner />;
  }

  return (
    <div className={`space-y-6${isEditMode ? ' pb-24 md:pb-0' : ''}`}>
      <EditorViewHeader
        title={t('mortgage.settings.title')}
        onBack={onBack}
        hideBackButton={hideBackButton}
        isEditMode={isEditMode}
        saving={saving}
        hasUnsavedChanges={hasUnsavedChanges}
        onEnterEditMode={handleEnterEditMode}
        onDiscard={handleDiscard}
        onSave={handleSave}
      />

      {error && <ErrorAlert message={error} />}

      <div className="bg-white/40 dark:bg-dark-800/50 rounded-2xl border border-light-200/60 dark:border-dark-700/50 p-6 space-y-2">
        <label className={labelClass}>
          {t('mortgage.settings.targetMonthlyPaymentLabel')}
          <span className="ml-2 text-xs font-normal text-dark-500 dark:text-gray-500 normal-case tracking-normal">
            {t('mortgage.settings.optional')}
          </span>
        </label>
        <p className="text-sm text-dark-600 dark:text-gray-400">
          {t('mortgage.settings.targetMonthlyPaymentHint')}
        </p>
        {isEditMode ? (
          <input
            type="number"
            min="0"
            step="0.01"
            value={draftValue}
            onChange={(e) => setDraftValue(e.target.value)}
            placeholder={t('mortgage.settings.targetMonthlyPaymentPlaceholder')}
            className={inputClass}
          />
        ) : (
          <p className="text-lg font-semibold text-dark-900 dark:text-white py-3">
            {baselineValue !== ''
              ? `${Number(baselineValue).toLocaleString()} PLN`
              : <span className="text-dark-400 dark:text-gray-500 font-normal italic">{t('mortgage.settings.notSet')}</span>
            }
          </p>
        )}
      </div>

      {createPortal(
        <div className="fixed bottom-6 right-4 z-[9999] md:hidden flex flex-row items-center gap-3">
          {isEditMode ? (
            <>
              <button
                type="button"
                onClick={handleDiscard}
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
            </>
          ) : (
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
          )}
        </div>,
        document.body
      )}
    </div>
  );
}

