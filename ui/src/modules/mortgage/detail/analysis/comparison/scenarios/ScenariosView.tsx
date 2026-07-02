import { useCallback, useEffect, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import {
  getScenarios,
  getDisbursements,
  getOverpayments,
  createScenario,
  updateScenario,
  deleteScenario,
} from '../../../../../../api/mortgage/endpoints';
import type { Disbursement, Overpayment, ScenarioSummary, CreateScenarioRequest, UpdateScenarioRequest } from '../../../../../../api/mortgage/models';
import type { ApiError } from '../../../../../../api';
import { BackButton, ErrorAlert, LoadingSpinner } from '../../../../shared/components/EditorCommon';
import { ScenarioEditorView } from './ScenarioEditorView';
import { formatCurrency } from '../../../../shared/helpers';

interface Props {
  mortgageId: number;
  onBack: () => void;
}

type SubView = 'list' | 'create' | 'edit';

export function ScenariosView({ mortgageId, onBack }: Props) {
  const { t } = useTranslation();
  const tRef = useRef(t);
  tRef.current = t;

  const [scenarios, setScenarios] = useState<ScenarioSummary[]>([]);
  const [disbursements, setDisbursements] = useState<Disbursement[]>([]);
  const [overpayments, setOverpayments] = useState<Overpayment[]>([]);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');
  const [subView, setSubView] = useState<SubView>('list');
  const [editingScenario, setEditingScenario] = useState<ScenarioSummary | null>(null);

  const loadData = useCallback(async () => {
    try {
      setLoading(true);
      setError('');
      const [scenariosData, disbursementsData, overpaymentsData] = await Promise.all([
        getScenarios(mortgageId),
        getDisbursements(mortgageId),
        getOverpayments(mortgageId),
      ]);
      setScenarios(scenariosData);
      setDisbursements(disbursementsData);
      setOverpayments(overpaymentsData);
    } catch (err) {
      setError((err as ApiError).message || tRef.current('common.error'));
    } finally {
      setLoading(false);
    }
  }, [mortgageId]);

  useEffect(() => {
    loadData();
  }, [loadData]);

  const handleCreate = () => {
    setEditingScenario(null);
    setSubView('create');
  };

  const handleEdit = (scenario: ScenarioSummary) => {
    setEditingScenario(scenario);
    setSubView('edit');
  };

  const handleDelete = async (scenario: ScenarioSummary) => {
    if (!window.confirm(tRef.current('mortgage.scenarios.list.deleteConfirm', { name: scenario.name }))) {
      return;
    }
    try {
      setSaving(true);
      setError('');
      await deleteScenario(mortgageId, scenario.id);
      await loadData();
    } catch (err) {
      setError((err as ApiError).message || tRef.current('common.error'));
    } finally {
      setSaving(false);
    }
  };

  const handleSaveCreate = async (request: CreateScenarioRequest | UpdateScenarioRequest) => {
    setSaving(true);
    setError('');
    try {
      await createScenario(mortgageId, request as CreateScenarioRequest);
    } finally {
      setSaving(false);
    }
    await loadData();
    setSubView('list');
  };

  const handleSaveEdit = async (request: CreateScenarioRequest | UpdateScenarioRequest) => {
    if (!editingScenario) return;
    setSaving(true);
    setError('');
    try {
      await updateScenario(mortgageId, editingScenario.id, request as UpdateScenarioRequest);
    } finally {
      setSaving(false);
    }
    await loadData();
    setSubView('list');
  };

  if (loading) return <LoadingSpinner />;

  if (subView === 'create' || subView === 'edit') {
    return (
      <ScenarioEditorView
        mortgageId={mortgageId}
        scenario={editingScenario}
        disbursements={disbursements}
        overpayments={overpayments}
        saving={saving}
        onBack={() => setSubView('list')}
        onSave={subView === 'create' ? handleSaveCreate : handleSaveEdit}
      />
    );
  }

  return (
    <div className="space-y-6">
      <div className="flex items-center gap-3 sm:gap-4 flex-wrap">
        <BackButton onClick={onBack} />
        <h2 className="text-xl font-black text-dark-900 dark:text-primary-400">
          {t('mortgage.scenarios.list.title')}
        </h2>
        <div className="flex-1" />
        <button
          type="button"
          onClick={handleCreate}
          className="flex items-center gap-2 px-3 py-2 text-sm font-bold bg-primary-600 hover:bg-primary-700 text-white rounded-xl transition-colors"
        >
          <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M12 4v16m8-8H4" />
          </svg>
          {t('mortgage.scenarios.list.addButton')}
        </button>
      </div>

      <ErrorAlert message={error} />

      {scenarios.length === 0 ? (
        <div className="p-8 text-center">
          <svg className="w-12 h-12 mx-auto mb-3 text-light-400 dark:text-gray-600" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={1.5} d="M9 17v-2m3 2v-4m3 4v-6m2 10H7a2 2 0 01-2-2V5a2 2 0 012-2h5.586a1 1 0 01.707.293l5.414 5.414a1 1 0 01.293.707V19a2 2 0 01-2 2z" />
          </svg>
          <p className="text-dark-500 dark:text-gray-400 font-semibold">{t('mortgage.scenarios.list.empty')}</p>
          <p className="text-sm text-light-500 dark:text-gray-500 mt-1">{t('mortgage.scenarios.list.emptyHint')}</p>
        </div>
      ) : (
        <div className="space-y-2">
          {scenarios.map((s) => {
            const disbCount = s.disbursementIds.length;
            const ovpCount = s.overpaymentIds.length;
            const totalDisbAmount = disbursements
              .filter((d) => s.disbursementIds.includes(d.id))
              .reduce((sum, d) => sum + d.amount, 0);

            return (
              <div
                key={s.id}
                className="px-4 py-3 rounded-2xl bg-white/40 dark:bg-dark-800/40 border border-primary-600/15 dark:border-primary-500/15 flex items-center gap-2 sm:gap-4"
              >
                <div className="flex-1 min-w-0">
                  <div className="font-bold text-dark-900 dark:text-white">{s.name}</div>
                  <div className="text-xs text-dark-500 dark:text-gray-400 mt-0.5">
                    {t('mortgage.scenarios.list.disbursements', { count: disbCount })}
                    {totalDisbAmount > 0 && ` (${formatCurrency(totalDisbAmount)})`}
                    {' · '}
                    {t('mortgage.scenarios.list.overpayments', { count: ovpCount })}
                  </div>
                </div>
                <button
                  type="button"
                  onClick={() => handleEdit(s)}
                  className="h-9 w-9 inline-flex items-center justify-center rounded-xl text-dark-500 dark:text-gray-400 hover:bg-primary-100/50 dark:hover:bg-primary-900/20 transition-colors"
                  aria-label={t('common.edit')}
                >
                  <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                    <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M11 5H6a2 2 0 00-2 2v11a2 2 0 002 2h11a2 2 0 002-2v-5m-1.414-9.414a2 2 0 112.828 2.828L11.828 15H9v-2.828l8.586-8.586z" />
                  </svg>
                </button>
                <button
                  type="button"
                  onClick={() => handleDelete(s)}
                  disabled={saving}
                  className="h-9 w-9 inline-flex items-center justify-center rounded-xl text-red-500 hover:bg-red-100/50 dark:hover:bg-red-500/10 disabled:opacity-50 transition-colors"
                  aria-label={t('common.delete')}
                >
                  <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                    <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M19 7l-.867 12.142A2 2 0 0116.138 21H7.862a2 2 0 01-1.995-1.858L5 7m5 4v6m4-6v6m1-10V4a1 1 0 00-1-1h-4a1 1 0 00-1 1v3M4 7h16" />
                  </svg>
                </button>
              </div>
            );
          })}
        </div>
      )}
    </div>
  );
}
