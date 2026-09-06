import { useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { getMortgageSettings, updateMortgageSettings } from '../../../../../api/mortgage/endpoints';
import type { ApiError } from '../../../../../api';
import { EditorViewHeader } from '../../../shared/components/EditorViewHeader';
import { ErrorAlert, LoadingSpinner } from '../../../shared/components/EditorCommon';
import { MobileEditorFab } from '../../../shared/components/MobileEditorFab';
import { inputClass, labelClass } from '../../../shared/styles';
import { AppNumberInput } from '../../../../../components/ui/AppNumberInput';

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
          <AppNumberInput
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

      <MobileEditorFab
        isEditMode={isEditMode}
        saving={saving}
        hasUnsavedChanges={hasUnsavedChanges}
        onEnterEditMode={handleEnterEditMode}
        onDiscard={handleDiscard}
        onSave={handleSave}
      />
    </div>
  );
}

