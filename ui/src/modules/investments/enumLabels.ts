import {
  InvestmentAccountKind,
  InvestmentAccountLiquidity,
  InvestmentOperationType,
} from '../../api/investments/models';

export type InvestmentOperationTypeName =
  | 'Deposit'
  | 'Withdrawal'
  | 'LoanDisbursement'
  | 'LoanRepayment'
  | 'LoanInterestAccrual'
  | 'IncomeCredit'
  | 'MarketValuationAdjustment'
  | 'Transfer';

export type InvestmentAccountKindName = 'CapitalProtected' | 'MarketValued' | 'Loan';

export type InvestmentAccountLiquidityName = 'Instant' | 'Delayed' | 'LockedUntilRetirement';

export function getOperationTypeName(value: InvestmentOperationType): InvestmentOperationTypeName {
  switch (value) {
    case InvestmentOperationType.Deposit:
      return 'Deposit';
    case InvestmentOperationType.Withdrawal:
      return 'Withdrawal';
    case InvestmentOperationType.LoanDisbursement:
      return 'LoanDisbursement';
    case InvestmentOperationType.LoanRepayment:
      return 'LoanRepayment';
    case InvestmentOperationType.LoanInterestAccrual:
      return 'LoanInterestAccrual';
    case InvestmentOperationType.IncomeCredit:
      return 'IncomeCredit';
    case InvestmentOperationType.MarketValuationAdjustment:
      return 'MarketValuationAdjustment';
    case InvestmentOperationType.Transfer:
      return 'Transfer';
    default:
      return 'Deposit';
  }
}

export function getAccountKindName(value: InvestmentAccountKind): InvestmentAccountKindName {
  switch (value) {
    case InvestmentAccountKind.CapitalProtected:
      return 'CapitalProtected';
    case InvestmentAccountKind.MarketValued:
      return 'MarketValued';
    case InvestmentAccountKind.Loan:
      return 'Loan';
    default:
      return 'CapitalProtected';
  }
}

export function getAccountLiquidityName(value: InvestmentAccountLiquidity): InvestmentAccountLiquidityName {
  switch (value) {
    case InvestmentAccountLiquidity.Instant:
      return 'Instant';
    case InvestmentAccountLiquidity.Delayed:
      return 'Delayed';
    case InvestmentAccountLiquidity.LockedUntilRetirement:
      return 'LockedUntilRetirement';
    default:
      return 'Instant';
  }
}
