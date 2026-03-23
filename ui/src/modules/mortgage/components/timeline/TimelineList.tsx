import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import type {
  MortgageTimelineEvent,
  InstallmentTimelineEvent,
  OverpaymentTimelineEvent,
  DisbursementTimelineEvent,
  RateChangeTimelineEvent,
} from '../../../../api/mortgage/models';
import { InstallmentRow } from './InstallmentRow';
import { RateChangeRow } from './RateChangeRow';
import { OverpaymentRow } from './OverpaymentRow';
import { DisbursementRow } from './DisbursementRow';

const VISIBLE_PAST_COUNT = 4;
const VISIBLE_FUTURE_COUNT = 6;
const REVEAL_STEP = 10;

const getToday = (): Date => {
  const d = new Date();
  d.setHours(0, 0, 0, 0);
  return d;
};

interface EventRowProps {
  event: MortgageTimelineEvent;
  isNext: boolean;
  today: Date;
}

function EventRow({ event, isNext, today }: EventRowProps) {
  if (event.type === 'rateChange') {
    return <RateChangeRow event={event as RateChangeTimelineEvent} />;
  }
  if (event.type === 'overpayment') {
    const isPast = new Date(event.date) < today;
    return <OverpaymentRow event={event as OverpaymentTimelineEvent} isPast={isPast} />;
  }
  if (event.type === 'disbursement') {
    return <DisbursementRow event={event as DisbursementTimelineEvent} />;
  }
  const e = event as InstallmentTimelineEvent;
  const isPast = new Date(e.date) < today;
  return <InstallmentRow event={e} isPast={isPast} isNext={isNext} />;
}

const showMoreBtnClass =
  'w-full py-3 px-4 flex items-center justify-center gap-2 text-sm font-semibold text-slate-500 dark:text-slate-500 bg-slate-50/30 dark:bg-slate-900/30 hover:bg-slate-100/60 dark:hover:bg-slate-800/50 transition-all rounded-xl border border-dashed border-slate-300/60 dark:border-slate-700/60 hover:border-slate-400/80 dark:hover:border-slate-600/80';

const showLessBtnClass =
  'w-full py-2 px-4 flex items-center justify-center gap-2 text-sm font-semibold text-slate-600 dark:text-slate-400 hover:text-slate-800 dark:hover:text-slate-300 transition-colors rounded-xl hover:bg-slate-100/40 dark:hover:bg-slate-800/30';

interface Props {
  events: MortgageTimelineEvent[];
}

export function TimelineList({ events }: Props) {
  const { t } = useTranslation();
  const today = getToday();
  const [revealedPastCount, setRevealedPastCount] = useState(0);
  const [revealedFutureCount, setRevealedFutureCount] = useState(0);

  const firstUpcomingInstallment = events.find(
    (e) => e.type === 'installment' && new Date((e as InstallmentTimelineEvent).date) >= today
  );

  const pastEvents = events.filter((e) => new Date(e.date) < today);
  const futureEvents = events.filter((e) => new Date(e.date) >= today);

  const recentPastEvents = pastEvents.slice(-VISIBLE_PAST_COUNT);
  const olderPastEvents = pastEvents.slice(0, Math.max(0, pastEvents.length - VISIBLE_PAST_COUNT));
  const upcomingFutureEvents = futureEvents.slice(0, VISIBLE_FUTURE_COUNT);
  const distantFutureEvents = futureEvents.slice(VISIBLE_FUTURE_COUNT);

  const visibleOlderPastEvents = olderPastEvents.slice(Math.max(0, olderPastEvents.length - revealedPastCount));
  const remainingOlderPastCount = Math.max(0, olderPastEvents.length - revealedPastCount);
  const nextPastChunkCount = Math.min(REVEAL_STEP, remainingOlderPastCount);

  const visibleDistantFutureEvents = distantFutureEvents.slice(0, revealedFutureCount);
  const remainingDistantFutureCount = Math.max(0, distantFutureEvents.length - revealedFutureCount);
  const nextFutureChunkCount = Math.min(REVEAL_STEP, remainingDistantFutureCount);

  return (
    <div className="space-y-1.5">
      {olderPastEvents.length > 0 && (
        <div className="space-y-1.5">
          <div className="flex flex-col sm:flex-row gap-2">
            {nextPastChunkCount > 0 && (
              <button
                type="button"
                onClick={() => setRevealedPastCount((v) => Math.min(v + REVEAL_STEP, olderPastEvents.length))}
                className={showMoreBtnClass}
              >
                <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 9l6 6 6-6" />
                </svg>
                {t('mortgage.timeline.showOlderPastEvents', { count: nextPastChunkCount })}
              </button>
            )}

            {revealedPastCount > 0 && (
              <button
                type="button"
                onClick={() => setRevealedPastCount(0)}
                className={showLessBtnClass}
              >
                <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 15l6-6 6 6" />
                </svg>
                {t('mortgage.timeline.showLess')}
              </button>
            )}
          </div>

          {visibleOlderPastEvents.map((event, idx) => (
            <EventRow key={`older-past-${idx}`} event={event} isNext={false} today={today} />
          ))}
        </div>
      )}

      {recentPastEvents.map((event, idx) => (
        <EventRow key={`recent-${idx}`} event={event} isNext={false} today={today} />
      ))}

      {upcomingFutureEvents.map((event, idx) => (
        <EventRow key={`future-${idx}`} event={event} isNext={event === firstUpcomingInstallment} today={today} />
      ))}

      {distantFutureEvents.length > 0 && (
        <div className="space-y-1.5">
          {visibleDistantFutureEvents.map((event, idx) => (
            <EventRow key={`distant-future-${idx}`} event={event} isNext={event === firstUpcomingInstallment} today={today} />
          ))}

          <div className="flex flex-col sm:flex-row gap-2">
            {nextFutureChunkCount > 0 && (
              <button
                type="button"
                onClick={() => setRevealedFutureCount((v) => Math.min(v + REVEAL_STEP, distantFutureEvents.length))}
                className={showMoreBtnClass}
              >
                <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 9l6 6 6-6" />
                </svg>
                {t('mortgage.timeline.showMoreFutureEvents', { count: nextFutureChunkCount })}
              </button>
            )}

            {revealedFutureCount > 0 && (
              <button
                type="button"
                onClick={() => setRevealedFutureCount(0)}
                className={showLessBtnClass}
              >
                <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 15l6-6 6 6" />
                </svg>
                {t('mortgage.timeline.showLess')}
              </button>
            )}
          </div>
        </div>
      )}
    </div>
  );
}
