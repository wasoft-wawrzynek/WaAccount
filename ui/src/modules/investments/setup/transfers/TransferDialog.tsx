import { useState, useEffect } from 'react';
import { useTranslation } from 'react-i18next';
import { getAccounts, recordTransfer } from '../../../../api/investments/endpoints';
import type { AccountDto } from '../../../../api/investments/models';
import { inputClass, labelClass, today } from '../../shared/helpers';
import { AppSelect } from '../../../../components/ui/AppSelect';
import { AppNumberInput } from '../../../../components/ui/AppNumberInput';

interface Props {
  onDone: () => void;
  onClose: () => void;
}

export function TransferDialog({ onDone, onClose }: Props) {
  const { t } = useTranslation();
  const [accounts, setAccounts] = useState<AccountDto[]>([]);
  const [sourceId, setSourceId] = useState('');
  const [targetId, setTargetId] = useState('');
  const [date, setDate] = useState(today());
  const [amountPln, setAmountPln] = useState('');
  const [targetAmountForeign, setTargetAmountForeign] = useState('');
  const [note, setNote] = useState('');
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    getAccounts().then(data => {
      const active = data.filter(a => a.isActive);
      setAccounts(active);
      if (active.length > 0) setSourceId(String(active[0].id));
      if (active.length > 1) setTargetId(String(active[1].id));
    });
  }, []);

  const sourceAccount = accounts.find(a => a.id === Number(sourceId));
  const targetAccount = accounts.find(a => a.id === Number(targetId));
  const isCrossCurrency = targetAccount && targetAccount.currency !== 'PLN';

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (sourceId === targetId) { setError(t('investments.transfer.sameAccountError')); return; }
    setSaving(true);
    setError(null);
    try {
      await recordTransfer({
        date,
        sourceAccountId: Number(sourceId),
        targetAccountId: Number(targetId),
        amountPln: Number(amountPln),
        targetAmountForeign: isCrossCurrency && targetAmountForeign ? Number(targetAmountForeign) : null,
        note: note || null,
      });
      onDone();
    } catch {
      setError(t('common.error'));
    } finally {
      setSaving(false);
    }
  };

  return (
    /* backdrop */
    <div
      className="fixed inset-0 z-50 flex items-end sm:items-center justify-center p-0 sm:p-4"
      onClick={(e) => { if (e.target === e.currentTarget) onClose(); }}
    >
      <div className="absolute inset-0 bg-black/50 backdrop-blur-sm" onClick={onClose} />
      <div className="relative z-10 w-full sm:max-w-md bg-white dark:bg-dark-900 rounded-t-2xl sm:rounded-2xl shadow-xl overflow-hidden">
        {/* Header */}
        <div className="flex items-center justify-between px-5 pt-5 pb-4 border-b border-light-200 dark:border-dark-700">
          <h3 className="text-lg font-black text-dark-900 dark:text-white">{t('investments.transfer.title')}</h3>
          <button
            type="button"
            onClick={onClose}
            className="flex items-center justify-center w-8 h-8 rounded-lg text-light-500 hover:text-dark-700 hover:bg-light-100 dark:text-gray-500 dark:hover:text-gray-200 dark:hover:bg-dark-800 transition-colors"
          >
            <svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 18L18 6M6 6l12 12" />
            </svg>
          </button>
        </div>

        {/* Form */}
        <form onSubmit={handleSubmit} className="px-5 py-4 space-y-4 overflow-y-auto max-h-[80vh]">
          <div>
            <label className={labelClass}>{t('investments.transfer.date')}</label>
            <input type="date" className={inputClass} value={date} onChange={e => setDate(e.target.value)} required />
          </div>
          <div>
            <label className={labelClass}>{t('investments.transfer.source')}</label>
            <AppSelect
              value={sourceId}
              options={accounts.map(a => ({ value: a.id, label: `${a.name} (${a.currency})` }))}
              onChange={setSourceId}
              disabled={accounts.length === 0}
              required
            />
          </div>
          <div>
            <label className={labelClass}>{t('investments.transfer.target')}</label>
            <AppSelect
              value={targetId}
              options={accounts.map(a => ({ value: a.id, label: `${a.name} (${a.currency})` }))}
              onChange={setTargetId}
              disabled={accounts.length === 0}
              required
            />
          </div>
          <div>
            <label className={labelClass}>
              {t('investments.transfer.amountPln')}
              {sourceAccount && ` (${t('investments.transfer.fromAccount')}: ${sourceAccount.name})`}
            </label>
            <AppNumberInput step="0.01" min="0.01" className={inputClass} value={amountPln} onChange={e => setAmountPln(e.target.value)} required />
          </div>
          {isCrossCurrency && (
            <div>
              <label className={labelClass}>{t('investments.transfer.targetAmount', { currency: targetAccount!.currency })}</label>
              <AppNumberInput step="0.0001" min="0.0001" className={inputClass} value={targetAmountForeign} onChange={e => setTargetAmountForeign(e.target.value)} required />
              <p className="mt-1 text-xs text-light-500 dark:text-gray-500">{t('investments.transfer.crossCurrencyHint')}</p>
            </div>
          )}
          <div>
            <label className={labelClass}>{t('investments.transfer.note')}</label>
            <input className={inputClass} value={note} onChange={e => setNote(e.target.value)} />
          </div>
          {error && <p className="text-sm text-red-600 dark:text-red-400">{error}</p>}

          <div className="flex gap-3 pt-1 pb-1">
            <button type="submit" disabled={saving} className="flex-1 flex items-center justify-center gap-2 rounded-xl bg-dark-900 px-4 py-3 font-bold text-white disabled:opacity-50 dark:bg-primary-500 dark:text-black">
              {saving && <svg className="h-4 w-4 animate-spin" fill="none" viewBox="0 0 24 24"><circle className="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" strokeWidth="4" /><path className="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4z" /></svg>}
              {saving ? t('common.saving') : t('common.save')}
            </button>
            <button type="button" onClick={onClose} className="rounded-xl border border-light-300 px-4 py-3 font-bold text-dark-700 hover:bg-light-100 dark:border-dark-600 dark:text-gray-300 dark:hover:bg-dark-800">
              {t('common.cancel')}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}

export default TransferDialog;
