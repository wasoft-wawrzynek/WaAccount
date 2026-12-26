export interface ChartTooltipRow {
  key: string;
  label: string;
  value: string;
  color: string;
}

interface Props {
  title?: string;
  rows: ChartTooltipRow[];
}

/** Tooltip body: the value leads, the series name follows, keyed by a short line in the series color. */
export function ChartTooltipCard({ title, rows }: Props) {
  return (
    <div className="rounded-lg border border-light-300 dark:border-dark-700 bg-white dark:bg-dark-900 px-3 py-2 shadow-lg text-xs space-y-1">
      {title ? <p className="font-semibold text-light-600 dark:text-gray-400">{title}</p> : null}
      {rows.map((row) => (
        <div key={row.key} className="flex items-center gap-2">
          <span className="w-3 h-0.5 rounded-full shrink-0" style={{ backgroundColor: row.color }} aria-hidden="true" />
          <span className="font-bold text-dark-900 dark:text-white">{row.value}</span>
          <span className="text-light-600 dark:text-gray-400">{row.label}</span>
        </div>
      ))}
    </div>
  );
}
