import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { createAccount, updateAccount } from '../../../api/investments/endpoints';
import type { AccountDto, AccountType, LiquidityType, CreateAccountRequest, UpdateAccountRequest } from '../../../api/investments/models';
import { inputClass, labelClass, ACCOUNT_TYPE_LABELS, LIQUIDITY_TYPE_LABELS } from '../shared/helpers';
import { AppSelect } from '../../../components/ui/AppSelect';
import { AppNumberInput } from '../../../components/ui/AppNumberInput';

const ACCOUNT_TYPES: AccountType[] = ['Savings', 'Bonds', 'Fund', 'ETF', 'Crypto', 'Currency', 'Other'];
const LIQUIDITY_TYPES: LiquidityType[] = ['Immediate', 'Short', 'Locked'];
const CURRENCIES = ['PLN', 'EUR', 'USD', 'GBP', 'CHF', 'CZK'];

interface Props {
  account?: AccountDto;
  onSaved: () => void;
  onCancel: () => void;
}

export function AccountForm({ account, onSaved, onCancel }: Props) {
  const { t } = useTranslation();
  const [name, setName] = useState(account?.name ?? '');
  const [description, setDescription] = useState(account?.description ?? '');
  const [currency, setCurrency] = useState(account?.currency ?? 'PLN');
  const [accountType, setAccountType] = useState<AccountType>(account?.accountType ?? 'Savings');
  const [liquidityType, setLiquidityType] = useState<LiquidityType>(account?.liquidityType ?? 'Immediate');
  const [sortOrder, setSortOrder] = useState(account?.sortOrder ?? 0);
  const [isActive, setIsActive] = useState(account?.isActive ?? true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setSaving(true);
    setError(null);
    try {
      if (account) {
        const req: UpdateAccountRequest = { name, description: description || null, currency, accountType, liquidityType, isActive, sortOrder };
        await updateAccount(account.id, req);
      } else {
        const req: CreateAccountRequest = { name, description: description || null, currency, accountType, liquidityType, sortOrder };
        await createAccount(req);
      }
      onSaved();
    } catch {
      setError(t('common.error'));
    } finally {
      setSaving(false);
    }
  };

  return (
    <form onSubmit={handleSubmit} className="space-y-5">
      <h3 className="text-xl font-black text-dark-900 dark:text-white">
        {account ? t('investments.accounts.edit') : t('investments.accounts.addNew')}
      </h3>

      <div>
        <label className={labelClass}>{t('investments.accounts.name')}</label>
        <input className={inputClass} value={name} onChange={e => setName(e.target.value)} required />
      </div>

      <div>
        <label className={labelClass}>{t('investments.accounts.description')}</label>
        <input className={inputClass} value={description} onChange={e => setDescription(e.target.value)} />
      </div>

      <div className="grid grid-cols-2 gap-4">
        <div>
          <label className={labelClass}>{t('investments.accounts.currency')}</label>
          <AppSelect
            value={currency}
            options={[
              ...CURRENCIES.map(c => ({ value: c, label: c })),
              { value: '__custom', label: 'Inna...' },
            ]}
            onChange={setCurrency}
            required
          />
        </div>
        <div>
          <label className={labelClass}>{t('investments.accounts.sortOrder')}</label>
          <AppNumberInput className={inputClass} value={sortOrder} onChange={e => setSortOrder(Number(e.target.value))} />
        </div>
      </div>

      <div>
        <label className={labelClass}>{t('investments.accounts.accountType')}</label>
        <AppSelect
          value={accountType}
          options={ACCOUNT_TYPES.map(at => ({ value: at, label: ACCOUNT_TYPE_LABELS[at] ?? at }))}
          onChange={(value) => setAccountType(value as AccountType)}
          required
        />
      </div>

      <div>
        <label className={labelClass}>{t('investments.accounts.liquidityType')}</label>
        <AppSelect
          value={liquidityType}
          options={LIQUIDITY_TYPES.map(l => ({ value: l, label: LIQUIDITY_TYPE_LABELS[l] ?? l }))}
          onChange={(value) => setLiquidityType(value as LiquidityType)}
          required
        />
      </div>

      {account && (
        <div className="flex items-center gap-3">
          <input type="checkbox" id="isActive" checked={isActive} onChange={e => setIsActive(e.target.checked)} className="h-4 w-4 rounded" />
          <label htmlFor="isActive" className="text-sm font-bold text-dark-900 dark:text-white">{t('investments.accounts.isActive')}</label>
        </div>
      )}

      {error && <p className="text-sm text-red-600 dark:text-red-400">{error}</p>}

      <div className="flex gap-3">
        <button type="submit" disabled={saving} className="rounded-xl bg-dark-900 px-6 py-3 font-bold text-white transition-colors hover:bg-dark-800 disabled:opacity-50 dark:bg-primary-500 dark:text-black dark:hover:bg-primary-400">
          {saving ? t('common.saving') : t('common.save')}
        </button>
        <button type="button" onClick={onCancel} className="rounded-xl border border-light-300 px-6 py-3 font-bold text-dark-700 transition-colors hover:bg-light-100 dark:border-dark-600 dark:text-gray-300 dark:hover:bg-dark-800">
          {t('common.cancel')}
        </button>
      </div>
    </form>
  );
}
