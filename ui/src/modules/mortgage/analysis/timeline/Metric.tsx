interface MetricProps {
  label: string;
  value: string;
  valueClass: string;
}

export function Metric({ label, value, valueClass }: MetricProps) {
  return (
    <div className="min-w-0">
      <div className="text-[11px] font-semibold uppercase tracking-[0.16em] text-dark-300 dark:text-gray-600">
        {label}
      </div>
      <div className={`truncate ${valueClass}`}>
        {value}
      </div>
    </div>
  );
}
