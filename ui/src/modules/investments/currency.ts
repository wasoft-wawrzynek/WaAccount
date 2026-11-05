export const MAIN_CURRENCY_CODE = 'PLN';

export const normalizeCurrencyCode = (currencyCode?: string | null): string => {
  const normalized = currencyCode?.trim().toUpperCase();
  return normalized || MAIN_CURRENCY_CODE;
};

export const isMainCurrencyCode = (currencyCode?: string | null): boolean => {
  return normalizeCurrencyCode(currencyCode) === MAIN_CURRENCY_CODE;
};

export const haveSameCurrencyCodes = (leftCurrencyCode?: string | null, rightCurrencyCode?: string | null): boolean => {
  return normalizeCurrencyCode(leftCurrencyCode) === normalizeCurrencyCode(rightCurrencyCode);
};
