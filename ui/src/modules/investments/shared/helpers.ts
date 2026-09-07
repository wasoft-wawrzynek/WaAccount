export { inputClass, labelClass, compactInputClass, tableCellClass, tableHeaderClass } from '../../../components/ui/formStyles';

export const formatPln = (value: number): string =>
  new Intl.NumberFormat('pl-PL', { style: 'currency', currency: 'PLN', maximumFractionDigits: 2 }).format(value);

export const formatForeign = (value: number, currency: string): string =>
  new Intl.NumberFormat('pl-PL', { style: 'currency', currency, maximumFractionDigits: 4 }).format(value);

export const formatPercent = (value: number | null): string => {
  if (value === null || value === undefined) return '—';
  const sign = value > 0 ? '+' : '';
  return `${sign}${value.toFixed(2)}%`;
};

export const formatDate = (value: string): string => {
  const match = value.match(/^(\d{4})-(\d{2})-(\d{2})/);
  if (match) {
    const [, year, month, day] = match;
    return `${day}.${month}.${year}`;
  }
  return value;
};

export const today = (): string => new Date().toISOString().slice(0, 10);

export const ACCOUNT_TYPE_LABELS: Record<string, string> = {
  InterestBearing: 'Oprocentowane (odsetki)',
  MarketValue: 'Zmienne wyceny (rynek)',
};

/** Returns true for accounts that gain value through interest/fixed income (never lose nominal value). */
export const isInterestBearing = (accountType: string): boolean => accountType === 'InterestBearing';

export const LIQUIDITY_TYPE_LABELS: Record<string, string> = {
  Immediate: 'Natychmiastowa',
  Short: 'Krótki termin',
  Locked: 'Zablokowana',
};

export const TRANSACTION_TYPE_LABELS: Record<string, string> = {
  ExternalDeposit: 'Wpłata zewnętrzna',
  ExternalWithdrawal: 'Wypłata zewnętrzna',
  InternalTransfer: 'Transfer wewnętrzny',
  InterestCredit: 'Odsetki / dywidenda',
  PortfolioValuationSnapshot: 'Wycena portfela',
};
