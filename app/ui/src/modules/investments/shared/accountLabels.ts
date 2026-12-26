import type { TFunction } from 'i18next';
import { InvestmentAccountKind, InvestmentAccountLiquidity } from '../../../api/investments/models';

/** Maps each value of an API enum object to its name, e.g. `{ 0: 'Instant', 1: 'Delayed' }`. */
function namesByValue(values: Record<string, number>): Record<number, string> {
  return Object.fromEntries(Object.entries(values).map(([name, value]) => [value, name]));
}

const KIND_NAMES = namesByValue(InvestmentAccountKind);
const LIQUIDITY_NAMES = namesByValue(InvestmentAccountLiquidity);

/** Translation key of an account kind, e.g. `investments.accountKind.MarketValued`. */
export function getAccountKindLabelKey(kind: InvestmentAccountKind): string {
  return `investments.accountKind.${KIND_NAMES[kind]}`;
}

/** Translation key of an account liquidity, e.g. `investments.accountLiquidity.Instant`. */
export function getAccountLiquidityLabelKey(liquidity: InvestmentAccountLiquidity): string {
  return `investments.accountLiquidity.${LIQUIDITY_NAMES[liquidity]}`;
}

interface DescribedAccount {
  currencyCode: string;
  kind: InvestmentAccountKind;
  liquidity: InvestmentAccountLiquidity;
}

/** One-line account description, e.g. "EUR · Market valued · Instant". */
export function describeAccount(account: DescribedAccount, t: TFunction): string {
  return [account.currencyCode, t(getAccountKindLabelKey(account.kind)), t(getAccountLiquidityLabelKey(account.liquidity))].join(' · ');
}
