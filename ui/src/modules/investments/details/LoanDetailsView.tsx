import { getInvestmentsLoanDetails } from '../../../api/investments/endpoints';
import { InvestmentAccountKind } from '../../../api/investments/models';
import { LoadingCard } from '../../../components/LoadingCard';
import { useAsyncData } from '../../../hooks/useAsyncData';
import { OperationKind } from '../operations/operationKinds';
import { OperationsSection, type OperationAction } from '../operations/OperationsSection';
import { formatCurrency } from '../shared/helpers';
import { DetailsHeader } from './DetailsHeader';
import { DetailsLoadError } from './DetailsLoadError';

const LOAN_ACTIONS: OperationAction[] = [
  { kind: OperationKind.LoanDisbursement, primary: true },
  { kind: OperationKind.LoanRepayment },
  { kind: OperationKind.LoanInterestAccrual },
];

interface Props {
  canManage: boolean;
  loanId: number;
  onBack: () => void;
}

export function LoanDetailsView({ canManage, loanId, onBack }: Props) {
  const { data: details, error, reload } = useAsyncData(() => getInvestmentsLoanDetails(loanId), [loanId]);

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
        subtitle={details.purpose || '—'}
        balance={formatCurrency(-Math.abs(details.balance))}
        onBack={onBack}
      />

      <OperationsSection
        operations={details.operations}
        // Loan operations are booked on the loan's own account.
        contextAccount={{ id: details.accountId, kind: InvestmentAccountKind.Loan }}
        actions={canManage ? LOAN_ACTIONS : undefined}
        onChanged={reload}
      />
    </section>
  );
}
