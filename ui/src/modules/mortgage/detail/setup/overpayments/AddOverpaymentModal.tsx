import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { addOverpayment } from '../../../../../api/mortgage/endpoints';
import type { ApiError } from '../../../../../api';
import { fromInputDateToIso } from '../../../shared/helpers';
import { inputClass, labelClass } from '../../../shared/styles';
import { QuickAddModal } from '../../../shared/components/QuickAddModal';
import { AppNumberInput } from '../../../../../components/ui/AppNumberInput';

interface Props {
  mortgageId: number;
  initialDate?: string;
  initialAmount?: string;
  onSuccess: () => void;
  onCancel: () => void;
}

const getTodayInputDate = () => new Date().toISOString().slice(0, 10);

export function AddOverpaymentModal({ mortgageId, initialDate, initialAmount, onSuccess, onCancel }: Props) {
  const { t } = useTranslation();
  const [paymentDate, setPaymentDate] = useState(initialDate || getTodayInputDate());
  const [amount, setAmount] = useState(initialAmount || '');
  const [isSaving, setIsSaving] = useState(false);
  const [error, setError] = useState('');

  const handleConfirm = async () => {
    if (!paymentDate) {
      setError(t('mortgage.overpayment.validation.dateRequired'));
      return;
    }
    const parsedAmount = Number.parseFloat(amount);
    if (!Number.isFinite(parsedAmount) || parsedAmount <= 0) {
      setError(t('mortgage.overpayment.validation.amountPositive'));
      return;
    }

    setIsSaving(true);
    setError('');
    try {
      await addOverpayment(mortgageId, { amount: parsedAmount, paymentDate: fromInputDateToIso(paymentDate) });
      onSuccess();
    } catch (err) {
      setError((err as ApiError).message || t('common.error'));
    } finally {
      setIsSaving(false);
    }
  };

  return (
    <QuickAddModal
      title={t('mortgage.overpayment.addModal.title')}
      onCancel={onCancel}
      onConfirm={handleConfirm}
      isSaving={isSaving}
      error={error}
    >
      <div>
        <label className={labelClass} htmlFor="overpayment-date">
          {t('mortgage.overpayment.history.paymentDate')}
        </label>
        <input
          id="overpayment-date"
          type="date"
          value={paymentDate}
          onChange={(e) => setPaymentDate(e.target.value)}
          className={inputClass}
          required
        />
      </div>
      <div>
        <label className={labelClass} htmlFor="overpayment-amount">
          {t('mortgage.overpayment.history.amount')}
        </label>
        <div className="relative">
          <AppNumberInput
            id="overpayment-amount"
            min="0.01"
            step="0.01"
            value={amount}
            onChange={(e) => setAmount(e.target.value)}
            onBlur={() => {
              const parsed = Number.parseFloat(amount);
              if (Number.isFinite(parsed)) setAmount(parsed.toFixed(2));
            }}
            placeholder="0.00"
            className={`${inputClass} pr-12`}
            required
          />
          <span className="absolute right-4 top-1/2 -translate-y-1/2 text-light-500 dark:text-gray-500 font-bold pointer-events-none">
            zł
          </span>
        </div>
      </div>
    </QuickAddModal>
  );
}
