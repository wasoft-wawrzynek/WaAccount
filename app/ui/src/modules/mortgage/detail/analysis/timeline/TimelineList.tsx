import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import type {
  MortgageTimelineEvent,
  InstallmentTimelineEvent,
  OverpaymentTimelineEvent,
  DisbursementTimelineEvent,
  RateChangeTimelineEvent,
} from '../../../../../api/mortgage/models';
import { ShowMoreButton, ShowLessButton } from '../../../../../components/ui/ShowMoreLessButtons';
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
  if (event.type === 'rateChange') return <RateChangeRow event={event as RateChangeTimelineEvent} />;
  if (event.type === 'overpayment') {
    const isPast = new Date(event.date) < today;
    return <OverpaymentRow event={event as OverpaymentTimelineEvent} isPast={isPast} />;
  }
  if (event.type === 'disbursement') return <DisbursementRow event={event as DisbursementTimelineEvent} />;
  const e = event as InstallmentTimelineEvent;
  const isPast = new Date(e.date) < today;
  return <InstallmentRow event={e} isPast={isPast} isNext={isNext} />;
}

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
              <ShowMoreButton
                label={t('mortgage.timeline.showOlderPastEvents', { count: nextPastChunkCount })}
                onClick={() => setRevealedPastCount((v) => Math.min(v + REVEAL_STEP, olderPastEvents.length))}
              />
            )}
            {revealedPastCount > 0 && (
              <ShowLessButton
                label={t('mortgage.timeline.showLess')}
                onClick={() => setRevealedPastCount(0)}
              />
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
              <ShowMoreButton
                label={t('mortgage.timeline.showMoreFutureEvents', { count: nextFutureChunkCount })}
                onClick={() => setRevealedFutureCount((v) => Math.min(v + REVEAL_STEP, distantFutureEvents.length))}
              />
            )}
            {revealedFutureCount > 0 && (
              <ShowLessButton
                label={t('mortgage.timeline.showLess')}
                onClick={() => setRevealedFutureCount(0)}
              />
            )}
          </div>
        </div>
      )}
    </div>
  );
}
