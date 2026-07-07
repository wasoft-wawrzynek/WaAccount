import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import type { Disbursement, Overpayment, ScenarioSummary, CreateScenarioRequest, UpdateScenarioRequest } from '../../../../../../api/mortgage/models';
import type { ApiError } from '../../../../../../api';
import { BackButton, ErrorAlert } from '../../../../shared/components/EditorCommon';
import { formatCurrency, formatDate } from '../../../../shared/helpers';

interface Props {
  mortgageId: number;
  scenario: ScenarioSummary | null;
  disbursements: Disbursement[];
  overpayments: Overpayment[];
  saving: boolean;
  onBack: () => void;
  onSave: (request: CreateScenarioRequest | UpdateScenarioRequest) => Promise<void>;
}

export function ScenarioEditorView({ scenario, disbursements, overpayments, saving, onBack, onSave }: Props) {
  const { t } = useTranslation();
  const [name, setName] = useState(scenario?.name ?? '');
  const [selectedDisbursementIds, setSelectedDisbursementIds] = useState<Set<number>>(
    new Set(scenario?.disbursementIds ?? [])
  );
  const [selectedOverpaymentIds, setSelectedOverpaymentIds] = useState<Set<number>>(
    new Set(scenario?.overpaymentIds ?? [])
  );
  const [error, setError] = useState('');

  const activeDisbursements = disbursements.filter((d) => d.disbursementDate !== null);

  const toggleDisbursement = (id: number) => {
    setSelectedDisbursementIds((prev) => {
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

  const handleSave = async () => {
    if (!name.trim()) {
      setError(t('mortgage.scenarios.editor.nameRequired'));
      return;
    }
    if (selectedDisbursementIds.size === 0) {
      setError(t('mortgage.scenarios.editor.disbursementRequired'));
      return;
    }

    setError('');
    try {
      await onSave({
        name: name.trim(),
        disbursementIds: Array.from(selectedDisbursementIds),
        overpaymentIds: Array.from(selectedOverpaymentIds),
      });
    } catch (err) {
      setError((err as ApiError).message || t('common.error'));
    }
  };

  const isEdit = scenario !== null;

  const checkboxClass = 'h-4 w-4 rounded border-primary-600/30 dark:border-primary-500/30 text-primary-600 dark:text-primary-400 focus:ring-primary-500';

  return (
    <div className="space-y-6">
      <div className="flex items-center gap-4">
        <BackButton onClick={onBack} />
        <h2 className="text-xl font-black text-dark-900 dark:text-primary-400">
          {isEdit ? t('mortgage.scenarios.editor.titleEdit') : t('mortgage.scenarios.editor.titleCreate')}
        </h2>
      </div>

      {/* Name field */}
      <div className="space-y-2">
        <label className="block text-sm font-semibold text-dark-700 dark:text-gray-300">
          {t('mortgage.scenarios.editor.nameLabel')}
        </label>
        <input
          type="text"
          value={name}
          onChange={(e) => setName(e.target.value)}
          className="w-full max-w-sm px-3 py-2 rounded-xl border border-primary-600/30 dark:border-primary-500/30 bg-white/60 dark:bg-dark-800/60 text-dark-900 dark:text-white text-sm focus:outline-none focus:ring-2 focus:ring-primary-500/50"
          placeholder={t('mortgage.scenarios.editor.namePlaceholder')}
        />
      </div>

      {/* Disbursements selection */}
      <div className="space-y-2">
        <div className="text-sm font-semibold text-dark-700 dark:text-gray-300">
          {t('mortgage.scenarios.editor.disbursementsLabel')}
        </div>
        <p className="text-xs text-dark-500 dark:text-gray-400">{t('mortgage.scenarios.editor.disbursementsHint')}</p>
        {activeDisbursements.length === 0 ? (
          <p className="text-sm text-dark-400 dark:text-gray-500 italic">{t('mortgage.scenarios.editor.noDisbursements')}</p>
        ) : (
          <div className="space-y-1.5">
            {activeDisbursements.map((d) => (
              <label
                key={d.id}
                className="flex items-center gap-3 px-3 py-2 rounded-xl bg-sky-50/40 dark:bg-sky-900/10 cursor-pointer hover:bg-sky-50/70 dark:hover:bg-sky-900/15 transition-colors"
              >
                <input
                  type="checkbox"
                  checked={selectedDisbursementIds.has(d.id)}
                  onChange={() => toggleDisbursement(d.id)}
                  className={checkboxClass}
                />
                <span className="text-sm text-dark-700 dark:text-gray-300">
                  {formatCurrency(d.amount)}
                  {d.disbursementDate && (
                    <span className="ml-2 text-dark-400 dark:text-gray-500">{formatDate(d.disbursementDate)}</span>
                  )}
                </span>
              </label>
            ))}
          </div>
        )}
      </div>

      {/* Overpayments selection */}
      <div className="space-y-2">
        <div className="text-sm font-semibold text-dark-700 dark:text-gray-300">
          {t('mortgage.scenarios.editor.overpaymentsLabel')}
        </div>
        <p className="text-xs text-dark-500 dark:text-gray-400">{t('mortgage.scenarios.editor.overpaymentsHint')}</p>
        {overpayments.length === 0 ? (
          <p className="text-sm text-dark-400 dark:text-gray-500 italic">{t('mortgage.scenarios.editor.noOverpayments')}</p>
        ) : (
          <div className="space-y-1.5">
            {overpayments.map((o) => (
              <label
                key={o.id}
                className="flex items-center gap-3 px-3 py-2 rounded-xl bg-emerald-50/40 dark:bg-emerald-900/10 cursor-pointer hover:bg-emerald-50/70 dark:hover:bg-emerald-900/15 transition-colors"
              >
                <input
                  type="checkbox"
                  checked={selectedOverpaymentIds.has(o.id)}
                  onChange={() => toggleOverpayment(o.id)}
                  className={checkboxClass}
                />
                <span className="text-sm text-dark-700 dark:text-gray-300">
                  {formatCurrency(o.amount)}
                  <span className="ml-2 text-dark-400 dark:text-gray-500">{formatDate(o.paymentDate)}</span>
                </span>
              </label>
            ))}
          </div>
        )}
      </div>

      <ErrorAlert message={error} />

      <div className="flex gap-3">
        <button
          type="button"
          onClick={handleSave}
          disabled={saving}
          className="px-4 py-2 rounded-xl bg-primary-600 hover:bg-primary-700 disabled:opacity-50 text-white text-sm font-bold transition-colors"
        >
          {saving ? t('common.saving') : t('common.save')}
        </button>
        <button
          type="button"
          onClick={onBack}
          disabled={saving}
          className="px-4 py-2 rounded-xl border border-primary-600/30 dark:border-primary-500/30 text-dark-700 dark:text-gray-300 text-sm font-semibold hover:border-primary-600/60 dark:hover:border-primary-500/60 transition-colors"
        >
          {t('common.cancel')}
        </button>
      </div>
    </div>
  );
}
