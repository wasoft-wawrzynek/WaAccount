import { useCallback, useEffect, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { getScenarios, deleteScenario } from '../../../api/mortgage/endpoints';
import type { MortgageScenario } from '../../../api/mortgage/models';
import type { ApiError } from '../../../api';
import { LoadingSpinner, ErrorAlert, BackButton } from '../shared/components/EditorCommon';
import { ScenarioEditorView } from './ScenarioEditorView';

interface Props {
  mortgageId: number;
  onBack: () => void;
}

type ViewMode = 'list' | 'create' | 'edit';

export function ScenarioSettingsView({ mortgageId, onBack }: Props) {
  const { t } = useTranslation();
  const tRef = useRef(t);
  tRef.current = t;

  const [scenarios, setScenarios] = useState<MortgageScenario[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [mode, setMode] = useState<ViewMode>('list');
  const [editingScenario, setEditingScenario] = useState<MortgageScenario | null>(null);

  const load = useCallback(async () => {
    try {
      setLoading(true);
      setError('');
      const data = await getScenarios(mortgageId);
      setScenarios(data);
    } catch (err) {
      setError((err as ApiError).message || tRef.current('common.error'));
    } finally {
      setLoading(false);
    }
  }, [mortgageId]);

  useEffect(() => {
    load();
  }, [load]);

  const handleDelete = async (scenario: MortgageScenario) => {
    if (!confirm(t('mortgage.scenario.settings.confirmDelete', { name: scenario.name }))) return;
    try {
      await deleteScenario(mortgageId, scenario.id);
      setScenarios((prev) => prev.filter((s) => s.id !== scenario.id));
    } catch (err) {
      setError((err as ApiError).message || tRef.current('common.error'));
    }
  };

  const handleSaved = () => {
    setMode('list');
    setEditingScenario(null);
    load();
  };

  if (mode === 'create' || mode === 'edit') {
    return (
      <ScenarioEditorView
        mortgageId={mortgageId}
        scenario={editingScenario}
        onBack={() => { setMode('list'); setEditingScenario(null); }}
        onSaved={handleSaved}
      />
    );
  }

  const actionBtnClass =
    'flex items-center gap-2 px-3 py-2 text-sm font-bold bg-white/40 dark:bg-dark-800/50 border border-primary-600/30 dark:border-primary-500/20 hover:border-primary-600/60 dark:hover:border-primary-500/40 rounded-xl transition-all text-dark-700 dark:text-gray-300';

  return (
    <div className="space-y-6">
      <div className="flex items-center gap-4 flex-wrap">
        <BackButton onClick={onBack} />
        <h2 className="text-2xl font-black text-dark-900 dark:text-primary-400">
          {t('mortgage.scenario.settings.title')}
        </h2>
        <div className="flex-1" />
        <button
          type="button"
          onClick={() => { setEditingScenario(null); setMode('create'); }}
          className={actionBtnClass}
        >
          <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 6v6m0 0v6m0-6h6m-6 0H6" />
          </svg>
          {t('mortgage.scenario.settings.addButton')}
        </button>
      </div>

      {error && <ErrorAlert message={error} />}

      {loading ? (
        <LoadingSpinner />
      ) : scenarios.length === 0 ? (
        <div className="p-8 text-center">
          <p className="text-dark-500 dark:text-gray-400 font-semibold">
            {t('mortgage.scenario.settings.empty')}
          </p>
          <p className="text-sm text-light-500 dark:text-gray-500 mt-1">
            {t('mortgage.scenario.settings.emptyHint')}
          </p>
        </div>
      ) : (
        <div className="space-y-2">
          {scenarios.map((scenario) => (
            <div
              key={scenario.id}
              className="flex items-center gap-4 px-4 py-3 bg-white/35 dark:bg-dark-900/15 rounded-2xl"
            >
              <div className="flex-1 min-w-0">
                <p className="font-bold text-dark-800 dark:text-gray-100 truncate">{scenario.name}</p>
                <p className="text-xs text-dark-400 dark:text-gray-500 mt-0.5">
                  {t('mortgage.scenario.settings.trancheCount', { count: scenario.trancheIds.length })}
                  {' · '}
                  {t('mortgage.scenario.settings.overpaymentCount', { count: scenario.overpaymentIds.length })}
                </p>
              </div>
              <button
                type="button"
                onClick={() => { setEditingScenario(scenario); setMode('edit'); }}
                className="p-2 rounded-lg text-dark-500 dark:text-gray-400 hover:text-primary-600 dark:hover:text-primary-400 hover:bg-white/60 dark:hover:bg-dark-800/60 transition-all"
                title={t('mortgage.scenario.settings.editButton')}
              >
                <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M11 5H6a2 2 0 00-2 2v11a2 2 0 002 2h11a2 2 0 002-2v-5m-1.414-9.414a2 2 0 112.828 2.828L11.828 15H9v-2.828l8.586-8.586z" />
                </svg>
              </button>
              <button
                type="button"
                onClick={() => handleDelete(scenario)}
                className="p-2 rounded-lg text-dark-500 dark:text-gray-400 hover:text-red-600 dark:hover:text-red-400 hover:bg-white/60 dark:hover:bg-dark-800/60 transition-all"
                title={t('mortgage.scenario.settings.deleteButton')}
              >
                <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M19 7l-.867 12.142A2 2 0 0116.138 21H7.862a2 2 0 01-1.995-1.858L5 7m5 4v6m4-6v6m1-10V4a1 1 0 00-1-1h-4a1 1 0 00-1 1v3M4 7h16" />
                </svg>
              </button>
            </div>
          ))}
        </div>
      )}
    </div>
  );
}
