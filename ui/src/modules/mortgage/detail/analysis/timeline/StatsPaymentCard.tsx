import { useTranslation } from 'react-i18next';
import type { PaymentStats } from '../../../../../api/mortgage/models';
import { formatCurrency } from '../../../shared/helpers';

interface Props {
  title: string;
  stats: PaymentStats;
  accentClass: string;
}

export function StatsPaymentCard({ title, stats, accentClass }: Props) {
  const { t } = useTranslation();

  return (
    <article className="rounded-xl border border-dark-200/70 dark:border-slate-700/80 bg-white/45 dark:bg-slate-900/35 p-3 md:p-4">
      <h4 className={`text-xs font-black uppercase tracking-[0.16em] ${accentClass}`}>{title}</h4>
      <dl className="mt-3 grid grid-cols-1 sm:grid-cols-3 gap-2 sm:gap-3">
        <div>
          <dt className="text-[11px] uppercase tracking-[0.12em] text-dark-400 dark:text-slate-500">
            {t('mortgage.timeline.stats.principal')}
          </dt>
          <dd className="text-sm font-semibold text-dark-900 dark:text-slate-100">{formatCurrency(stats.principal)}</dd>
        </div>
        <div>
          <dt className="text-[11px] uppercase tracking-[0.12em] text-dark-400 dark:text-slate-500">
            {t('mortgage.timeline.stats.interest')}
          </dt>
          <dd className="text-sm font-semibold text-dark-900 dark:text-slate-100">{formatCurrency(stats.interest)}</dd>
        </div>
        <div>
          <dt className="text-[11px] uppercase tracking-[0.12em] text-dark-400 dark:text-slate-500">
            {t('mortgage.timeline.stats.total')}
          </dt>
          <dd className="text-sm font-semibold text-dark-900 dark:text-slate-100">{formatCurrency(stats.total)}</dd>
        </div>
      </dl>
    </article>
  );
}
