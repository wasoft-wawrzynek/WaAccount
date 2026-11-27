import { useTranslation } from 'react-i18next';
import { getInvestmentsAccountDetails } from '../../../api/investments/endpoints';
import { InvestmentAccountKind, type AccountDetails } from '../../../api/investments/models';
import { LoadingCard } from '../../../components/LoadingCard';
import { useAsyncData } from '../../../hooks/useAsyncData';
import { OperationKind } from '../operations/operationKinds';
import { OperationsSection, type OperationAction } from '../operations/OperationsSection';
import { getAccountKindName, getAccountLiquidityName } from '../shared/enumLabels';
import { formatApproximatePln, formatCurrency } from '../shared/helpers';
import { DetailsHeader } from './DetailsHeader';
import { DetailsLoadError } from './DetailsLoadError';

interface Props {
  canManage: boolean;
  accountId: number;
  onBack: () => void;
}

export function AccountDetailsView({ canManage, accountId, onBack }: Props) {
  const { t } = useTranslation();
  const { data: details, error, reload } = useAsyncData(() => getInvestmentsAccountDetails(accountId), [accountId]);

  if (error) {
    return <DetailsLoadError error={error} onBack={onBack} onRetry={reload} />;
  }

  // Reloads after a save keep the previous data, so only the first load shows this.
  if (!details) {
    return <LoadingCard />;
  }

  return (
    <section className="space-y-4">
      <DetailsHeader
        title={details.name}
        subtitle={[
          details.currencyCode,
          t(`investments.accountKind.${getAccountKindName(details.kind)}`),
          t(`investments.accountLiquidity.${getAccountLiquidityName(details.liquidity)}`),
        ].join(' · ')}
        balance={formatCurrency(details.balance, details.currencyCode)}
        balanceHint={formatApproximatePln(details.approximateBalancePln)}
        onBack={onBack}
      />

      <OperationsSection
        operations={details.operations}
        contextAccount={details}
        actions={canManage ? getAccountActions(details, t('investments.edit.insufficientBalance')) : undefined}
        onChanged={reload}
      />
    </section>
  );
}

function getAccountActions(account: AccountDetails, insufficientBalanceReason: string): OperationAction[] {
  const emptyBalanceReason = account.balance <= 0 ? insufficientBalanceReason : undefined;

  return [
    { kind: OperationKind.Deposit, primary: true },
    { kind: OperationKind.Withdrawal, disabledReason: emptyBalanceReason },
    { kind: OperationKind.Transfer, disabledReason: emptyBalanceReason },
    ...(account.kind === InvestmentAccountKind.CapitalProtected ? [{ kind: OperationKind.IncomeCredit }] : []),
    ...(account.kind === InvestmentAccountKind.MarketValued ? [{ kind: OperationKind.MarketValuationAdjustment }] : []),
  ];
}
