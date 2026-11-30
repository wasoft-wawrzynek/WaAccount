import {
  IconCashBanknoteMinus,
  IconCashBanknotePlus,
  IconCirclePercentage,
  IconCreditCardPay,
  IconCreditCardRefund,
  IconMoneybagEdit,
  IconSwitchHorizontal,
  IconTrendingUp,
  type Icon,
} from '@tabler/icons-react';
import {
  ExternalOperationType,
  InvestmentAccountKind,
  InvestmentOperationType,
  type OperationAccount,
} from '../../../api/investments/models';

/**
 * What an operation means to the user. The API stores fewer types (e.g. a loan disbursement is a
 * transfer into a loan account), so the kind is derived from the type and the involved accounts.
 * Values double as the `investments.types.*` / `investments.typesShort.*` translation keys.
 */
export const OperationKind = {
  Deposit: 'Deposit',
  Withdrawal: 'Withdrawal',
  Transfer: 'Transfer',
  LoanDisbursement: 'LoanDisbursement',
  LoanRepayment: 'LoanRepayment',
  LoanInterestAccrual: 'LoanInterestAccrual',
  IncomeCredit: 'IncomeCredit',
  MarketValuationAdjustment: 'MarketValuationAdjustment',
} as const;

export type OperationKind = (typeof OperationKind)[keyof typeof OperationKind];

/** Fields shared by account/loan operations and external flow operations. */
export interface OperationLike {
  amount: number;
  destinationAmount: number | null;
  sourceAccount: OperationAccount | null;
  destinationAccount: OperationAccount | null;
}

/** Accounts holding the user's own money (everything except loans). */
const OWN_FUNDS_ACCOUNT_KINDS: InvestmentAccountKind[] = [InvestmentAccountKind.CapitalProtected, InvestmentAccountKind.MarketValued];

interface OperationKindConfig {
  icon: Icon;
  /** `investments.edit.actions.*` key of the button that creates this kind. */
  actionLabelKey: string;
  /** Account kinds allowed as the source / destination; a missing side is not part of the operation. */
  sourceAccountKinds?: InvestmentAccountKind[];
  destinationAccountKinds?: InvestmentAccountKind[];
  /** New operations of this kind default to the first day of the current month (monthly statements). */
  datedToMonthStart?: boolean;
  /** Money entering or leaving the user's own funds; the amount is stored in the main currency. */
  isExternalFlow: boolean;
  /**
   * How the amount is presented: `in`/`out` force a +/- sign, `stored` shows the stored sign,
   * `unsigned` shows no sign.
   */
  amountSign: 'in' | 'out' | 'stored' | 'unsigned';
}

export const OPERATION_KINDS: Record<OperationKind, OperationKindConfig> = {
  Deposit: {
    icon: IconCashBanknotePlus,
    actionLabelKey: 'deposit',
    destinationAccountKinds: OWN_FUNDS_ACCOUNT_KINDS,
    isExternalFlow: true,
    amountSign: 'in',
  },
  Withdrawal: {
    icon: IconCashBanknoteMinus,
    actionLabelKey: 'withdrawal',
    sourceAccountKinds: OWN_FUNDS_ACCOUNT_KINDS,
    isExternalFlow: true,
    amountSign: 'out',
  },
  Transfer: {
    icon: IconSwitchHorizontal,
    actionLabelKey: 'transfer',
    sourceAccountKinds: OWN_FUNDS_ACCOUNT_KINDS,
    destinationAccountKinds: OWN_FUNDS_ACCOUNT_KINDS,
    isExternalFlow: false,
    amountSign: 'unsigned',
  },
  LoanDisbursement: {
    icon: IconCreditCardPay,
    actionLabelKey: 'loanDisbursement',
    sourceAccountKinds: OWN_FUNDS_ACCOUNT_KINDS,
    destinationAccountKinds: [InvestmentAccountKind.Loan],
    isExternalFlow: false,
    amountSign: 'out',
  },
  LoanRepayment: {
    icon: IconCreditCardRefund,
    actionLabelKey: 'loanRepayment',
    sourceAccountKinds: [InvestmentAccountKind.Loan],
    destinationAccountKinds: OWN_FUNDS_ACCOUNT_KINDS,
    isExternalFlow: false,
    amountSign: 'in',
  },
  LoanInterestAccrual: {
    icon: IconMoneybagEdit,
    actionLabelKey: 'loanInterestAccrual',
    destinationAccountKinds: [InvestmentAccountKind.Loan],
    isExternalFlow: false,
    amountSign: 'unsigned',
  },
  IncomeCredit: {
    icon: IconCirclePercentage,
    actionLabelKey: 'incomeCredit',
    destinationAccountKinds: [InvestmentAccountKind.CapitalProtected],
    datedToMonthStart: true,
    isExternalFlow: false,
    amountSign: 'unsigned',
  },
  MarketValuationAdjustment: {
    icon: IconTrendingUp,
    actionLabelKey: 'marketValuation',
    destinationAccountKinds: [InvestmentAccountKind.MarketValued],
    datedToMonthStart: true,
    isExternalFlow: false,
    amountSign: 'stored',
  },
};

/** Kind of an account or loan operation. Uses the kinds sent with the operation, so archived accounts resolve too. */
export function getOperationKind(operation: OperationLike & { type: InvestmentOperationType }): OperationKind {
  switch (operation.type) {
    case InvestmentOperationType.ExternalFlow:
      return operation.sourceAccount ? OperationKind.Withdrawal : OperationKind.Deposit;
    case InvestmentOperationType.Transfer: {
      const sourceIsLoan = operation.sourceAccount?.kind === InvestmentAccountKind.Loan;
      const destinationIsLoan = operation.destinationAccount?.kind === InvestmentAccountKind.Loan;

      if (destinationIsLoan && !sourceIsLoan) {
        return OperationKind.LoanDisbursement;
      }

      if (sourceIsLoan && !destinationIsLoan) {
        return OperationKind.LoanRepayment;
      }

      return OperationKind.Transfer;
    }
    case InvestmentOperationType.IncomeCredit:
      return OperationKind.IncomeCredit;
    case InvestmentOperationType.MarketValuationAdjustment:
      return OperationKind.MarketValuationAdjustment;
    case InvestmentOperationType.LoanInterestAccrual:
      return OperationKind.LoanInterestAccrual;
  }
}

export const EXTERNAL_OPERATION_KINDS: Record<ExternalOperationType, OperationKind> = {
  [ExternalOperationType.Deposit]: OperationKind.Deposit,
  [ExternalOperationType.Withdrawal]: OperationKind.Withdrawal,
  [ExternalOperationType.LoanDisbursement]: OperationKind.LoanDisbursement,
  [ExternalOperationType.LoanRepayment]: OperationKind.LoanRepayment,
};

/** Amount with the sign it has from the user's perspective (drives the green/red styling). */
export function getSignedAmount(kind: OperationKind, amount: number): number {
  switch (OPERATION_KINDS[kind].amountSign) {
    case 'in':
      return Math.abs(amount);
    case 'out':
      return -Math.abs(amount);
    default:
      return amount;
  }
}

export type AccountSides = 'source' | 'destination' | 'both';

/** Which accounts take part in operations of this kind. */
export function getAccountSides(kind: OperationKind): AccountSides {
  const { sourceAccountKinds, destinationAccountKinds } = OPERATION_KINDS[kind];
  if (sourceAccountKinds && destinationAccountKinds) {
    return 'both';
  }

  return sourceAccountKinds ? 'source' : 'destination';
}
