import {
  InvestmentAccountKind,
  InvestmentAccountLiquidity,
  InvestmentOperationType,
} from '../../api/investments/models';

export type InvestmentOperationTypeName =
  | 'ExternalFlow'
  | 'Transfer'
  | 'IncomeCredit'
  | 'MarketValuationAdjustment'
  | 'LoanInterestAccrual';

export type InvestmentAccountKindName = 'CapitalProtected' | 'MarketValued' | 'Loan';

export type InvestmentAccountLiquidityName = 'Instant' | 'Delayed' | 'LockedUntilRetirement';

export function getOperationTypeName(value: InvestmentOperationType): InvestmentOperationTypeName {
  switch (value) {
    case InvestmentOperationType.ExternalFlow:
      return 'ExternalFlow';
    case InvestmentOperationType.Transfer:
      return 'Transfer';
    case InvestmentOperationType.IncomeCredit:
      return 'IncomeCredit';
    case InvestmentOperationType.MarketValuationAdjustment:
      return 'MarketValuationAdjustment';
    case InvestmentOperationType.LoanInterestAccrual:
      return 'LoanInterestAccrual';
    default:
      return 'ExternalFlow';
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
