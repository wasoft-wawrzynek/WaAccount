import { useCallback, useEffect, useMemo, useState } from 'react';
import useEmblaCarousel from 'embla-carousel-react';
import { useTranslation } from 'react-i18next';
import type {
  DisbursementTimelineEvent,
  InstallmentTimelineEvent,
  MortgageTimelineEvent,
  OverpaymentTimelineEvent,
  RateChangeTimelineEvent,
} from '../../../../../api/mortgage/models';
import { formatCurrency, formatDate, formatPercent } from '../../../shared/helpers';

const getToday = (): Date => {
  const d = new Date();
  d.setHours(0, 0, 0, 0);
  return d;
};

// ─────────────────────────────────────────────
// Card components
// ─────────────────────────────────────────────

function InstallmentCard({
  event,
  isPast,
  isNext,
}: {
  event: InstallmentTimelineEvent;
  isPast: boolean;
  isNext: boolean;
}) {
  const { t } = useTranslation();

  const bg = isNext
    ? 'bg-white dark:bg-dark-800/80 ring-2 ring-primary-500/50 dark:ring-primary-400/50 shadow-lg shadow-primary-500/10'
    : isPast
      ? 'bg-slate-100/90 dark:bg-slate-900/60'
      : event.isGracePeriod
        ? 'bg-amber-50/70 dark:bg-amber-900/20'
        : 'bg-white/60 dark:bg-dark-900/30';

  const numberClass = isPast
    ? 'text-dark-300 dark:text-gray-600'
    : 'text-dark-400 dark:text-gray-500';

  const dateClass = isPast
    ? 'text-dark-400 dark:text-gray-500'
    : 'text-dark-600 dark:text-gray-300';

  const mainAmountClass = isNext
    ? 'text-dark-900 dark:text-white'
    : isPast
      ? 'text-dark-500 dark:text-gray-400'
      : 'text-dark-800 dark:text-gray-100';

  const balanceClass = isPast ? 'text-dark-400 dark:text-gray-500' : 'text-dark-700 dark:text-gray-200';

  return (
    <div className={`rounded-3xl p-5 flex flex-col gap-4 ${bg}`}>
      <div className="flex items-center justify-between gap-2">
        <div className="flex items-center gap-2">
          {event.isGracePeriod ? (
            <span
              className="inline-flex h-7 w-7 items-center justify-center rounded-full bg-amber-300 text-amber-900 text-[11px] font-black"
              title={t('mortgage.timeline.gracePeriod')}
            >
              #{event.installmentNumber}
            </span>
          ) : (
            <span className={`text-xs font-black uppercase tracking-[0.18em] ${numberClass}`}>
              #{event.installmentNumber}
            </span>
          )}
        </div>

        <div className="flex items-center gap-2 min-w-0">
          {isNext && (
            <span className="flex-shrink-0 px-2 py-0.5 rounded-full bg-primary-500 text-dark-900 text-[10px] font-bold uppercase tracking-wide">
              {t('mortgage.timeline.current')}
            </span>
          )}
          <span className={`text-sm font-medium whitespace-nowrap ${dateClass}`}>
            {formatDate(event.date)}
          </span>
        </div>
      </div>

      <div>
        <div className="text-[10px] font-semibold uppercase tracking-[0.18em] text-dark-300 dark:text-gray-600">
          {t('mortgage.timeline.installment')}
        </div>
        <div className={`text-3xl font-bold mt-0.5 tabular-nums ${mainAmountClass}`}>
          {formatCurrency(event.installmentAmount)}
        </div>
      </div>

      <div className="flex flex-col gap-2.5 pt-3 border-t border-slate-200/60 dark:border-slate-700/40">
        <div className="flex items-baseline justify-between gap-3 min-w-0">
          <span className="text-[9px] font-semibold uppercase tracking-[0.12em] text-dark-300 dark:text-gray-600 whitespace-nowrap shrink-0">
            {t('mortgage.timeline.balanceBefore')}
          </span>
          <span className={`text-sm font-semibold tabular-nums truncate ${balanceClass}`}>
            {formatCurrency(event.balanceBefore)}
          </span>
        </div>
        <div className="grid grid-cols-2 gap-3">
          <div>
            <div className="text-[9px] font-semibold uppercase tracking-[0.12em] text-dark-300 dark:text-gray-600 mb-0.5">
              {t('mortgage.timeline.interest')}
            </div>
            <div className="text-sm font-semibold tabular-nums text-red-500 dark:text-red-400">
              {formatCurrency(event.interestAmount)}
            </div>
          </div>
          <div>
            <div className="text-[9px] font-semibold uppercase tracking-[0.12em] text-dark-300 dark:text-gray-600 mb-0.5">
              {t('mortgage.timeline.principal')}
            </div>
            <div className="text-sm font-semibold tabular-nums text-green-600 dark:text-green-400">
              -{formatCurrency(event.principalAmount)}
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}

function OverpaymentCard({
  event,
  isPast,
}: {
  event: OverpaymentTimelineEvent;
  isPast: boolean;
}) {
  const { t } = useTranslation();

  const bg = isPast
    ? 'bg-emerald-100/80 dark:bg-emerald-950/30'
    : 'bg-emerald-50/80 dark:bg-emerald-900/20';

  return (
    <div className={`rounded-3xl p-5 flex flex-col gap-4 ${bg}`}>
      <div className="flex items-center justify-between gap-2">
        <div className="flex items-center gap-2">
          <span className="inline-flex h-7 w-7 items-center justify-center rounded-full bg-emerald-200/70 text-emerald-800 dark:bg-emerald-800/60 dark:text-emerald-100">
            <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.2} d="M12 5v12m0 0l-4-4m4 4l4-4" />
            </svg>
          </span>
          <span className="text-xs font-bold uppercase tracking-[0.18em] text-emerald-700 dark:text-emerald-400">
            {t('mortgage.timeline.overpayment')}
          </span>
        </div>
        <span className="text-sm font-medium text-dark-600 dark:text-gray-300 whitespace-nowrap">
          {formatDate(event.date)}
        </span>
      </div>

      <div>
        <div className="text-[10px] font-semibold uppercase tracking-[0.18em] text-dark-300 dark:text-gray-600">
          {t('mortgage.timeline.installment')}
        </div>
        <div className="text-3xl font-bold mt-0.5 tabular-nums text-emerald-700 dark:text-emerald-300">
          {formatCurrency(event.amount)}
        </div>
      </div>

      <div className="grid grid-cols-2 gap-3 pt-3 border-t border-emerald-200/60 dark:border-emerald-800/40">
        <div>
          <div className="text-[9px] font-semibold uppercase tracking-[0.12em] text-dark-300 dark:text-gray-600 mb-0.5">
            {t('mortgage.timeline.interest')}
          </div>
          <div className="text-sm font-semibold tabular-nums text-red-500 dark:text-red-400">
            {formatCurrency(event.accruedInterest)}
          </div>
        </div>
        <div>
          <div className="text-[9px] font-semibold uppercase tracking-[0.12em] text-dark-300 dark:text-gray-600 mb-0.5">
            {t('mortgage.timeline.principal')}
          </div>
          <div className="text-sm font-semibold tabular-nums text-green-600 dark:text-green-400">
            -{formatCurrency(event.principalReduction)}
          </div>
        </div>
      </div>
    </div>
  );
}

