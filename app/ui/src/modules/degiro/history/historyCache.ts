import type { Dividend, Fee, SaleDetails } from '../../../api';

export const historyCache: {
  sales: SaleDetails[] | null;
  dividends: Dividend[] | null;
  fees: Fee[] | null;
} = {
  sales: null,
  dividends: null,
  fees: null,
};

export function clearHistoryCache() {
  historyCache.sales = null;
  historyCache.dividends = null;
  historyCache.fees = null;
}
