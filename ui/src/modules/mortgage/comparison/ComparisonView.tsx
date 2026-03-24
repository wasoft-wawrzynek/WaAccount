import { useCallback, useEffect, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { getScenarios, getComparisonTimeline } from '../../../api/mortgage/endpoints';
import type { MortgageScenario, ComparisonTimeline } from '../../../api/mortgage/models';
import type { ApiError } from '../../../api';
import { LoadingSpinner, ErrorAlert, BackButton } from '../shared/components/EditorCommon';
import { ComparisonList } from './ComparisonList';

interface Props {
  mortgageId: number;
  mortgageName: string;
  onBack: () => void;
  onManageScenarios: () => void;
}

export function ComparisonView({ mortgageId, mortgageName, onBack, onManageScenarios }: Props) {
  const { t } = useTranslation();
  const tRef = useRef(t);
  tRef.current = t;

  const [scenarios, setScenarios] = useState<MortgageScenario[]>([]);
  const [selectedScenarioId, setSelectedScenarioId] = useState<number | null>(null);
  const [comparison, setComparison] = useState<ComparisonTimeline | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const loadScenarios = useCallback(async () => {
    try {
      setLoading(true);
      setError('');
      const data = await getScenarios(mortgageId);
      setScenarios(data);
      if (data.length > 0) {
        setSelectedScenarioId(data[0].id);
      }
    } catch (err) {
      setError((err as ApiError).message || tRef.current('common.error'));
    } finally {
      setLoading(false);
    }
  }, [mortgageId]);

  const loadComparison = useCallback(async (scenarioId: number) => {
    try {
      setLoading(true);
      setError('');
      const data = await getComparisonTimeline(mortgageId, scenarioId);
      setComparison(data);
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

  const actionBtnClass =
    'flex items-center gap-2 px-3 py-2 text-sm font-bold bg-white/40 dark:bg-dark-800/50 border border-primary-600/30 dark:border-primary-500/20 hover:border-primary-600/60 dark:hover:border-primary-500/40 rounded-xl transition-all text-dark-700 dark:text-gray-300';

  return (
    <div className="space-y-6">
      <div className="flex items-center gap-4 flex-wrap">
        <BackButton onClick={onBack} />
        <h2 className="text-2xl font-black text-dark-900 dark:text-primary-400">{mortgageName}</h2>
        <div className="flex-1" />
        <button type="button" onClick={onManageScenarios} className={actionBtnClass}>
          <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M10.325 4.317c.426-1.756 2.924-1.756 3.35 0a1.724 1.724 0 002.573 1.066c1.543-.94 3.31.826 2.37 2.37a1.724 1.724 0 001.065 2.572c1.756.426 1.756 2.924 0 3.35a1.724 1.724 0 00-1.066 2.573c.94 1.543-.826 3.31-2.37 2.37a1.724 1.724 0 00-2.572 1.065c-.426 1.756-2.924 1.756-3.35 0a1.724 1.724 0 00-2.573-1.066c-1.543.94-3.31-.826-2.37-2.37a1.724 1.724 0 00-1.065-2.572c-1.756-.426-1.756-2.924 0-3.35a1.724 1.724 0 001.066-2.573c-.94-1.543.826-3.31 2.37-2.37.996.608 2.296.07 2.572-1.065z" />
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M15 12a3 3 0 11-6 0 3 3 0 016 0z" />
          </svg>
          {t('mortgage.comparison.manageScenarios')}
        </button>
      </div>

      {scenarios.length > 1 && (
        <div className="flex items-center gap-3 flex-wrap">
          <span className="text-sm font-bold text-dark-600 dark:text-gray-400">
            {t('mortgage.comparison.compareWith')}:
          </span>
          <div className="flex flex-wrap gap-2">
            {scenarios.map((s) => (
              <button
                key={s.id}
                type="button"
                onClick={() => setSelectedScenarioId(s.id)}
                className={[
                  'px-3 py-1.5 text-sm font-semibold rounded-xl border transition-all',
                  selectedScenarioId === s.id
                    ? 'bg-amber-100 dark:bg-amber-900/30 border-amber-400 dark:border-amber-600 text-amber-800 dark:text-amber-300'
                    : 'bg-white/30 dark:bg-dark-900/20 border-light-300 dark:border-dark-600 text-dark-600 dark:text-gray-400 hover:border-amber-400 dark:hover:border-amber-600',
                ].join(' ')}
              >
                {s.name}
              </button>
            ))}
          </div>
        </div>
      )}

      {loading ? (
        <LoadingSpinner />
      ) : error ? (
        <ErrorAlert message={error} />
      ) : scenarios.length === 0 ? (
        <div className="p-8 text-center">
          <p className="text-dark-500 dark:text-gray-400 font-semibold">
            {t('mortgage.comparison.noScenarios')}
          </p>
          <p className="text-sm text-light-500 dark:text-gray-500 mt-1">
            {t('mortgage.comparison.noScenariosHint')}
          </p>
          <button
            type="button"
            onClick={onManageScenarios}
            className="mt-4 px-4 py-2 text-sm font-bold text-primary-600 dark:text-primary-400 hover:underline"
          >
            {t('mortgage.comparison.manageScenarios')}
          </button>
        </div>
      ) : comparison ? (
        <>
          {scenarios.length === 1 && (
            <div className="flex items-center gap-3 px-4 py-2 bg-slate-50/40 dark:bg-slate-900/20 rounded-xl">
              <span className="text-sm text-dark-500 dark:text-gray-400">
                {t('mortgage.comparison.compareWith')}:
              </span>
              <span className="text-sm font-bold text-amber-700 dark:text-amber-300">
                {comparison.scenarioName}
              </span>
            </div>
          )}

          <div className="flex items-center gap-6 px-4 py-3 bg-white/30 dark:bg-dark-900/15 rounded-2xl text-sm flex-wrap">
            <div className="flex items-center gap-2">
              <span className="inline-block w-3 h-3 rounded-full bg-primary-500" />
              <span className="font-bold text-primary-700 dark:text-primary-300">{t('mortgage.comparison.main')}</span>
              <span className="text-dark-500 dark:text-gray-400">{t('mortgage.comparison.mainHint')}</span>
            </div>
            <div className="flex items-center gap-2">
              <span className="inline-block w-3 h-3 rounded-full bg-amber-500" />
              <span className="font-bold text-amber-700 dark:text-amber-300">{comparison.scenarioName}</span>
              <span className="text-dark-500 dark:text-gray-400">{t('mortgage.comparison.scenarioHint')}</span>
            </div>
          </div>

          {comparison.events.length === 0 ? (
            <div className="p-8 text-center">
              <p className="text-dark-500 dark:text-gray-400 font-semibold">
                {t('mortgage.comparison.noData')}
              </p>
            </div>
          ) : (
            <ComparisonList events={comparison.events} />
          )}
        </>
      ) : null}
    </div>
  );
}
