import { useEffect, useState, type FormEvent } from 'react';
import { useTranslation } from 'react-i18next';
import { getInvestmentsCurrencies } from '../../../api/investments/endpoints';
import type { CurrencyItem, InvestmentAccountKind, InvestmentAccountLiquidity } from '../../../api/investments/models';
import { AppButton } from '../../../components/ui/AppButton';
import { AppSelect, type SelectOption } from '../../../components/ui/AppSelect';
import { MAIN_CURRENCY_CODE } from '../shared/currency';
import { inputClass, compactLabelClass } from '../../../components/ui/formStyles';
import { Modal } from '../../../components/ui/Modal';

interface Props {
  open: boolean;
  isEditing: boolean;
  saving: boolean;
  error: string;
  name: string;
  currencyCode: string;
  kind: InvestmentAccountKind;
  liquidity: InvestmentAccountLiquidity;
  kindOptions: SelectOption[];
  liquidityOptions: SelectOption[];
  onClose: () => void;
  onSubmit: (event: FormEvent<HTMLFormElement>) => void;
  setName: (value: string) => void;
  setCurrencyCode: (value: string) => void;
  setKind: (value: InvestmentAccountKind) => void;
  setLiquidity: (value: InvestmentAccountLiquidity) => void;
}

export function AccountModal({
  open,
  isEditing,
  saving,
  error,
  name,
  currencyCode,
  kind,
  liquidity,
  kindOptions,
  liquidityOptions,
  onClose,
  onSubmit,
  setName,
  setCurrencyCode,
  setKind,
  setLiquidity,
}: Props) {
  const { t } = useTranslation();
  const [currencies, setCurrencies] = useState<CurrencyItem[]>([]);

  useEffect(() => {
    if (!open) {
      return;
    }

    let cancelled = false;
    getInvestmentsCurrencies()
      .then((items) => {
        if (!cancelled) setCurrencies(items);
      })
      .catch(() => {
        // Keep the fallback option below; creating the account still validates the currency server-side.
      });

    return () => {
      cancelled = true;
    };
  }, [open]);

  // Until the list loads (or if it fails), still show the current code.
  const selectedCode = currencyCode || MAIN_CURRENCY_CODE;
  const loadedOptions: SelectOption[] = currencies.map((item) => ({ value: item.code, label: `${item.code} · ${item.name}` }));
  const currencyOptions = currencies.some((item) => item.code === selectedCode)
    ? loadedOptions
    : [{ value: selectedCode, label: selectedCode }, ...loadedOptions];

  return (
    <Modal
      open={open}
      title={isEditing ? t('investments.edit.accountEditTitle') : t('investments.edit.accountAddTitle')}
      onClose={onClose}
    >
      <form className="space-y-4" onSubmit={onSubmit}>
        <div>
          <label className={compactLabelClass}>{t('investments.edit.accountNameLabel')}</label>
          <input
            id="account-name"
            type="text"
            value={name}
            onChange={(event) => setName(event.target.value)}
            className={inputClass}
            placeholder={t('investments.edit.accountNamePlaceholder')}
            disabled={saving}
          />
        </div>

        <div>
          <label className={compactLabelClass}>{t('investments.edit.accountCurrencyLabel')}</label>
          <AppSelect
            id="account-currency"
            value={currencyCode || MAIN_CURRENCY_CODE}
            onChange={setCurrencyCode}
            options={currencyOptions}
            required
            // The backend rejects currency changes after creation.
            disabled={saving || isEditing}
          />
        </div>

        <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
          <div>
            <label className={compactLabelClass}>{t('investments.edit.accountKindLabel')}</label>
            <AppSelect
              value={kind}
              onChange={(value) => setKind(Number.parseInt(value, 10) as InvestmentAccountKind)}
              options={kindOptions}
              disabled={saving}
            />
          </div>

          <div>
            <label className={compactLabelClass}>{t('investments.edit.accountLiquidityLabel')}</label>
            <AppSelect
              value={liquidity}
              onChange={(value) => setLiquidity(Number.parseInt(value, 10) as InvestmentAccountLiquidity)}
              options={liquidityOptions}
              disabled={saving}
            />
          </div>
        </div>

        {error ? (
          <div className="rounded-xl border border-red-400/40 bg-red-500/10 px-4 py-3 text-sm text-red-700 dark:text-red-300">
            {error}
          </div>
        ) : null}

        <div className="flex justify-end gap-2">
          <AppButton variant="secondary" type="button" onClick={onClose} disabled={saving}>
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
