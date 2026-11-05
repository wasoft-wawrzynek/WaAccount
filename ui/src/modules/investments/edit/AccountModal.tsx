import type { FormEvent } from 'react';
import { useTranslation } from 'react-i18next';
import type { InvestmentAccountKind, InvestmentAccountLiquidity } from '../../../api/investments/models';
import { AppButton } from '../../../components/ui/AppButton';
import { AppSelect, type SelectOption } from '../../../components/ui/AppSelect';
import { MAIN_CURRENCY_CODE } from '../currency';
import { inputClass, labelClass } from './formStyles';
import { ModalShell } from './ModalShell';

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

  return (
    <ModalShell
      open={open}
      title={isEditing ? t('investments.edit.accountEditTitle') : t('investments.edit.accountAddTitle')}
      onClose={onClose}
    >
      <form className="space-y-4" onSubmit={onSubmit}>
        <div>
          <label className={labelClass}>{t('investments.edit.accountNameLabel')}</label>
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
          <label className={labelClass}>{t('investments.edit.accountCurrencyLabel')}</label>
          <input
            id="account-currency"
            type="text"
            value={currencyCode}
            onChange={(event) => setCurrencyCode(event.target.value)}
            className={`${inputClass} uppercase`}
            placeholder={MAIN_CURRENCY_CODE}
            maxLength={3}
            disabled={saving}
          />
        </div>

        <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
          <div>
            <label className={labelClass}>{t('investments.edit.accountKindLabel')}</label>
            <AppSelect
              value={kind}
              onChange={(value) => setKind(Number.parseInt(value, 10) as InvestmentAccountKind)}
              options={kindOptions}
              disabled={saving}
            />
          </div>

          <div>
            <label className={labelClass}>{t('investments.edit.accountLiquidityLabel')}</label>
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
    </ModalShell>
  );
}
