import { useId, useState, type FormEvent } from 'react';
import { useTranslation } from 'react-i18next';
import type { ApiError } from '../../../api';
import {
  createInvestmentsAccount,
  getInvestmentsCurrencies,
  updateInvestmentsAccount,
} from '../../../api/investments/endpoints';
import {
  InvestmentAccountKind,
  InvestmentAccountLiquidity,
  type AccountItem,
} from '../../../api/investments/models';
import { AppButton } from '../../../components/ui/AppButton';
import { AppSelect, type SelectOption } from '../../../components/ui/AppSelect';
import { ErrorBanner } from '../../../components/ui/ErrorBanner';
import { compactLabelClass, inputClass } from '../../../components/ui/formStyles';
import { Modal } from '../../../components/ui/Modal';
import { useAsyncData } from '../../../hooks/useAsyncData';
import { MAIN_CURRENCY_CODE } from '../shared/currency';

/** Loans are created as loans, so the kind select offers only the own-funds kinds. */
const ACCOUNT_KINDS = [InvestmentAccountKind.CapitalProtected, InvestmentAccountKind.MarketValued] as const;
const LIQUIDITIES = [
  InvestmentAccountLiquidity.Instant,
  InvestmentAccountLiquidity.Delayed,
  InvestmentAccountLiquidity.LockedUntilRetirement,
] as const;
const KIND_LABEL_KEYS: Record<(typeof ACCOUNT_KINDS)[number], string> = {
  [InvestmentAccountKind.CapitalProtected]: 'investments.accountKind.CapitalProtected',
  [InvestmentAccountKind.MarketValued]: 'investments.accountKind.MarketValued',
};
const LIQUIDITY_LABEL_KEYS: Record<InvestmentAccountLiquidity, string> = {
  [InvestmentAccountLiquidity.Instant]: 'investments.accountLiquidity.Instant',
  [InvestmentAccountLiquidity.Delayed]: 'investments.accountLiquidity.Delayed',
  [InvestmentAccountLiquidity.LockedUntilRetirement]: 'investments.accountLiquidity.LockedUntilRetirement',
};

interface Props {
  /** The account to edit; omit to create one. */
  account?: AccountItem;
  onClose: () => void;
  /** Called after saving; the modal is expected to be unmounted. */
  onSaved: () => void;
}

/** Add/edit account dialog. Mount it only while it is open. */
export function AccountFormModal({ account, onClose, onSaved }: Props) {
  const { t } = useTranslation();
  const fieldId = useId();
  const isEditing = account !== undefined;
  const [name, setName] = useState(account?.name ?? '');
  const [currencyCode, setCurrencyCode] = useState(account?.currencyCode ?? MAIN_CURRENCY_CODE);
  const [kind, setKind] = useState<InvestmentAccountKind>(account?.kind ?? InvestmentAccountKind.CapitalProtected);
  const [liquidity, setLiquidity] = useState<InvestmentAccountLiquidity>(account?.liquidity ?? InvestmentAccountLiquidity.Instant);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');
  // A failed currency list only leaves the fallback option below; the server validates the code anyway.
  const { data: currencies } = useAsyncData(getInvestmentsCurrencies, []);

  const close = () => {
    if (!saving) {
      onClose();
    }
  };

  const submit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();

    const normalizedName = name.trim();
    const normalizedCurrency = currencyCode.trim().toUpperCase();

    if (!normalizedName) {
      setError(t('investments.edit.accountNameRequired'));
      return;
    }

    if (!/^[A-Z]{3}$/.test(normalizedCurrency)) {
      setError(t('investments.edit.accountCurrencyInvalid'));
      return;
    }

    try {
      setSaving(true);
      setError('');
      const request = { name: normalizedName, currencyCode: normalizedCurrency, kind, liquidity };
      if (account) {
        await updateInvestmentsAccount(account.id, request);
      } else {
        await createInvestmentsAccount(request);
      }
      onSaved();
    } catch (err) {
      setError((err as ApiError).message || t('common.error'));
      setSaving(false);
    }
  };

  // Until the list loads (or if it fails), still offer the current code.
  const loadedOptions: SelectOption[] = (currencies ?? []).map((item) => ({ value: item.code, label: `${item.code} · ${item.name}` }));
  const currencyOptions = loadedOptions.some((option) => option.value === currencyCode)
    ? loadedOptions
    : [{ value: currencyCode, label: currencyCode }, ...loadedOptions];

  return (
    <Modal
      open
      title={isEditing ? t('investments.edit.accountEditTitle') : t('investments.edit.accountAddTitle')}
      onClose={close}
    >
      <form className="space-y-4" onSubmit={submit}>
        <div>
          <label htmlFor={`${fieldId}-name`} className={compactLabelClass}>{t('investments.edit.accountNameLabel')}</label>
          <input
            id={`${fieldId}-name`}
            type="text"
            value={name}
            onChange={(event) => setName(event.target.value)}
            className={inputClass}
            placeholder={t('investments.edit.accountNamePlaceholder')}
            disabled={saving}
          />
        </div>

        <div>
          <label htmlFor={`${fieldId}-currency`} className={compactLabelClass}>{t('investments.edit.accountCurrencyLabel')}</label>
          <AppSelect
            id={`${fieldId}-currency`}
            value={currencyCode}
            onChange={setCurrencyCode}
            options={currencyOptions}
            required
            // The backend rejects currency changes after creation.
            disabled={saving || isEditing}
          />
        </div>

        <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
          <div>
            <label htmlFor={`${fieldId}-kind`} className={compactLabelClass}>{t('investments.edit.accountKindLabel')}</label>
            <AppSelect
              id={`${fieldId}-kind`}
              value={kind}
              onChange={(value) => setKind(Number(value) as InvestmentAccountKind)}
              options={ACCOUNT_KINDS.map((value) => ({ value, label: t(KIND_LABEL_KEYS[value]) }))}
              disabled={saving}
            />
          </div>

          <div>
            <label htmlFor={`${fieldId}-liquidity`} className={compactLabelClass}>{t('investments.edit.accountLiquidityLabel')}</label>
            <AppSelect
              id={`${fieldId}-liquidity`}
              value={liquidity}
              onChange={(value) => setLiquidity(Number(value) as InvestmentAccountLiquidity)}
              options={LIQUIDITIES.map((value) => ({ value, label: t(LIQUIDITY_LABEL_KEYS[value]) }))}
              disabled={saving}
            />
          </div>
        </div>

        <ErrorBanner message={error} />

        <div className="flex justify-end gap-2">
          <AppButton variant="secondary" type="button" onClick={close} disabled={saving}>
            {t('common.cancel')}
          </AppButton>
          <AppButton variant="primary" type="submit" isLoading={saving} disabled={saving}>
            {isEditing ? t('common.save') : t('common.add')}
          </AppButton>
        </div>
      </form>
    </Modal>
  );
}
