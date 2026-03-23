export const formatCurrency = (value: number): string =>
  new Intl.NumberFormat('pl-PL', { style: 'currency', currency: 'PLN' }).format(value);

export const formatPercent = (value: number): string =>
  `${(value * 100).toFixed(2)}%`;

export const toInputDate = (value: string | null | undefined): string => {
  if (!value) {
    return '';
  }

  const isoDatePrefixMatch = value.match(/^(\d{4}-\d{2}-\d{2})/);
  if (isoDatePrefixMatch) {
    return isoDatePrefixMatch[1];
  }

  const date = new Date(value);
  if (Number.isNaN(date.getTime())) {
    return '';
  }

  const year = date.getUTCFullYear();
  const month = String(date.getUTCMonth() + 1).padStart(2, '0');
  const day = String(date.getUTCDate()).padStart(2, '0');
  return `${year}-${month}-${day}`;
};

export const fromInputDateToIso = (value: string): string => `${value}T00:00:00.000Z`;

export const formatDate = (value: string | null | undefined): string => {
  if (!value) {
    return '--';
  }

  const match = value.match(/^(\d{4})-(\d{2})-(\d{2})/);
  if (match) {
    const [, year, month, day] = match;
    return `${day}.${month}.${year}`;
  }

  const date = new Date(value);
  if (Number.isNaN(date.getTime())) {
    return value;
  }

  const year = date.getUTCFullYear();
  const month = String(date.getUTCMonth() + 1).padStart(2, '0');
  const day = String(date.getUTCDate()).padStart(2, '0');
  return `${day}.${month}.${year}`;
};