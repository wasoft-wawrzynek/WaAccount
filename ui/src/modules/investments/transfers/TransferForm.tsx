import { useState, useEffect } from 'react';
import { useTranslation } from 'react-i18next';
import { getAccounts, recordTransfer } from '../../../api/investments/endpoints';
import type { AccountDto } from '../../../api/investments/models';
import { inputClass, labelClass, today } from '../shared/helpers';
import { AppSelect } from '../../../components/ui/AppSelect';
import { AppNumberInput } from '../../../components/ui/AppNumberInput';

interface Props {
  onDone: () => void;
  onCancel: () => void;
}

export function TransferForm({ onDone, onCancel }: Props) {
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
    <form onSubmit={handleSubmit} className="max-w-md space-y-5">
      <h3 className="text-xl font-black text-dark-900 dark:text-white">{t('investments.transfer.title')}</h3>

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
          <label className={labelClass}>
            {t('investments.transfer.targetAmount', { currency: targetAccount!.currency })}
          </label>
          <AppNumberInput step="0.0001" min="0.0001" className={inputClass} value={targetAmountForeign} onChange={e => setTargetAmountForeign(e.target.value)} required />
          <p className="mt-1 text-xs text-light-500 dark:text-gray-500">{t('investments.transfer.crossCurrencyHint')}</p>
        </div>
      )}

      <div>
        <label className={labelClass}>{t('investments.transfer.note')}</label>
        <input className={inputClass} value={note} onChange={e => setNote(e.target.value)} />
      </div>

      {error && <p className="text-sm text-red-600 dark:text-red-400">{error}</p>}

      <div className="flex gap-3">
        <button type="submit" disabled={saving} className="rounded-xl bg-dark-900 px-6 py-3 font-bold text-white disabled:opacity-50 dark:bg-primary-500 dark:text-black">
          {saving ? t('common.saving') : t('common.save')}
        </button>
        <button type="button" onClick={onCancel} className="rounded-xl border border-light-300 px-6 py-3 font-bold text-dark-700 hover:bg-light-100 dark:border-dark-600 dark:text-gray-300 dark:hover:bg-dark-800">
          {t('common.cancel')}
        </button>
      </div>
    </form>
  );
}
