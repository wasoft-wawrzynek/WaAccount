import { useCallback, useEffect, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { getMortgageTimeline } from '../../../../../api/mortgage/endpoints';
import type { MortgageTimeline } from '../../../../../api/mortgage/models';
import type { ApiError } from '../../../../../api';
import { LoadingSpinner, ErrorAlert } from '../../../shared/components/EditorCommon';
import { TimelineCarousel } from './TimelineCarousel';
import { TimelineList } from './TimelineList';

interface Props {
  mortgageId: number;
}

export function TimelineView({ mortgageId }: Props) {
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

  const pendingCount = timeline.pendingDisbursements.length;

  return (
    <div className="space-y-6">
      {pendingCount > 0 && (
        <div className="px-4 py-3 bg-amber-50/50 dark:bg-amber-900/10 rounded-2xl flex items-center gap-3">
          <svg className="w-5 h-5 text-amber-500 dark:text-amber-400 flex-shrink-0" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 9v2m0 4h.01m-6.938 4h13.856c1.54 0 2.502-1.667 1.732-3L13.732 4c-.77-1.333-2.694-1.333-3.464 0L3.34 16c-.77 1.333.192 3 1.732 3z" />
          </svg>
          <p className="text-sm text-amber-700 dark:text-amber-300">
            {t('mortgage.timeline.warnings.pendingTranches', { count: pendingCount })}
          </p>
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
        <>
          <div className="md:hidden">
            <TimelineCarousel events={timeline.events} />
          </div>
          <div className="hidden md:block">
            <TimelineList events={timeline.events} />
          </div>
        </>
      )}
    </div>
  );
}
