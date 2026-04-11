export function buildPeriodOptions(locale: string): { value: string; label: string }[] {
  const now = new Date();
  const currentYear = now.getFullYear();
  const currentMonth = now.getMonth() + 1;
  const options: { value: string; label: string }[] = [];

  for (let year = 2025; year <= currentYear; year++) {
    const lastMonth = year === currentYear ? currentMonth : 12;
    for (let month = 1; month <= lastMonth; month++) {
      const date = new Date(year, month - 1, 1);
      const label = date.toLocaleString(locale, { month: 'long', year: 'numeric' });
      options.push({ value: `${year}-${month}`, label: label.charAt(0).toUpperCase() + label.slice(1) });
    }
  }

  return options.reverse();
}

export function formatPln(value: number): string {
  return value.toLocaleString('pl-PL', { style: 'currency', currency: 'PLN', minimumFractionDigits: 2 });
}

export function formatDate(isoDate: string, locale: string): string {
  return new Date(isoDate).toLocaleDateString(locale, { year: 'numeric', month: '2-digit', day: '2-digit' });
}

export function parsePeriod(period: string): { year: number; month: number } {
  const [yearStr, monthStr] = period.split('-');
  return { year: parseInt(yearStr, 10), month: parseInt(monthStr, 10) };
}
