import { useTranslation } from 'react-i18next';
import type { ScenarioComparison, ScenarioSummary } from '../../../api/mortgage/models';
import { BackButton } from '../shared/components/EditorCommon';
import { AppButton } from '../../../components/ui/AppButton';

interface Props {
  comparison: ScenarioComparison | null;
  scenarios: ScenarioSummary[];
  selectedScenarioId: number | null;
  onBack: () => void;
  onManageScenarios: () => void;
  onSelectScenario: (id: number) => void;
}

export function ComparisonScenarioHeader({
  comparison,
  scenarios,
  selectedScenarioId,
  onBack,
  onManageScenarios,
  onSelectScenario,
}: Props) {
  const { t } = useTranslation();

  return (
    <>
      <div className="flex items-center gap-4 flex-wrap">
        <BackButton onClick={onBack} />
        <h2 className="text-2xl font-black text-dark-900 dark:text-primary-400">
          {comparison?.mortgageName ?? t('mortgage.comparison.title')}
        </h2>
        <div className="flex-1" />
        <AppButton variant="ghost" size="md" onClick={onManageScenarios}>
          <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M10.325 4.317c.426-1.756 2.924-1.756 3.35 0a1.724 1.724 0 002.573 1.066c1.543-.94 3.31.826 2.37 2.37a1.724 1.724 0 001.065 2.572c1.756.426 1.756 2.924 0 3.35a1.724 1.724 0 00-1.066 2.573c.94 1.543-.826 3.31-2.37 2.37a1.724 1.724 0 00-2.572 1.065c-.426 1.756-2.924 1.756-3.35 0a1.724 1.724 0 00-2.573-1.066c-1.543.94-3.31-.826-2.37-2.37a1.724 1.724 0 00-1.065-2.572c-1.756-.426-1.756-2.924 0-3.35a1.724 1.724 0 001.066-2.573c-.94-1.543.826-3.31 2.37-2.37.996.608 2.296.07 2.572-1.065z" />
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M15 12a3 3 0 11-6 0 3 3 0 016 0z" />
          </svg>
          {t('mortgage.comparison.manageScenarios')}
        </AppButton>
      </div>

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
                onClick={() => onSelectScenario(s.id)}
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

      {comparison && (
        <div className="px-3 md:px-4 flex items-center gap-4 text-xs">
          <span className="flex items-center gap-1.5">
            <span className="w-2 h-2 rounded-full bg-dark-800 dark:bg-white" />
            <span className="font-semibold text-dark-800 dark:text-white">{t('mortgage.comparison.mainScenario')}</span>
          </span>
          <span className="flex items-center gap-1.5">
            <span className="w-2 h-2 rounded-full bg-dark-400 dark:bg-gray-500" />
            <span className="font-semibold text-dark-500 dark:text-gray-400">{comparison.altScenarioName}</span>
          </span>
        </div>
      )}
    </>
  );
}