function DisbursementCard({ event }: { event: DisbursementTimelineEvent }) {
  const { t } = useTranslation();

  return (
    <div className="rounded-3xl p-5 flex flex-col gap-4 bg-sky-50/80 dark:bg-sky-900/20">
      <div className="flex items-center justify-between gap-2">
        <div className="flex items-center gap-2">
          <span className="inline-flex h-7 w-7 items-center justify-center rounded-full bg-sky-200/70 text-sky-800 dark:bg-sky-800/60 dark:text-sky-100">
            <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.2} d="M12 19V7m0 0l-4 4m4-4l4 4" />
            </svg>
          </span>
          <span className="text-xs font-bold uppercase tracking-[0.18em] text-sky-700 dark:text-sky-400">
            {t('mortgage.timeline.disbursement')}
          </span>
        </div>
        <span className="text-sm font-medium text-dark-600 dark:text-gray-300 whitespace-nowrap">
          {formatDate(event.date)}
        </span>
      </div>

      <div>
        <div className="text-[10px] font-semibold uppercase tracking-[0.18em] text-dark-300 dark:text-gray-600">
          {t('mortgage.timeline.principal')}
        </div>
        <div className="text-3xl font-bold mt-0.5 tabular-nums text-sky-600 dark:text-sky-300">
          +{formatCurrency(event.amount)}
        </div>
      </div>
    </div>
  );
}

