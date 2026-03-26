import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { getScenarioComparison, getScenarios } from '../../../api/mortgage/endpoints';
import type { ScenarioComparison, ScenarioSummary, ComparisonEvent, ComparisonRow } from '../../../api/mortgage/models';
import type { ApiError } from '../../../api';
import { LoadingSpinner, ErrorAlert, BackButton } from '../shared/components/EditorCommon';
import { ComparisonInstallmentRow } from './ComparisonInstallmentRow';
import { ComparisonEventRow } from './ComparisonEventRow';

const VISIBLE_PAST_COUNT = 4;
const VISIBLE_FUTURE_COUNT = 6;
const REVEAL_STEP = 10;

const getToday = (): Date => {
  const d = new Date();
  d.setHours(0, 0, 0, 0);
  return d;
};

interface Props {
  mortgageId: number;
  onBack: () => void;
  onManageScenarios: () => void;
}

type TimelineItem =
  | { kind: 'row'; row: ComparisonRow }
  | { kind: 'event'; event: ComparisonEvent };

export function ComparisonView({ mortgageId, onBack, onManageScenarios }: Props) {
  const { t } = useTranslation();
  const tRef = useRef(t);
  tRef.current = t;

  const [scenarios, setScenarios] = useState<ScenarioSummary[]>([]);
  const [selectedScenarioId, setSelectedScenarioId] = useState<number | null>(null);
  const [comparison, setComparison] = useState<ScenarioComparison | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [revealedPastCount, setRevealedPastCount] = useState(0);
  const [revealedFutureCount, setRevealedFutureCount] = useState(0);

  const loadScenarios = useCallback(async () => {
    try {
      setLoading(true);
      setError('');
      const data = await getScenarios(mortgageId);
      setScenarios(data);
      if (data.length > 0) {
        setSelectedScenarioId(data[0].id);
      } else {
        setSelectedScenarioId(null);
        setLoading(false);
      }
    } catch (err) {
      setError((err as ApiError).message || tRef.current('common.error'));
      setLoading(false);
    }
  }, [mortgageId]);

  const loadComparison = useCallback(async (scenarioId: number) => {
    try {
      setLoading(true);
      setError('');
      const data = await getScenarioComparison(mortgageId, scenarioId);
      setComparison(data);
      setRevealedPastCount(0);
      setRevealedFutureCount(0);
    } catch (err) {
      setError((err as ApiError).message || tRef.current('common.error'));
    } finally {
      setLoading(false);
    }
  }, [mortgageId]);

  useEffect(() => {
    loadScenarios();
  }, [loadScenarios]);

  useEffect(() => {
    if (selectedScenarioId !== null) {
      loadComparison(selectedScenarioId);
    }
  }, [selectedScenarioId, loadComparison]);

  const costDifferenceChanges = useMemo(() => {
    if (!comparison) return new Map<number, number>();
    const map = new Map<number, number>();
    for (let i = 0; i < comparison.rows.length; i++) {
      const row = comparison.rows[i];
      const prev = i > 0 ? comparison.rows[i - 1].costDifference : 0;
      map.set(row.installmentNumber, row.costDifference - prev);
    }
    return map;
  }, [comparison]);

  if (loading) return <LoadingSpinner />;

  const actionBtnClass =
    'flex items-center gap-2 px-3 py-2 text-sm font-bold bg-white/40 dark:bg-dark-800/50 border border-primary-600/30 dark:border-primary-500/20 hover:border-primary-600/60 dark:hover:border-primary-500/40 rounded-xl transition-all text-dark-700 dark:text-gray-300';

  const showMoreBtnClass =
    'w-full py-3 px-4 flex items-center justify-center gap-2 text-sm font-semibold text-slate-500 dark:text-slate-500 bg-slate-50/30 dark:bg-slate-900/30 hover:bg-slate-100/60 dark:hover:bg-slate-800/50 transition-all rounded-xl border border-dashed border-slate-300/60 dark:border-slate-700/60 hover:border-slate-400/80 dark:hover:border-slate-600/80';

  const showLessBtnClass =
    'w-full py-2 px-4 flex items-center justify-center gap-2 text-sm font-semibold text-slate-600 dark:text-slate-400 hover:text-slate-800 dark:hover:text-slate-300 transition-colors rounded-xl hover:bg-slate-100/40 dark:hover:bg-slate-800/30';

  const buildTimeline = (): TimelineItem[] => {
    if (!comparison) return [];

    const items: TimelineItem[] = [];
    const events = [...comparison.events].sort((a, b) => a.date.localeCompare(b.date));

    let evtIdx = 0;
    for (const row of comparison.rows) {
      while (evtIdx < events.length && events[evtIdx].date < row.date) {
        items.push({ kind: 'event', event: events[evtIdx] });
        evtIdx++;
      }
      items.push({ kind: 'row', row });
    }
    while (evtIdx < events.length) {
      items.push({ kind: 'event', event: events[evtIdx] });
      evtIdx++;
    }

    return items;
  };

  const today = getToday();
  const timeline = buildTimeline();

  const pastItems = timeline.filter((item) => {
    const date = item.kind === 'row' ? item.row.date : item.event.date;
    return new Date(date) < today;
  });
  const futureItems = timeline.filter((item) => {
    const date = item.kind === 'row' ? item.row.date : item.event.date;
    return new Date(date) >= today;
  });

  const recentPastItems = pastItems.slice(-VISIBLE_PAST_COUNT);
  const olderPastItems = pastItems.slice(0, Math.max(0, pastItems.length - VISIBLE_PAST_COUNT));
  const upcomingFutureItems = futureItems.slice(0, VISIBLE_FUTURE_COUNT);
  const distantFutureItems = futureItems.slice(VISIBLE_FUTURE_COUNT);

  const visibleOlderPastItems = olderPastItems.slice(Math.max(0, olderPastItems.length - revealedPastCount));
  const remainingOlderPastCount = Math.max(0, olderPastItems.length - revealedPastCount);
  const nextPastChunkCount = Math.min(REVEAL_STEP, remainingOlderPastCount);

  const visibleDistantFutureItems = distantFutureItems.slice(0, revealedFutureCount);
  const remainingDistantFutureCount = Math.max(0, distantFutureItems.length - revealedFutureCount);
  const nextFutureChunkCount = Math.min(REVEAL_STEP, remainingDistantFutureCount);

  const renderItem = (item: TimelineItem, key: string) => {
    if (item.kind === 'event') {
      return <ComparisonEventRow key={key} event={item.event} />;
    }
    return <ComparisonInstallmentRow key={key} row={item.row} costDifferenceChange={costDifferenceChanges.get(item.row.installmentNumber) ?? 0} />;
  };

  return (
    <div className="space-y-6">
      {/* Header */}
      <div className="flex items-center gap-4 flex-wrap">
        <BackButton onClick={onBack} />
        <h2 className="text-2xl font-black text-dark-900 dark:text-primary-400">
          {comparison?.mortgageName ?? t('mortgage.comparison.title')}
        </h2>
        <div className="flex-1" />
        <button type="button" onClick={onManageScenarios} className={actionBtnClass}>
          <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M10.325 4.317c.426-1.756 2.924-1.756 3.35 0a1.724 1.724 0 002.573 1.066c1.543-.94 3.31.826 2.37 2.37a1.724 1.724 0 001.065 2.572c1.756.426 1.756 2.924 0 3.35a1.724 1.724 0 00-1.066 2.573c.94 1.543-.826 3.31-2.37 2.37a1.724 1.724 0 00-2.572 1.065c-.426 1.756-2.924 1.756-3.35 0a1.724 1.724 0 00-2.573-1.066c-1.543.94-3.31-.826-2.37-2.37a1.724 1.724 0 00-1.065-2.572c-1.756-.426-1.756-2.924 0-3.35a1.724 1.724 0 001.066-2.573c-.94-1.543.826-3.31 2.37-2.37.996.608 2.296.07 2.572-1.065z" />
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M15 12a3 3 0 11-6 0 3 3 0 016 0z" />
          </svg>
          {t('mortgage.comparison.manageScenarios')}
        </button>
      </div>

      {scenarios.length === 0 ? (
        <div className="p-8 text-center">
          <svg className="w-12 h-12 mx-auto mb-3 text-light-400 dark:text-gray-600" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={1.5} d="M9 17v-2m3 2v-4m3 4v-6m2 10H7a2 2 0 01-2-2V5a2 2 0 012-2h5.586a1 1 0 01.707.293l5.414 5.414a1 1 0 01.293.707V19a2 2 0 01-2 2z" />
          </svg>
          <p className="text-dark-500 dark:text-gray-400 font-semibold">{t('mortgage.comparison.noScenarios')}</p>
          <p className="text-sm text-light-500 dark:text-gray-500 mt-1">{t('mortgage.comparison.noScenariosHint')}</p>
          <button
            type="button"
            onClick={onManageScenarios}
            className="mt-4 px-4 py-2 text-sm font-bold text-primary-700 dark:text-primary-300 border border-primary-600/40 dark:border-primary-500/40 rounded-xl hover:border-primary-600/80 dark:hover:border-primary-500/80 transition-colors"
          >
            {t('mortgage.comparison.createFirstScenario')}
          </button>
        </div>
      ) : (
        <>
          {/* Scenario selector */}
          {scenarios.length > 1 && (
            <div className="flex items-center gap-3 flex-wrap">
              <span className="text-sm font-semibold text-dark-600 dark:text-gray-300">
                {t('mortgage.comparison.compareWith')}:
              </span>
              <div className="flex gap-2 flex-wrap">
                {scenarios.map((s) => (
                  <button
                    key={s.id}
                    type="button"
                    onClick={() => setSelectedScenarioId(s.id)}
                    className={[
                      'px-3 py-1.5 rounded-lg text-sm font-semibold transition-all',
                      selectedScenarioId === s.id
                        ? 'bg-primary-600 text-white'
                        : 'bg-white/40 dark:bg-dark-800/50 text-dark-700 dark:text-gray-300 border border-primary-600/30 dark:border-primary-500/20 hover:border-primary-600/60 dark:hover:border-primary-500/40',
                    ].join(' ')}
                  >
                    {s.name}
                  </button>
                ))}
              </div>
            </div>
          )}

          {/* Column headers */}
          {comparison && (
            <div className="px-3 md:px-4 grid grid-cols-[56px_96px_1fr_1fr_minmax(80px,auto)] gap-x-3 md:gap-x-4 items-center">
              <div />
              <div />
              <div className="text-xs font-bold uppercase tracking-wider text-dark-500 dark:text-gray-400">
                {t('mortgage.comparison.mainScenario')}
              </div>
              <div className="text-xs font-bold uppercase tracking-wider text-dark-500 dark:text-gray-400">
                {comparison.altScenarioName}
              </div>
              <div className="text-xs font-bold uppercase tracking-wider text-dark-500 dark:text-gray-400 text-right">
                {t('mortgage.comparison.saving')}
              </div>
            </div>
          )}

          {error && <ErrorAlert message={error} />}

          {/* Timeline */}
          {comparison && (
            <div className="space-y-1.5">
              {olderPastItems.length > 0 && (
                <div className="space-y-1.5">
                  <div className="flex flex-col sm:flex-row gap-2">
                    {nextPastChunkCount > 0 && (
                      <button
                        type="button"
                        onClick={() => setRevealedPastCount((v) => Math.min(v + REVEAL_STEP, olderPastItems.length))}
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
                  {visibleOlderPastItems.map((item, idx) => renderItem(item, `older-past-${idx}`))}
                </div>
              )}

              {recentPastItems.map((item, idx) => renderItem(item, `recent-${idx}`))}
              {upcomingFutureItems.map((item, idx) => renderItem(item, `future-${idx}`))}

              {distantFutureItems.length > 0 && (
                <div className="space-y-1.5">
                  {visibleDistantFutureItems.map((item, idx) => renderItem(item, `distant-future-${idx}`))}
                  <div className="flex flex-col sm:flex-row gap-2">
                    {nextFutureChunkCount > 0 && (
                      <button
                        type="button"
                        onClick={() => setRevealedFutureCount((v) => Math.min(v + REVEAL_STEP, distantFutureItems.length))}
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
          )}
        </>
      )}
    </div>
  );
}
