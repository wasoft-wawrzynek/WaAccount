import { formatCurrency } from '../../../shared/helpers';

interface Props {
  value: number;
  label: string;
}

export function DiffBadge({ value, label }: Props) {
  const cls =
    value < 0
      ? 'text-green-600 dark:text-green-400'
      : value > 0
        ? 'text-red-500 dark:text-red-400'
        : 'text-dark-500 dark:text-gray-500';
  return (
    <div className="flex flex-col items-center gap-0.5">
      <span className="text-[10px] font-bold uppercase tracking-wider text-dark-400 dark:text-gray-500">{label}</span>
      <span className={`text-sm font-bold tabular-nums ${cls}`}>
        {value > 0 ? '+' : ''}{formatCurrency(value)}
      </span>
    </div>
  );
}