function RateChangeCard({ event }: { event: RateChangeTimelineEvent }) {
  const { t } = useTranslation();
  const isKnown = event.newWiborRate !== null;

  return (
    <div className="rounded-3xl p-5 flex flex-col gap-4 bg-slate-50/80 dark:bg-slate-800/30">
      <div className="flex items-center justify-between gap-2">
        <div className="flex items-center gap-2">
          <span className="inline-flex h-7 w-7 items-center justify-center rounded-full bg-slate-200/80 text-slate-600 dark:bg-slate-700/60 dark:text-slate-300">
            <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M7 16V4m0 0L3 8m4-4l4 4M17 8v12m0 0l4-4m-4 4l-4-4" />
            </svg>
          </span>
          <span className="text-xs font-bold uppercase tracking-[0.18em] text-slate-600 dark:text-slate-400">
            {isKnown ? t('mortgage.timeline.rateChangeTo') : t('mortgage.timeline.rateChangePlanned')}
          </span>
        </div>
        <span className="text-sm font-medium text-dark-600 dark:text-gray-300 whitespace-nowrap">
          {formatDate(event.date)}
        </span>
      </div>

      {isKnown && event.newTotalRate !== null && (
        <div>
          <div className="text-[10px] font-semibold uppercase tracking-[0.18em] text-dark-300 dark:text-gray-600">
            {t('mortgage.timeline.rateChangeTo')}
          </div>
          <div className="text-3xl font-bold mt-0.5 tabular-nums text-slate-600 dark:text-slate-300">
            {formatPercent(event.newTotalRate)}
          </div>
        </div>
      )}

      {!isKnown && (
        <p className="text-sm text-slate-500 dark:text-slate-400 italic">
          {t('mortgage.timeline.rateChangePlanned')}
        </p>
      )}
    </div>
  );
}

// ─────────────────────────────────────────────
// Event card dispatcher
// ─────────────────────────────────────────────

interface EventCardProps {
  event: MortgageTimelineEvent;
  today: Date;
  firstUpcomingInstallment: MortgageTimelineEvent | undefined;
}

function EventCard({ event, today, firstUpcomingInstallment }: EventCardProps) {
  const isPast = new Date(event.date) < today;
  const isNext = event === firstUpcomingInstallment;

  switch (event.type) {
    case 'installment':
      return <InstallmentCard event={event as InstallmentTimelineEvent} isPast={isPast} isNext={isNext} />;
    case 'overpayment':
      return <OverpaymentCard event={event as OverpaymentTimelineEvent} isPast={isPast} />;
    case 'disbursement':
      return <DisbursementCard event={event as DisbursementTimelineEvent} />;
    case 'rateChange':
      return <RateChangeCard event={event as RateChangeTimelineEvent} />;
  }
}

