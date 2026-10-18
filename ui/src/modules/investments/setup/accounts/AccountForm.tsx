import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import type { AccountDto } from '../../../../api/investments/models';
import { inputClass, labelClass } from '../../shared/helpers';
import { AppSelect } from '../../../../components/ui/AppSelect';

interface Props {
  account?: AccountDto;
  onSaved?: () => void;
  onCancel?: () => void;
}

export function AccountForm({ account, onSaved, onCancel }: Props) {
  const { t } = useTranslation();
  const [name, setName] = useState(account?.name ?? '');
  const [currency, setCurrency] = useState(account?.currency ?? 'PLN');
  const [accountType, setAccountType] = useState(account?.accountType ?? '');

  const currencyOptions = [
    { value: 'PLN', label: 'PLN' },
    { value: 'EUR', label: 'EUR' },
    { value: 'USD', label: 'USD' },
  ];

  const accountTypeOptions = [
    { value: 'InterestBearing', label: t('investments.accounts.accountTypes.InterestBearing') },
    { value: 'MarketValue', label: t('investments.accounts.accountTypes.MarketValue') },
  ];

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    onSaved?.();
  };

  return (
    <form onSubmit={handleSubmit} className="space-y-4">
      <div>
        <label className={labelClass}>{t('investments.accounts.name')}</label>
        <input value={name} onChange={e => setName(e.target.value)} className={inputClass} />
      </div>

      <div className="grid grid-cols-2 gap-4">
        <div>
          <label className={labelClass}>{t('investments.accounts.currency')}</label>
          <AppSelect value={currency} onChange={setCurrency} options={currencyOptions} size="md" />
        </div>
        <div>
          <label className={labelClass}>{t('investments.accounts.accountType')}</label>
          <AppSelect value={accountType} onChange={setAccountType} options={accountTypeOptions} size="md" placeholder={t('investments.accounts.accountType')} />
        </div>
      </div>

      <div className="flex gap-3 pt-1">
        <button type="submit" className="flex-1 flex items-center justify-center gap-2 rounded-xl bg-dark-900 px-4 py-3 font-bold text-white disabled:opacity-50 dark:bg-primary-500 dark:text-black">{t('common.save')}</button>
        <button type="button" onClick={onCancel} className="rounded-xl border border-light-300 px-4 py-3 font-bold text-dark-700 hover:bg-light-100 dark:border-dark-600 dark:text-gray-300 dark:hover:bg-dark-800">{t('common.cancel')}</button>
      </div>
    </form>
  );
}
