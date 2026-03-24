import { useCallback, useEffect, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { getDisbursements, getOverpayments, createScenario, updateScenario } from '../../../api/mortgage/endpoints';
import type { MortgageScenario, Disbursement, Overpayment } from '../../../api/mortgage/models';
import type { ApiError } from '../../../api';
import { LoadingSpinner, ErrorAlert, BackButton, BusySpinnerIcon } from '../shared/components/EditorCommon';
import { inputClass, labelClass } from '../shared/styles';
import { formatCurrency, formatDate } from '../shared/helpers';

interface Props {
  mortgageId: number;
  scenario: MortgageScenario | null;
  onBack: () => void;
  onSaved: () => void;
}

export function ScenarioEditorView({ mortgageId, scenario, onBack, onSaved }: Props) {
  const { t } = useTranslation();
  const tRef = useRef(t);
  tRef.current = t;

  const [name, setName] = useState(scenario?.name ?? '');
  const [selectedTrancheIds, setSelectedTrancheIds] = useState<Set<number>>(
    new Set(scenario?.trancheIds ?? [])
  );
  const [selectedOverpaymentIds, setSelectedOverpaymentIds] = useState<Set<number>>(
    new Set(scenario?.overpaymentIds ?? [])
  );
  const [disbursements, setDisbursements] = useState<Disbursement[]>([]);
  const [overpayments, setOverpayments] = useState<Overpayment[]>([]);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');

  const load = useCallback(async () => {
    try {
      setLoading(true);
      setError('');
      const [d, o] = await Promise.all([
        getDisbursements(mortgageId),
        getOverpayments(mortgageId),
      ]);
      setDisbursements(d.filter((x) => x.disbursementDate !== null));
      setOverpayments(o);
    } catch (err) {
      setError((err as ApiError).message || tRef.current('common.error'));
    } finally {
      setLoading(false);
    }
  }, [mortgageId]);

  useEffect(() => {
    load();
  }, [load]);

  const toggleTranche = (id: number) => {
    setSelectedTrancheIds((prev) => {
      const next = new Set(prev);
      if (next.has(id)) {
        next.delete(id);
      } else {
        next.add(id);
      }
      return next;
    });
  };

  const toggleOverpayment = (id: number) => {
    setSelectedOverpaymentIds((prev) => {
      const next = new Set(prev);
      if (next.has(id)) {
        next.delete(id);
      } else {
        next.add(id);
      }
      return next;
    });
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!name.trim()) {
      setError(t('mortgage.scenario.editor.nameRequired'));
      return;
    }
    if (selectedTrancheIds.size === 0) {
      setError(t('mortgage.scenario.editor.trancheRequired'));
      return;
    }

    setSaving(true);
    setError('');
    try {
      const trancheIds = Array.from(selectedTrancheIds);
      const overpaymentIds = Array.from(selectedOverpaymentIds);

      if (scenario) {
        await updateScenario(mortgageId, scenario.id, { name: name.trim(), trancheIds, overpaymentIds });
      } else {
        await createScenario(mortgageId, { name: name.trim(), trancheIds, overpaymentIds });
      }
      onSaved();
    } catch (err) {
      setError((err as ApiError).message || tRef.current('common.error'));
    } finally {
      setSaving(false);
    }
  };

  if (loading) return <LoadingSpinner />;

  const checkboxClass =
    'h-4 w-4 rounded border-gray-300 dark:border-dark-600 text-primary-600 focus:ring-primary-500 cursor-pointer';

  const rowClass =
    'flex items-center gap-3 px-3 py-2.5 rounded-xl bg-white/30 dark:bg-dark-900/20 hover:bg-white/50 dark:hover:bg-dark-900/35 transition-colors cursor-pointer';

  return (
    <div className="space-y-6">
      <div className="flex items-center gap-4">
        <BackButton onClick={onBack} />
        <h2 className="text-2xl font-black text-dark-900 dark:text-primary-400">
          {scenario ? t('mortgage.scenario.editor.editTitle') : t('mortgage.scenario.editor.createTitle')}
        </h2>
      </div>

      {error && <ErrorAlert message={error} />}

      <form onSubmit={handleSubmit} className="space-y-6">
        <div>
          <label className={labelClass}>{t('mortgage.scenario.editor.nameLabel')}</label>
          <input
            type="text"
            value={name}
            onChange={(e) => setName(e.target.value)}
            className={inputClass}
            placeholder={t('mortgage.scenario.editor.namePlaceholder')}
          />
        </div>

        <div>
          <label className={labelClass}>{t('mortgage.scenario.editor.disbursementsLabel')}</label>
          <p className="text-sm text-dark-500 dark:text-gray-400 mb-3">
            {t('mortgage.scenario.editor.disbursementsHint')}
          </p>
          {disbursements.length === 0 ? (
            <p className="text-sm text-dark-400 dark:text-gray-500 italic">
              {t('mortgage.scenario.editor.noDisbursements')}
            </p>
          ) : (
            <div className="space-y-1.5">
              {disbursements.map((d) => (
                <label key={d.id} className={rowClass}>
                  <input
                    type="checkbox"
                    checked={selectedTrancheIds.has(d.id)}
                    onChange={() => toggleTranche(d.id)}
                    className={checkboxClass}
                  />
                  <span className="text-sm font-semibold text-dark-800 dark:text-gray-200">
                    {formatCurrency(d.amount)}
                  </span>
                  <span className="text-sm text-dark-500 dark:text-gray-400">
                    {d.disbursementDate ? formatDate(d.disbursementDate) : ''}
                  </span>
                </label>
              ))}
            </div>
          )}
        </div>

        <div>
          <label className={labelClass}>{t('mortgage.scenario.editor.overpaymentsLabel')}</label>
          <p className="text-sm text-dark-500 dark:text-gray-400 mb-3">
            {t('mortgage.scenario.editor.overpaymentsHint')}
          </p>
          {overpayments.length === 0 ? (
            <p className="text-sm text-dark-400 dark:text-gray-500 italic">
              {t('mortgage.scenario.editor.noOverpayments')}
            </p>
          ) : (
            <div className="space-y-1.5">
              {overpayments.map((o) => (
                <label key={o.id} className={rowClass}>
                  <input
                    type="checkbox"
                    checked={selectedOverpaymentIds.has(o.id)}
                    onChange={() => toggleOverpayment(o.id)}
                    className={checkboxClass}
                  />
                  <span className="text-sm font-semibold text-dark-800 dark:text-gray-200">
                    {formatCurrency(o.amount)}
                  </span>
                  <span className="text-sm text-dark-500 dark:text-gray-400">
                    {formatDate(o.paymentDate)}
                  </span>
                </label>
              ))}
            </div>
          )}
        </div>

        <div className="flex gap-3 pt-2">
          <button
            type="submit"
            disabled={saving}
            className="flex items-center gap-2 px-6 py-3 bg-primary-600 hover:bg-primary-700 disabled:opacity-60 text-white font-bold rounded-xl transition-all"
          >
            {saving && <BusySpinnerIcon />}
            {t('mortgage.scenario.editor.saveButton')}
          </button>
          <button
            type="button"
            onClick={onBack}
            className="px-6 py-3 bg-white/40 dark:bg-dark-800/50 border border-light-300 dark:border-dark-600 hover:border-light-400 dark:hover:border-dark-500 text-dark-700 dark:text-gray-300 font-bold rounded-xl transition-all"
          >
            {t('mortgage.shared.back')}
          </button>
        </div>
      </form>
    </div>
  );
}
