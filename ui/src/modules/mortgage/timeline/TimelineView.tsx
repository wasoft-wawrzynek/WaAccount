import { useCallback, useEffect, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { getMortgageTimeline } from '../../../api/mortgage/endpoints';
import type { MortgageTimeline } from '../../../api/mortgage/models';
import type { ApiError } from '../../../api';
import { LoadingSpinner, ErrorAlert, BackButton } from '../shared/components/EditorCommon';
import { StatsPanel } from './StatsPanel';
import { TimelineList } from './TimelineList';

interface Props {
  mortgageId: number;
  onBack: () => void;
  onAddRateChange: () => void;
  onAddOverpayment: () => void;
  onRecordDisbursement: () => void;
  onOpenComparison: () => void;
  onOpenProjection: () => void;
}

export function TimelineView({
  mortgageId,
  onBack,
  onAddRateChange,
  onAddOverpayment,
  onRecordDisbursement,
  onOpenComparison,
  onOpenProjection,
}: Props) {
  const { t } = useTranslation();
  const tRef = useRef(t);
  tRef.current = t;
  const [timeline, setTimeline] = useState<MortgageTimeline | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const loadTimeline = useCallback(async () => {
    try {
      setLoading(true);
      setError('');
      const timelineData = await getMortgageTimeline(mortgageId);
      setTimeline(timelineData);
    } catch (err) {
      setError((err as ApiError).message || tRef.current('common.error'));
    } finally {
      setLoading(false);
    }
  }, [mortgageId]);

  useEffect(() => {
    loadTimeline();
  }, [loadTimeline]);

  if (loading) return <LoadingSpinner />;
  if (error) return <ErrorAlert message={error} />;
  if (!timeline) return null;

  const hasDisbursements =
    timeline.pendingDisbursements.length > 0 || timeline.events.some((e) => e.type === 'disbursement');
  const pendingCount = timeline.pendingDisbursements.length;

  const actionBtnClass =
    'flex items-center gap-2 px-3 py-2 text-sm font-bold bg-white/40 dark:bg-dark-800/50 border border-primary-600/30 dark:border-primary-500/20 hover:border-primary-600/60 dark:hover:border-primary-500/40 rounded-xl transition-all text-dark-700 dark:text-gray-300';

  return (
    <div className="space-y-6">
      {/* Header */}
      <div className="space-y-3">
        <div className="flex items-center gap-3">
          <BackButton onClick={onBack} />
          <h2 className="text-xl sm:text-2xl font-black text-dark-900 dark:text-primary-400 min-w-0 truncate">{timeline.name}</h2>
        </div>
        <div className="flex flex-wrap items-center gap-2">
          {hasDisbursements && (
            <button type="button" onClick={onRecordDisbursement} className={actionBtnClass}>
              <svg className="w-4 h-4 flex-shrink-0" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M8 7h12m0 0l-4-4m4 4l-4 4m0 6H4m0 0l4 4m-4-4l4-4" />
              </svg>
              <span className="whitespace-nowrap">{t('mortgage.timeline.navigation.disbursements')}</span>
              {pendingCount > 0 && (
                <span className="inline-flex items-center justify-center w-5 h-5 text-xs font-black rounded-full bg-amber-400 text-black flex-shrink-0">
                  {pendingCount}
                </span>
              )}
            </button>
          )}
          <button type="button" onClick={onAddRateChange} className={actionBtnClass}>
            <svg className="w-4 h-4 flex-shrink-0" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M9 19v-6a2 2 0 00-2-2H5a2 2 0 00-2 2v6a2 2 0 002 2h2a2 2 0 002-2zm0 0V9a2 2 0 012-2h2a2 2 0 012 2v10m-6 0a2 2 0 002 2h2a2 2 0 002-2m0 0V5a2 2 0 012-2h2a2 2 0 012 2v14a2 2 0 01-2 2h-2a2 2 0 01-2-2z" />
            </svg>
            <span className="whitespace-nowrap">{t('mortgage.timeline.navigation.rates')}</span>
          </button>
          <button type="button" onClick={onAddOverpayment} className={actionBtnClass}>
            <svg className="w-4 h-4 flex-shrink-0" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 6v6m0 0v6m0-6h6m-6 0H6" />
            </svg>
            <span className="whitespace-nowrap">{t('mortgage.timeline.navigation.overpayments')}</span>
          </button>
          <button type="button" onClick={onOpenComparison} className={actionBtnClass}>
            <svg className="w-4 h-4 flex-shrink-0" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M9 19v-6a2 2 0 00-2-2H5a2 2 0 00-2 2v6a2 2 0 002 2h2a2 2 0 002-2zm0 0V9a2 2 0 012-2h2a2 2 0 012 2v10m-6 0a2 2 0 002 2h2a2 2 0 002-2m0 0V5a2 2 0 012-2h2a2 2 0 012 2v14a2 2 0 01-2 2h-2a2 2 0 01-2-2z" />
            </svg>
            <span className="whitespace-nowrap">{t('mortgage.timeline.navigation.comparison')}</span>
          </button>
          <button type="button" onClick={onOpenProjection} className={actionBtnClass}>
            <svg className="w-4 h-4 flex-shrink-0" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M13 7h8m0 0v8m0-8l-8 8-4-4-6 6" />
            </svg>
            <span className="whitespace-nowrap">{t('mortgage.timeline.navigation.projection')}</span>
          </button>
        </div>
      </div>
      {pendingCount > 0 && (
        <div className="px-4 py-3 bg-amber-50/50 dark:bg-amber-900/10 rounded-2xl flex items-center gap-3">
          <svg className="w-5 h-5 text-amber-500 dark:text-amber-400 flex-shrink-0" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 9v2m0 4h.01m-6.938 4h13.856c1.54 0 2.502-1.667 1.732-3L13.732 4c-.77-1.333-2.694-1.333-3.464 0L3.34 16c-.77 1.333.192 3 1.732 3z" />
          </svg>
          <p className="text-sm text-amber-700 dark:text-amber-300">
            {t('mortgage.timeline.warnings.pendingTranches', { count: pendingCount })}
          </p>
          <button
            type="button"
            onClick={onRecordDisbursement}
            className="ml-auto text-sm font-bold text-amber-700 dark:text-amber-300 hover:text-amber-800 dark:hover:text-amber-200 underline underline-offset-2 transition-colors whitespace-nowrap"
          >
            {t('mortgage.timeline.warnings.recordNow')}
          </button>
        </div>
      )}

      <StatsPanel mortgageId={mortgageId} />

      {timeline.events.length === 0 ? (
        <div className="p-8 text-center">
          <svg className="w-12 h-12 mx-auto mb-3 text-light-400 dark:text-gray-600" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={1.5} d="M9 5H7a2 2 0 00-2 2v12a2 2 0 002 2h10a2 2 0 002-2V7a2 2 0 00-2-2h-2M9 5a2 2 0 002 2h2a2 2 0 002-2M9 5a2 2 0 012-2h2a2 2 0 012 2" />
          </svg>
          <p className="text-dark-500 dark:text-gray-400 font-semibold">{t('mortgage.timeline.noEventsYet')}</p>
          <p className="text-sm text-light-500 dark:text-gray-500 mt-1">{t('mortgage.timeline.noEventsHint')}</p>
        </div>
      ) : (
        <TimelineList events={timeline.events} />
      )}
    </div>
  );
}
