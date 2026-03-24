interface Props {
  label: string;
  value: string;
  detail?: string;
  progress?: number;
}

const clampProgress = (value: number): number => Math.min(100, Math.max(0, value));

export function MortgageStatsHeadlineMetric({ label, value, detail, progress }: Props) {
  const normalizedProgress = progress === undefined ? undefined : clampProgress(progress);

  return (
    <article className="min-w-0 py-1">
      <p className="text-[11px] uppercase tracking-[0.14em] text-dark-400 dark:text-slate-500">{label}</p>
      <p className="mt-2 text-xl md:text-2xl font-black text-dark-900 dark:text-slate-100">{value}</p>
      {normalizedProgress !== undefined && (
        <div className="mt-3 h-2 overflow-hidden rounded-full bg-slate-200/80 dark:bg-slate-800/90">
          <div
            className="h-full rounded-full bg-[linear-gradient(90deg,#0f766e_0%,#3b82f6_52%,#7c3aed_100%)] transition-[width] duration-500"
            style={{ width: `${normalizedProgress}%` }}
          />
        </div>
      )}
      {detail && <p className="mt-2 text-xs text-dark-500 dark:text-slate-400">{detail}</p>}
    </article>
  );
}
