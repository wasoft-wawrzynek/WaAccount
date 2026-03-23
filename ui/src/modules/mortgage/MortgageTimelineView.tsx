import { useCallback, useEffect, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { getMortgageTimeline, getMortgageStats } from '../../api/mortgage/endpoints';
import type {
  MortgageTimeline,
  MortgageStats,
  MortgageTimelineEvent,
  InstallmentTimelineEvent,
  OverpaymentTimelineEvent,
  DisbursementTimelineEvent,
  RateChangeTimelineEvent,
} from '../../api/mortgage/models';
import type { ApiError } from '../../api';
import { MortgageStatsPanel } from './components/MortgageStatsPanel.tsx';

interface Props {
  mortgageId: number;
  onBack: () => void;
  onAddRateChange: () => void;
  onAddOverpayment: () => void;
  onRecordDisbursement: () => void;
}

const formatCurrency = (value: number): string =>
  new Intl.NumberFormat('pl-PL', { style: 'currency', currency: 'PLN' }).format(value);

const formatPercent = (value: number): string =>
  `${(value * 100).toFixed(2)}%`;

const formatDate = (dateStr: string): string => {
  const date = new Date(dateStr);
  return date.toLocaleDateString('pl-PL', { year: 'numeric', month: '2-digit', day: '2-digit' });
};

const getToday = (): Date => {
  const d = new Date();
  d.setHours(0, 0, 0, 0);
  return d;
};

const timelineRowGridClass = 'grid grid-cols-1 gap-x-4 gap-y-3 md:grid-cols-[72px_132px_minmax(0,1.35fr)_minmax(132px,0.9fr)_minmax(132px,0.9fr)_minmax(132px,0.9fr)] md:items-center';

export function MortgageTimelineView({
  mortgageId,
  onBack,
  onAddRateChange,
  onAddOverpayment,
  onRecordDisbursement,
}: Props) {
  const { t } = useTranslation();
  const [timeline, setTimeline] = useState<MortgageTimeline | null>(null);
  const [stats, setStats] = useState<MortgageStats | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const tRef = useRef(t);
  tRef.current = t;

  const loadTimeline = useCallback(async () => {
    try {
      setLoading(true);
      setError('');
      const [timelineData, statisticsData] = await Promise.all([
        getMortgageTimeline(mortgageId),
        getMortgageStats(mortgageId),
      ]);
      setTimeline(timelineData);
      setStats(statisticsData);
    } catch (err) {
      setError((err as ApiError).message || tRef.current('common.error'));
    } finally {
      setLoading(false);
    }
  }, [mortgageId]);

  useEffect(() => {
    loadTimeline();
  }, [loadTimeline]);

  if (loading) {
    return (
      <div className="flex items-center justify-center py-12">
        <svg className="animate-spin h-8 w-8 text-primary-500" fill="none" viewBox="0 0 24 24">
          <circle className="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" strokeWidth="4" />
          <path className="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4zm2 5.291A7.962 7.962 0 014 12H0c0 3.042 1.135 5.824 3 7.938l3-2.647z" />
        </svg>
      </div>
    );
  }

  if (error) {
    return (
      <div className="p-6 bg-red-100/60 dark:bg-red-500/10 border-2 border-red-400/50 dark:border-red-500/50 rounded-2xl">
        <p className="text-red-700 dark:text-red-300 font-semibold">{error}</p>
      </div>
    );
  }

  if (!timeline || !stats) {
    return null;
  }

  const { pendingDisbursements } = timeline;

  return (
    <div className="space-y-6">
      <Header
        name={timeline.name}
        hasDisbursements={timeline.pendingDisbursements.length > 0 || timeline.events.some(e => e.type === 'disbursement')}
        pendingCount={pendingDisbursements.length}
        onBack={onBack}
        onAddRateChange={onAddRateChange}
        onAddOverpayment={onAddOverpayment}
        onRecordDisbursement={onRecordDisbursement}
        t={t}
      />

      <MortgageStatsPanel stats={stats} />

      {pendingDisbursements.length > 0 && (
        <div className="px-4 py-3 bg-amber-50/50 dark:bg-amber-900/10 rounded-2xl flex items-center gap-3">
          <svg className="w-5 h-5 text-amber-500 dark:text-amber-400 flex-shrink-0" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 9v2m0 4h.01m-6.938 4h13.856c1.54 0 2.502-1.667 1.732-3L13.732 4c-.77-1.333-2.694-1.333-3.464 0L3.34 16c-.77 1.333.192 3 1.732 3z" />
          </svg>
          <p className="text-sm text-amber-700 dark:text-amber-300">
            {t('mortgage.schedule.pendingTranchesWarning', { count: pendingDisbursements.length })}
          </p>
          <button
            type="button"
            onClick={onRecordDisbursement}
            className="ml-auto text-sm font-bold text-amber-700 dark:text-amber-300 hover:text-amber-800 dark:hover:text-amber-200 underline underline-offset-2 transition-colors whitespace-nowrap"
          >
            {t('mortgage.schedule.recordNow')}
          </button>
        </div>
      )}

      {timeline.events.length === 0 ? (
        <div className="p-8 text-center">
          <svg className="w-12 h-12 mx-auto mb-3 text-light-400 dark:text-gray-600" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={1.5} d="M9 5H7a2 2 0 00-2 2v12a2 2 0 002 2h10a2 2 0 002-2V7a2 2 0 00-2-2h-2M9 5a2 2 0 002 2h2a2 2 0 002-2M9 5a2 2 0 012-2h2a2 2 0 012 2" />
          </svg>
          <p className="text-dark-500 dark:text-gray-400 font-semibold">{t('mortgage.timeline.noEventsYet')}</p>
          <p className="text-sm text-light-500 dark:text-gray-500 mt-1">{t('mortgage.timeline.noEventsHint')}</p>
        </div>
      ) : (
        <TimelineList events={timeline.events} t={t} />
      )}
    </div>
  );
}

/* ── Header ─────────────────────────────────────────────────────── */

function Header({
  name, hasDisbursements, pendingCount, onBack, onAddRateChange, onAddOverpayment, onRecordDisbursement, t,
}: {
  name: string;
  hasDisbursements: boolean;
  pendingCount: number;
  onBack: () => void;
  onAddRateChange: () => void;
  onAddOverpayment: () => void;
  onRecordDisbursement: () => void;
  t: ReturnType<typeof useTranslation>['t'];
}) {
  const btnClass = 'flex items-center gap-2 px-3 py-2 text-sm font-bold bg-white/40 dark:bg-dark-800/50 border border-primary-600/30 dark:border-primary-500/20 hover:border-primary-600/60 dark:hover:border-primary-500/40 rounded-xl transition-all duration-300 text-dark-700 dark:text-gray-300';
  return (
    <div className="flex items-center gap-4 flex-wrap">
      <button
        type="button"
        onClick={onBack}
        className="w-10 h-10 rounded-xl bg-white/40 dark:bg-dark-800/50 border border-primary-600/30 dark:border-primary-500/20 hover:border-primary-600/60 dark:hover:border-primary-500/40 flex items-center justify-center transition-all duration-300"
      >
        <svg className="w-4 h-4 text-dark-700 dark:text-gray-300" fill="none" viewBox="0 0 24 24" stroke="currentColor">
          <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M15 19l-7-7 7-7" />
        </svg>
      </button>
      <h2 className="text-2xl font-black text-dark-900 dark:text-primary-400">{name}</h2>
      <div className="flex-1" />
      {hasDisbursements && (
        <button type="button" onClick={onRecordDisbursement} className={btnClass}>
          <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M8 7h12m0 0l-4-4m4 4l-4 4m0 6H4m0 0l4 4m-4-4l4-4" />
          </svg>
          {t('mortgage.schedule.recordTrancheDisbursement')}
          {pendingCount > 0 && (
            <span className="inline-flex items-center justify-center w-5 h-5 text-xs font-black rounded-full bg-amber-400 text-black">
              {pendingCount}
            </span>
          )}
        </button>
      )}
      <button type="button" onClick={onAddRateChange} className={btnClass}>
        <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
          <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M9 19v-6a2 2 0 00-2-2H5a2 2 0 00-2 2v6a2 2 0 002 2h2a2 2 0 002-2zm0 0V9a2 2 0 012-2h2a2 2 0 012 2v10m-6 0a2 2 0 002 2h2a2 2 0 002-2m0 0V5a2 2 0 012-2h2a2 2 0 012 2v14a2 2 0 01-2 2h-2a2 2 0 01-2-2z" />
        </svg>
        {t('mortgage.schedule.addRateChange')}
      </button>
      <button type="button" onClick={onAddOverpayment} className={btnClass}>
        <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
          <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 6v6m0 0v6m0-6h6m-6 0H6" />
        </svg>
        {t('mortgage.schedule.addOverpayment')}
      </button>
    </div>
  );
}

/* ── Timeline list ───────────────────────────────────────────────── */

function TimelineList({ events, t }: { events: MortgageTimelineEvent[]; t: ReturnType<typeof useTranslation>['t'] }) {
  const today = getToday();
  const [revealedPastCount, setRevealedPastCount] = useState(0);
  const [revealedFutureCount, setRevealedFutureCount] = useState(0);

  const firstUpcomingInstallment = events.find(
    (e) => e.type === 'installment' && new Date((e as InstallmentTimelineEvent).date) >= today
  );

  const pastEvents = events.filter((e) => new Date(e.date) < today);
  const futureEvents = events.filter((e) => new Date(e.date) >= today);

  const visiblePastCount = 4;
  const visibleFutureCount = 6;
  const revealStep = 10;

  const recentPastEvents = pastEvents.slice(-visiblePastCount);
  const olderPastEvents = pastEvents.slice(0, Math.max(0, pastEvents.length - visiblePastCount));
  const upcomingFutureEvents = futureEvents.slice(0, visibleFutureCount);
  const distantFutureEvents = futureEvents.slice(visibleFutureCount);

  const hasOlderPast = olderPastEvents.length > 0;
  const hasDistantFuture = distantFutureEvents.length > 0;

  const visibleOlderPastEvents = olderPastEvents.slice(Math.max(0, olderPastEvents.length - revealedPastCount));
  const remainingOlderPastCount = Math.max(0, olderPastEvents.length - revealedPastCount);
  const nextPastChunkCount = Math.min(revealStep, remainingOlderPastCount);

  const visibleDistantFutureEvents = distantFutureEvents.slice(0, revealedFutureCount);
  const remainingDistantFutureCount = Math.max(0, distantFutureEvents.length - revealedFutureCount);
  const nextFutureChunkCount = Math.min(revealStep, remainingDistantFutureCount);

  return (
    <div className="space-y-1.5">
      {hasOlderPast && (
        <div className="space-y-1.5">
          <div className="flex flex-col sm:flex-row gap-2">
            {nextPastChunkCount > 0 && (
              <button
                type="button"
                onClick={() => setRevealedPastCount((v) => Math.min(v + revealStep, olderPastEvents.length))}
                className="w-full py-3 px-4 flex items-center justify-center gap-2 text-sm font-semibold text-slate-500 dark:text-slate-500 bg-slate-50/30 dark:bg-slate-900/30 hover:bg-slate-100/60 dark:hover:bg-slate-800/50 transition-all rounded-xl border border-dashed border-slate-300/60 dark:border-slate-700/60 hover:border-slate-400/80 dark:hover:border-slate-600/80"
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
                className="w-full py-2 px-4 flex items-center justify-center gap-2 text-sm font-semibold text-slate-600 dark:text-slate-400 hover:text-slate-800 dark:hover:text-slate-300 transition-colors rounded-xl hover:bg-slate-100/40 dark:hover:bg-slate-800/30"
              >
                <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 15l6-6 6 6" />
                </svg>
                {t('mortgage.timeline.showLess')}
              </button>
            )}
          </div>

          {visibleOlderPastEvents.map((event, idx) => (
            <EventRow
              key={`older-past-${idx}`}
              event={event}
              isNext={false}
              today={today}
              t={t}
            />
          ))}
        </div>
      )}

      {recentPastEvents.map((event, idx) => (
        <EventRow
          key={`recent-${idx}`}
          event={event}
          isNext={false}
          today={today}
          t={t}
        />
      ))}

      {upcomingFutureEvents.map((event, idx) => (
        <EventRow
          key={`future-${idx}`}
          event={event}
          isNext={event === firstUpcomingInstallment}
          today={today}
          t={t}
        />
      ))}

      {hasDistantFuture && (
        <div className="space-y-1.5">
          {visibleDistantFutureEvents.map((event, idx) => (
            <EventRow
              key={`distant-future-${idx}`}
              event={event}
              isNext={event === firstUpcomingInstallment}
              today={today}
              t={t}
            />
          ))}

          <div className="flex flex-col sm:flex-row gap-2">
            {nextFutureChunkCount > 0 && (
              <button
                type="button"
                onClick={() => setRevealedFutureCount((v) => Math.min(v + revealStep, distantFutureEvents.length))}
                className="w-full py-3 px-4 flex items-center justify-center gap-2 text-sm font-semibold text-slate-500 dark:text-slate-500 bg-slate-50/30 dark:bg-slate-900/30 hover:bg-slate-100/60 dark:hover:bg-slate-800/50 transition-all rounded-xl border border-dashed border-slate-300/60 dark:border-slate-700/60 hover:border-slate-400/80 dark:hover:border-slate-600/80"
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
                className="w-full py-2 px-4 flex items-center justify-center gap-2 text-sm font-semibold text-slate-600 dark:text-slate-400 hover:text-slate-800 dark:hover:text-slate-300 transition-colors rounded-xl hover:bg-slate-100/40 dark:hover:bg-slate-800/30"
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

/* ── Event row dispatcher ────────────────────────────────────────── */

function EventRow({
  event, isNext, today, t,
}: {
  event: MortgageTimelineEvent;
  isNext: boolean;
  today: Date;
  t: ReturnType<typeof useTranslation>['t'];
}) {
  if (event.type === 'rateChange') {
    return <RateChangeRow event={event as RateChangeTimelineEvent} t={t} />;
  }
  if (event.type === 'overpayment') {
    const isPast = new Date(event.date) < today;
    return <OverpaymentRow event={event as OverpaymentTimelineEvent} isPast={isPast} t={t} />;
  }
  if (event.type === 'disbursement') {
    return <DisbursementRow event={event as DisbursementTimelineEvent} t={t} />;
  }
  const e = event as InstallmentTimelineEvent;
  const isPast = new Date(e.date) < today;
  return <InstallmentRow event={e} isPast={isPast} isNext={isNext} t={t} />;
}

/* ── Rate change divider row ─────────────────────────────────────── */

function RateChangeRow({ event, t }: { event: RateChangeTimelineEvent; t: ReturnType<typeof useTranslation>['t'] }) {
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

/* ── Overpayment row ─────────────────────────────────────────────── */

function OverpaymentRow({ event, isPast, t }: { event: OverpaymentTimelineEvent; isPast: boolean; t: ReturnType<typeof useTranslation>['t'] }) {
  return (
    <div className={`px-4 md:px-5 py-2 rounded-2xl ${isPast ? 'bg-emerald-100/55 dark:bg-emerald-950/20' : 'bg-emerald-50/70 dark:bg-emerald-900/15'}`}>
      <div className={timelineRowGridClass}>
        <div className="flex items-center h-full">
          <span className="inline-flex h-8 w-8 items-center justify-center rounded-full bg-emerald-200/70 text-emerald-800 dark:bg-emerald-800/60 dark:text-emerald-100" title={t('mortgage.timeline.overpayment')}>
            <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.2} d="M12 5v12m0 0l-4-4m4 4l4-4" />
            </svg>
          </span>
          <span className="sr-only">{t('mortgage.timeline.overpayment')}</span>
        </div>

        <div className="text-sm font-medium text-dark-600 dark:text-gray-300 whitespace-nowrap">
          {formatDate(event.date)}
        </div>

        <div className="hidden md:block" />

        <Metric
          label={t('mortgage.schedule.installment')}
          value={formatCurrency(event.amount)}
          valueClass="text-emerald-800 dark:text-emerald-200 text-sm md:text-base font-semibold"
        />
        <Metric
          label={t('mortgage.schedule.interest')}
          value={formatCurrency(event.accruedInterest)}
          valueClass="text-red-600 dark:text-red-400 text-sm md:text-base font-semibold"
        />
        <Metric
          label={t('mortgage.schedule.principal')}
          value={`-${formatCurrency(event.principalReduction)}`}
          valueClass="text-green-600 dark:text-green-400 text-sm md:text-base font-semibold"
        />
      </div>
    </div>
  );
}

/* ── Disbursement row ────────────────────────────────────────────── */

function DisbursementRow({ event, t }: { event: DisbursementTimelineEvent; t: ReturnType<typeof useTranslation>['t'] }) {
  return (
    <div className="px-4 md:px-5 py-2 rounded-2xl bg-sky-50/65 dark:bg-sky-900/15">
      <div className={timelineRowGridClass}>
        <div className="flex items-center h-full">
          <span className="inline-flex h-8 w-8 items-center justify-center rounded-full bg-sky-200/70 text-sky-800 dark:bg-sky-800/60 dark:text-sky-100" title={t('mortgage.timeline.disbursement')}>
            <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.2} d="M12 19V7m0 0l-4 4m4-4l4 4" />
            </svg>
          </span>
          <span className="sr-only">{t('mortgage.timeline.disbursement')}</span>
        </div>

        <div className="text-sm font-medium text-dark-600 dark:text-gray-300 whitespace-nowrap">
          {formatDate(event.date)}
        </div>

        <div className="hidden md:block" />
        <div className="hidden md:block" />
        <div className="hidden md:block" />

        <Metric
          label={t('mortgage.schedule.principal')}
          value={`+${formatCurrency(event.amount)}`}
          valueClass="text-red-600 dark:text-red-400 text-sm md:text-base font-semibold"
        />
      </div>
    </div>
  );
}

/* ── Installment row ─────────────────────────────────────────────── */

function InstallmentRow({
  event, isPast, isNext, t,
}: {
  event: InstallmentTimelineEvent;
  isPast: boolean;
  isNext: boolean;
  t: ReturnType<typeof useTranslation>['t'];
}) {
  const containerClass = [
    'px-4 md:px-5 py-3 rounded-2xl transition-all',
    isNext
      ? 'bg-white/80 dark:bg-dark-800/65 ring-2 ring-primary-500/60 dark:ring-primary-400/60 shadow-[0_0_0_6px_rgba(255,255,255,0.35)] dark:shadow-[0_0_0_6px_rgba(15,23,42,0.28)]'
      : isPast
      ? 'bg-slate-100/60 dark:bg-slate-900/35'
      : event.isGracePeriod
      ? 'bg-amber-50/35 dark:bg-amber-900/10'
      : 'bg-white/35 dark:bg-dark-900/15',
  ].filter(Boolean).join(' ');

  const valueClass = isNext
    ? 'text-base md:text-lg font-bold'
    : 'text-sm md:text-base font-semibold';

  return (
    <div className={containerClass}>
      <div className={timelineRowGridClass}>
        <div className="flex items-center gap-3 md:block">
          {event.isGracePeriod ? (
            <span
              className="inline-flex h-8 w-8 items-center justify-center rounded-full bg-amber-300 text-amber-900 text-[11px] font-black uppercase tracking-[0.04em]"
              title={t('mortgage.schedule.gracePeriod')}
            >
              #{event.installmentNumber}
            </span>
          ) : (
            <div className="text-xs font-black uppercase tracking-[0.18em] text-dark-400 dark:text-gray-500">
              #{event.installmentNumber}
            </div>
          )}
        </div>

        <div className="text-sm font-medium text-dark-600 dark:text-gray-300 whitespace-nowrap">
          {formatDate(event.date)}
        </div>

        <Metric
          label={t('mortgage.schedule.balanceBefore')}
          value={formatCurrency(event.balanceBefore)}
          valueClass={`text-dark-800 dark:text-gray-100 ${valueClass}`}
        />
        <Metric
          label={t('mortgage.schedule.installment')}
          value={formatCurrency(event.installmentAmount)}
          valueClass={`text-dark-900 dark:text-white ${valueClass}`}
        />
        <Metric
          label={t('mortgage.schedule.interest')}
          value={formatCurrency(event.interestAmount)}
          valueClass={`text-red-600 dark:text-red-400 ${valueClass}`}
        />
        <Metric
          label={t('mortgage.schedule.principal')}
          value={`-${formatCurrency(event.principalAmount)}`}
          valueClass={`text-green-600 dark:text-green-400 ${valueClass}`}
        />
      </div>
    </div>
  );
}

function Metric({ label, value, valueClass }: { label: string; value: string; valueClass: string }) {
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
