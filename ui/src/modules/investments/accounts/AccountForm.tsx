import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { createAccount, updateAccount } from '../../../api/investments/endpoints';
import type { AccountDto, AccountType, LiquidityType, CreateAccountRequest, UpdateAccountRequest } from '../../../api/investments/models';
import { AccountTypeEnum, LiquidityTypeEnum } from '../../../api/investments/models';
import { inputClass, labelClass, ACCOUNT_TYPE_LABELS, LIQUIDITY_TYPE_LABELS } from '../shared/helpers';
import { AppSelect } from '../../../components/ui/AppSelect';

const ACCOUNT_TYPES: AccountType[] = ['InterestBearing', 'MarketValue'];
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
  const [accountType, setAccountType] = useState<AccountType>(account?.accountType ?? 'InterestBearing');
  const [liquidityType, setLiquidityType] = useState<LiquidityType>(account?.liquidityType ?? 'Immediate');
  const [isActive, setIsActive] = useState(account?.isActive ?? true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setSaving(true);
    setError(null);
    try {
      if (account) {
        const req: UpdateAccountRequest = { name, description: description || null, currency, accountType: AccountTypeEnum[accountType], liquidityType: LiquidityTypeEnum[liquidityType], isActive, sortOrder: account.sortOrder };
        await updateAccount(account.id, req);
      } else {
        const req: CreateAccountRequest = { name, description: description || null, currency, accountType: AccountTypeEnum[accountType], liquidityType: LiquidityTypeEnum[liquidityType], sortOrder: 0 };
        await createAccount(req);
      }
      onSaved();
    } catch {
      setError(t('common.error'));
    } finally {
      setSaving(false);
    }
  };

  const isEditing = Boolean(account);

  return (
    <div className="rounded-2xl border border-light-200 bg-white/50 p-8 shadow-sm dark:border-dark-700 dark:bg-dark-900/50">
      <div className="mb-8 flex items-center gap-4">
        <div className="flex h-12 w-12 items-center justify-center rounded-xl bg-primary-500/10 dark:bg-primary-500/20">
          <svg className="h-6 w-6 text-primary-600 dark:text-primary-400" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            {isEditing
              ? <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M11 5H6a2 2 0 00-2 2v11a2 2 0 002 2h11a2 2 0 002-2v-5m-1.414-9.414a2 2 0 112.828 2.828L11.828 15H9v-2.828l8.586-8.586z" />
              : <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 4v16m8-8H4" />
            }
          </svg>
        </div>
        <div>
          <h2 className="text-2xl font-black text-dark-900 dark:text-white">
            {isEditing ? t('investments.accounts.edit') : t('investments.accounts.addNew')}
          </h2>
          {!isEditing && (
            <p className="mt-1 text-sm text-light-500 dark:text-gray-400">
              {t('investments.accounts.addNewHint')}
            </p>
          )}
        </div>
      </div>

      <form onSubmit={handleSubmit} className="space-y-6">
        {/* Name + Description */}
        <div className="grid gap-5 sm:grid-cols-2">
          <div>
            <label className={labelClass}>{t('investments.accounts.name')}</label>
            <input className={inputClass} value={name} onChange={e => setName(e.target.value)} required autoFocus />
          </div>
          <div>
            <label className={labelClass}>{t('investments.accounts.description')}</label>
            <input className={inputClass} value={description} onChange={e => setDescription(e.target.value)} />
          </div>
        </div>

        {/* Type + Liquidity */}
        <div className="grid gap-5 sm:grid-cols-2">
          <div>
            <label className={labelClass}>{t('investments.accounts.accountType')}</label>
            <AppSelect
              value={accountType}
              options={ACCOUNT_TYPES.map(at => ({ value: at, label: ACCOUNT_TYPE_LABELS[at] ?? at }))}
              onChange={(value) => setAccountType(value as AccountType)}
              required
            />
            <p className="mt-1.5 text-xs text-light-500 dark:text-gray-500">
              {accountType === 'InterestBearing'
                ? t('investments.accounts.typeHintInterest')
                : t('investments.accounts.typeHintMarket')}
            </p>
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
        </div>

        {/* Currency */}
        <div className="max-w-xs">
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

        {/* Active toggle (edit only) */}
        {isEditing && (
          <label className="flex cursor-pointer items-center gap-3 rounded-xl border border-light-200 p-4 transition-colors hover:bg-light-50 dark:border-dark-700 dark:hover:bg-dark-800">
            <input
              type="checkbox"
              checked={isActive}
              onChange={e => setIsActive(e.target.checked)}
              className="h-4 w-4 rounded accent-primary-500"
            />
            <div>
              <p className="text-sm font-bold text-dark-900 dark:text-white">{t('investments.accounts.isActive')}</p>
              <p className="text-xs text-light-500 dark:text-gray-400">{t('investments.accounts.isActiveHint')}</p>
            </div>
          </label>
        )}

        {error && (
          <p className="rounded-lg bg-red-50 px-4 py-3 text-sm font-medium text-red-700 dark:bg-red-900/20 dark:text-red-400">
            {error}
          </p>
        )}

        <div className="flex gap-3 pt-2">
          <button
            type="submit"
            disabled={saving}
            className="flex items-center gap-2 rounded-xl bg-dark-900 px-6 py-3 font-bold text-white transition-colors hover:bg-dark-800 disabled:opacity-50 dark:bg-primary-500 dark:text-black dark:hover:bg-primary-400"
          >
            {saving && (
              <svg className="h-4 w-4 animate-spin" fill="none" viewBox="0 0 24 24">
                <circle className="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" strokeWidth="4" />
                <path className="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4z" />
              </svg>
            )}
            {saving ? t('common.saving') : t('common.save')}
          </button>
          <button
            type="button"
            onClick={onCancel}
            className="rounded-xl border border-light-300 px-6 py-3 font-bold text-dark-700 transition-colors hover:bg-light-100 dark:border-dark-600 dark:text-gray-300 dark:hover:bg-dark-800"
          >
            {t('common.cancel')}
          </button>
        </div>
      </form>
    </div>
  );
}
