import { useState, useMemo } from 'react';
import { useTranslation } from 'react-i18next';
import { setInterestRates } from '../../../../../api/mortgage/endpoints';
import type { InterestRateChange } from '../../../../../api/mortgage/models';
import type { ApiError } from '../../../../../api';
import { fromInputDateToIso, toInputDate } from '../../../shared/helpers';
import { inputClass, labelClass } from '../../../shared/styles';
import { QuickAddModal } from '../../../shared/components/QuickAddModal';
import { AppNumberInput } from '../../../../../components/ui/AppNumberInput';

interface Props {
  mortgageId: number;
  existingRateChanges: InterestRateChange[];
  cadenceInMonths: number | null;
  onSuccess: () => void;
  onCancel: () => void;
}

const getTodayInputDate = () => new Date().toISOString().slice(0, 10);

const addMonthsToInputDate = (inputDate: string, months: number): string => {
  const match = inputDate.match(/^(\d{4}-\d{2}-\d{2})/);
  if (!match) return '';
  const utcDate = new Date(`${match[1]}T00:00:00.000Z`);
  utcDate.setUTCMonth(utcDate.getUTCMonth() + months);
  const y = utcDate.getUTCFullYear();
  const m = String(utcDate.getUTCMonth() + 1).padStart(2, '0');
  const d = String(utcDate.getUTCDate()).padStart(2, '0');
  return `${y}-${m}-${d}`;
};

export function AddRateChangeModal({ mortgageId, existingRateChanges, cadenceInMonths, onSuccess, onCancel }: Props) {
  const { t } = useTranslation();

  const sortedRates = useMemo(
    () => [...existingRateChanges].sort((a, b) => new Date(a.effectiveDate).getTime() - new Date(b.effectiveDate).getTime()),
    [existingRateChanges]
  );

  const hasExistingRates = sortedRates.length > 0;

  const computedNextDate = useMemo((): string | null => {
    if (!hasExistingRates || cadenceInMonths === null) return null;
    const lastInputDate = toInputDate(sortedRates[sortedRates.length - 1].effectiveDate);
    return lastInputDate ? addMonthsToInputDate(lastInputDate, cadenceInMonths) : null;
  }, [hasExistingRates, cadenceInMonths, sortedRates]);

  const [firstRateDate, setFirstRateDate] = useState(getTodayInputDate());
  const [ratePercent, setRatePercent] = useState('');
  const [isSaving, setIsSaving] = useState(false);
  const [error, setError] = useState('');

  const handleConfirm = async () => {
    if (!hasExistingRates && !firstRateDate) {
      setError(t('mortgage.rateChange.firstRateDateRequired'));
      return;
    }
    const parsedPercent = Number.parseFloat(ratePercent);
    if (!Number.isFinite(parsedPercent) || parsedPercent < 0) {
      setError(t('mortgage.rateChange.invalidRate'));
      return;
    }

    const newRate = parsedPercent / 100;
    const existingRateValues = sortedRates.map((r) => r.newWiborRate);
    const allRates = [...existingRateValues, newRate];

    setIsSaving(true);
    setError('');
    try {
      await setInterestRates(mortgageId, {
        firstRateDate: hasExistingRates ? undefined : fromInputDateToIso(firstRateDate),
        rates: allRates,
      });
      onSuccess();
    } catch (err) {
      setError((err as ApiError).message || t('common.error'));
    } finally {
      setIsSaving(false);
    }
  };

  return (
    <QuickAddModal
      title={t('mortgage.rateChange.addModal.title')}
      onCancel={onCancel}
      onConfirm={handleConfirm}
      isSaving={isSaving}
      error={error}
    >
      {!hasExistingRates ? (
        <div>
          <label className={labelClass} htmlFor="rate-first-date">
            {t('mortgage.rateChange.firstRateDateLabel')}
          </label>
          <input
            id="rate-first-date"
            type="date"
            value={firstRateDate}
            onChange={(e) => setFirstRateDate(e.target.value)}
            className={inputClass}
            required
          />
        </div>
      ) : (
        <div>
          <p className="text-xs font-bold text-dark-700 dark:text-gray-400 uppercase tracking-wide mb-1.5">
            {t('mortgage.rateChange.addModal.computedDateLabel')}
          </p>
          <p className="text-sm font-semibold text-dark-900 dark:text-white">
            {computedNextDate
              ? new Date(`${computedNextDate}T00:00:00Z`).toLocaleDateString(undefined, { year: 'numeric', month: 'long', day: 'numeric', timeZone: 'UTC' })
              : t('mortgage.rateChange.addModal.dateAutoComputed')}
          </p>
        </div>
      )}
      <div>
        <label className={labelClass} htmlFor="wibor-rate">
          {t('mortgage.rateChange.history.wiborRate')}
        </label>
        <div className="relative">
          <AppNumberInput
            id="wibor-rate"
            min="0"
            step="0.01"
            value={ratePercent}
            onChange={(e) => setRatePercent(e.target.value)}
            onBlur={() => {
              const parsed = Number.parseFloat(ratePercent);
              if (Number.isFinite(parsed)) setRatePercent(parsed.toFixed(2));
            }}
            placeholder="0.00"
            className={`${inputClass} pr-12`}
            required
          />
          <span className="absolute right-4 top-1/2 -translate-y-1/2 text-light-500 dark:text-gray-500 font-bold pointer-events-none">
            %
          </span>
        </div>
      </div>
    </QuickAddModal>
  );
}