// ─────────────────────────────────────────────
// Main carousel
// ─────────────────────────────────────────────

interface Props {
  events: MortgageTimelineEvent[];
}

export function TimelineCarousel({ events }: Props) {
  const today = useMemo(() => getToday(), []);

  const firstUpcomingInstallment = useMemo(
    () =>
      events.find(
        (e) => e.type === 'installment' && new Date((e as InstallmentTimelineEvent).date) >= today,
      ),
    [events, today],
  );

  const initialIdx = useMemo(() => {
    const idx = events.findIndex((e) => e === firstUpcomingInstallment);
    return idx >= 0 ? idx : 0;
  }, [events, firstUpcomingInstallment]);

  const [emblaRef, emblaApi] = useEmblaCarousel({
    startIndex: initialIdx,
    align: 'center',
    loop: false,
  });

  const [activeIdx, setActiveIdx] = useState(initialIdx);

  // Keep activeIdx in sync with Embla's internal selected index.
  useEffect(() => {
    if (!emblaApi) return;
    const onSelect = () => setActiveIdx(emblaApi.selectedScrollSnap());
    emblaApi.on('select', onSelect);
    // Sync once on mount in case Embla snapped to a slightly different index.
    onSelect();
    return () => { emblaApi.off('select', onSelect); };
  }, [emblaApi]);

  const scrollToIndex = useCallback(
    (idx: number) => {
      emblaApi?.scrollTo(idx);
    },
    [emblaApi],
  );

  const isOnCurrent = activeIdx === initialIdx;

  return (
    <div className="select-none">
      {/* Embla viewport — overflow hidden is required by Embla */}
      <div ref={emblaRef} className="overflow-hidden py-3 px-1">
        <div className="flex gap-3">
          {events.map((event, idx) => (
            <div key={idx} className="flex-shrink-0 w-[calc(100%-2rem)]">
              <EventCard event={event} today={today} firstUpcomingInstallment={firstUpcomingInstallment} />
            </div>
          ))}
        </div>
      </div>

      <div className="flex items-center justify-center gap-3 mt-1 px-4">
        <button
          onClick={() => scrollToIndex(activeIdx - 1)}
          disabled={activeIdx === 0}
          className="flex items-center justify-center h-9 w-9 rounded-full bg-white/70 dark:bg-dark-800/70 border border-slate-200/70 dark:border-slate-700/60 text-dark-500 dark:text-gray-400 disabled:opacity-30 disabled:cursor-not-allowed transition-opacity active:scale-95"
          aria-label="Previous"
        >
          <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M15 19l-7-7 7-7" />
          </svg>
        </button>

        <div className="flex items-center gap-2">
          <span className="text-sm font-semibold tabular-nums text-dark-400 dark:text-gray-500 min-w-[4.5rem] text-center">
            {activeIdx + 1} / {events.length}
          </span>
          {!isOnCurrent && firstUpcomingInstallment && (
            <button
              type="button"
              onClick={() => scrollToIndex(initialIdx)}
              className="px-2.5 py-1 rounded-full text-[10px] font-bold uppercase tracking-wide bg-primary-500/20 dark:bg-primary-400/15 text-primary-700 dark:text-primary-300 hover:bg-primary-500/30 transition-colors"
              aria-label="Back to current"
              title="Back to current"
            >
              ↩
            </button>
          )}
        </div>

        <button
          onClick={() => scrollToIndex(activeIdx + 1)}
          disabled={activeIdx === events.length - 1}
          className="flex items-center justify-center h-9 w-9 rounded-full bg-white/70 dark:bg-dark-800/70 border border-slate-200/70 dark:border-slate-700/60 text-dark-500 dark:text-gray-400 disabled:opacity-30 disabled:cursor-not-allowed transition-opacity active:scale-95"
          aria-label="Next"
        >
          <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M9 5l7 7-7 7" />
          </svg>
        </button>
      </div>
    </div>
  );
}
