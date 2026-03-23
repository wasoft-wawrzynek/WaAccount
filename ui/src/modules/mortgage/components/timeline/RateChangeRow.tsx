import { useTranslation } from 'react-i18next';
import type { RateChangeTimelineEvent } from '../../../../api/mortgage/models';
import { formatDate, formatPercent } from '../../helpers/editorFormatters';

interface Props {
  event: RateChangeTimelineEvent;
}

export function RateChangeRow({ event }: Props) {
  const { t } = useTranslation();
  const isKnown = event.newWiborRate !== null;

  return (
    <div className="relative py-2">
      <div className="flex items-center gap-3 px-2 min-h-8">
        <div className="w-24 text-[11px] font-semibold uppercase tracking-[0.18em] text-slate-400 dark:text-slate-500">
          {formatDate(event.date)}
        </div>
        <div className="relative flex-1">
          <div className={isKnown ? 'h-px bg-slate-300/80 dark:bg-slate-700/80' : 'h-0 border-t-2 border-dashed border-slate-400/90 dark:border-slate-500/90'} />
          <div className="absolute -top-2 left-0 h-4 w-0.5 bg-slate-400/70 dark:bg-slate-500/70" />
        </div>
        <div className="min-w-0 text-right flex items-center justify-end">
          <div className="text-[11px] font-semibold uppercase tracking-[0.18em] text-slate-500 dark:text-slate-400 whitespace-nowrap">
            {isKnown
              ? `${t('mortgage.timeline.rateChangeTo')} - ${formatPercent(event.newTotalRate ?? 0)}`
              : t('mortgage.timeline.rateChangePlanned')}
          </div>
        </div>
      </div>
    </div>
  );
}
