import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { getScenarioComparison, getScenarios } from '../../../api/mortgage/endpoints';
import type { ScenarioComparison, ScenarioSummary, ComparisonEvent, ComparisonRow } from '../../../api/mortgage/models';
import type { ApiError } from '../../../api';
import { LoadingSpinner, ErrorAlert } from '../shared/components/EditorCommon';
import { AppButton } from '../../../components/ui/AppButton';
import { ShowMoreButton, ShowLessButton } from '../../../components/ui/ShowMoreLessButtons';
import { ComparisonInstallmentRow } from './ComparisonInstallmentRow';
import { ComparisonEventRow } from './ComparisonEventRow';
import { ComparisonScenarioHeader } from './ComparisonScenarioHeader';
import { ComparisonSummaryCard } from './ComparisonSummaryCard';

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
  const [expandedInstallment, setExpandedInstallment] = useState<number | null>(null);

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

  useEffect(() => { loadScenarios(); }, [loadScenarios]);
  useEffect(() => {
    if (selectedScenarioId !== null) loadComparison(selectedScenarioId);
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

  const buildTimeline = (): TimelineItem[] => {
    if (!comparison) return [];
    const items: TimelineItem[] = [];
    const events = [...comparison.events].sort((a, b) => a.date.localeCompare(b.date));
    let evtIdx = 0;
    for (const row of comparison.rows) {
      while (evtIdx < events.length && events[evtIdx].date < row.date) {
        items.push({ kind: 'event', event: events[evtIdx++] });
      }
      items.push({ kind: 'row', row });
    }
    while (evtIdx < events.length) items.push({ kind: 'event', event: events[evtIdx++] });
    return items;
  };

  const today = getToday();
  const timeline = buildTimeline();
  const pastItems = timeline.filter((item) => new Date(item.kind === 'row' ? item.row.date : item.event.date) < today);
  const futureItems = timeline.filter((item) => new Date(item.kind === 'row' ? item.row.date : item.event.date) >= today);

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
    if (item.kind === 'event') return <ComparisonEventRow key={key} event={item.event} />;
    const num = item.row.installmentNumber;
    return (
      <ComparisonInstallmentRow
        key={key}
        row={item.row}
        costDifferenceChange={costDifferenceChanges.get(num) ?? 0}
        isExpanded={expandedInstallment === num}
        onToggle={() => setExpandedInstallment((prev) => (prev === num ? null : num))}
      />
    );
  };

  return (
    <div className="space-y-6">
      <ComparisonScenarioHeader
        comparison={comparison}
        scenarios={scenarios}
        selectedScenarioId={selectedScenarioId}
        onBack={onBack}
        onManageScenarios={onManageScenarios}
        onSelectScenario={setSelectedScenarioId}
      />

      {scenarios.length === 0 ? (
        <div className="p-8 text-center">
          <svg className="w-12 h-12 mx-auto mb-3 text-light-400 dark:text-gray-600" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={1.5} d="M9 17v-2m3 2v-4m3 4v-6m2 10H7a2 2 0 01-2-2V5a2 2 0 012-2h5.586a1 1 0 01.707.293l5.414 5.414a1 1 0 01.293.707V19a2 2 0 01-2 2z" />
          </svg>
          <p className="text-dark-500 dark:text-gray-400 font-semibold">{t('mortgage.comparison.noScenarios')}</p>
          <p className="text-sm text-light-500 dark:text-gray-500 mt-1">{t('mortgage.comparison.noScenariosHint')}</p>
          <AppButton variant="ghost" size="md" className="mt-4" onClick={onManageScenarios}>
            {t('mortgage.comparison.createFirstScenario')}
          </AppButton>
        </div>
      ) : (
        <>
          {error && <ErrorAlert message={error} />}
          {comparison && (
            <>
            <div className="text-center">
              <h3 className="text-sm font-semibold uppercase tracking-wider text-dark-500 dark:text-gray-400">
                {t('mortgage.comparison.title')}
              </h3>
              <p className="text-xl md:text-2xl font-black mt-1">
                <span className="text-dark-800 dark:text-white">{t('mortgage.comparison.mainScenario')}</span>
                <span className="text-dark-400 dark:text-slate-500"> {t('mortgage.comparison.vs')} </span>
                <span className="text-dark-500 dark:text-gray-400">{comparison.altScenarioName}</span>
              </p>
            </div>
            <ComparisonSummaryCard comparison={comparison} />
            <h4 className="text-sm font-semibold text-center text-dark-500 dark:text-gray-400 uppercase tracking-wider">
              {t('mortgage.comparison.installments')}
            </h4>
            <div className="space-y-1.5">
              {olderPastItems.length > 0 && (
                <div className="space-y-1.5">
                  <div className="flex flex-col sm:flex-row gap-2">
                    {nextPastChunkCount > 0 && (
                      <ShowMoreButton
                        label={t('mortgage.timeline.showOlderPastEvents', { count: nextPastChunkCount })}
                        onClick={() => setRevealedPastCount((v) => Math.min(v + REVEAL_STEP, olderPastItems.length))}
                      />
                    )}
                    {revealedPastCount > 0 && (
                      <ShowLessButton
                        label={t('mortgage.timeline.showLess')}
                        onClick={() => setRevealedPastCount(0)}
                      />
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
                      <ShowMoreButton
                        label={t('mortgage.timeline.showMoreFutureEvents', { count: nextFutureChunkCount })}
                        onClick={() => setRevealedFutureCount((v) => Math.min(v + REVEAL_STEP, distantFutureItems.length))}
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
            </>
          )}
        </>
      )}
    </div>
  );
}
