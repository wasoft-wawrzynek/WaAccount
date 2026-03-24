/**
 * Simple in-memory cache for mortgage API responses.
 * Entries are kept until explicitly invalidated (e.g. after a mutation).
 */

type CacheEntry<T> = { data: T };

const store = new Map<string, CacheEntry<unknown>>();

export const mortgageCache = {
  get<T>(key: string): T | undefined {
    return (store.get(key) as CacheEntry<T> | undefined)?.data;
  },

  set<T>(key: string, data: T): void {
    store.set(key, { data });
  },

  invalidate(key: string): void {
    store.delete(key);
  },

  invalidatePrefix(prefix: string): void {
    for (const key of store.keys()) {
      if (key.startsWith(prefix)) {
        store.delete(key);
      }
    }
  },

  invalidateAll(): void {
    store.clear();
  },
};

export const CACHE_KEYS = {
  mortgageList: 'mortgage:list',
  disbursements: (id: number) => `mortgage:disbursements:${id}`,
  overpayments: (id: number) => `mortgage:overpayments:${id}`,
  rateChanges: (id: number) => `mortgage:rate-changes:${id}`,
  mortgageTimeline: (id: number) => `mortgage:timeline:${id}`,
  mortgageStats: (id: number) => `mortgage:stats:${id}`,
  scenarios: (id: number) => `mortgage:scenarios:${id}`,
  comparison: (mortgageId: number, scenarioId: number) => `mortgage:comparison:${mortgageId}:${scenarioId}`,
};
