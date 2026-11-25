type CacheEntry<T> = { data: T };

const store = new Map<string, CacheEntry<unknown>>();

export const investmentsCache = {
  get<T>(key: string): T | undefined {
    return (store.get(key) as CacheEntry<T> | undefined)?.data;
  },

  set<T>(key: string, data: T): void {
    store.set(key, { data });
  },

  invalidate(key: string): void {
    store.delete(key);
  },

  invalidateAll(): void {
    store.clear();
  },
};

export const CACHE_KEYS = {
  summary: 'investments:summary',
  externalFlowSummary: 'investments:external-flow:summary',
  diversification: 'investments:diversification',
  accounts: 'investments:accounts',
  accountDetails: (accountId: number) => `investments:account:${accountId}`,
  loans: 'investments:loans',
  loanDetails: (loanId: number) => `investments:loan:${loanId}`,
  currencies: 'investments:currencies',
};
