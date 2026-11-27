import {
  InvestmentAccountKind,
  InvestmentAccountLiquidity,
} from '../../../api/investments/models';

export type InvestmentAccountKindName = 'CapitalProtected' | 'MarketValued' | 'Loan';

export type InvestmentAccountLiquidityName = 'Instant' | 'Delayed' | 'LockedUntilRetirement';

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
