import { useState, useEffect, useCallback } from 'react';
import { useTranslation } from 'react-i18next';
import {
  getAccountTransactions,
  recordDeposit,
  recordWithdrawal,
  recordInterest,
  recordSnapshot,
} from '../../../api/investments/endpoints';
import type { AccountDto, TransactionDto } from '../../../api/investments/models';
import {
  formatPln, formatForeign, formatDate,
  TRANSACTION_TYPE_LABELS,
  inputClass, labelClass, today,
  isInterestBearing,
} from '../shared/helpers';
import { AccountForm } from './AccountForm';
import { AccountAccessPanel } from './AccountAccessPanel';
import { AppNumberInput } from '../../../components/ui/AppNumberInput';

interface Props {
  account: AccountDto;
  onBack: () => void;
  onUpdated: () => void;
  isConfigMode?: boolean;
}

type AnalysisTab = 'transactions' | 'deposit' | 'withdrawal' | 'interest' | 'snapshot';
type ConfigTab = 'edit' | 'access';
type Tab = AnalysisTab | ConfigTab;

export function AccountDetail({ account, onBack, onUpdated, isConfigMode = false }: Props) {
  const { t } = useTranslation();
  const defaultTab: Tab = isConfigMode ? 'edit' : 'transactions';
  const [tab, setTab] = useState<Tab>(defaultTab);
  const [transactions, setTransactions] = useState<TransactionDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);

  const [date, setDate] = useState(today());
  const [amountPln, setAmountPln] = useState('');
  const [amountForeign, setAmountForeign] = useState('');
  const [note, setNote] = useState('');

  const isPlnAccount = account.currency === 'PLN';
  const interestBearing = isInterestBearing(account.accountType);

  const loadTransactions = useCallback(async () => {
    try {
      setLoading(true);
      setError(null);
      const data = await getAccountTransactions(account.id);
      setTransactions(data);
    } catch {
      setError(t('common.error'));
    } finally {
      setLoading(false);
    }
  }, [account.id, t]);

  useEffect(() => {
    if (!isConfigMode) loadTransactions();
    else setLoading(false);
  }, [isConfigMode, loadTransactions]);

  const resetForm = () => { setDate(today()); setAmountPln(''); setAmountForeign(''); setNote(''); };

  const handleDeposit = async (e: React.FormEvent) => {
    e.preventDefault(); setSaving(true);
    try {
      await recordDeposit(account.id, { date, amountPln: Number(amountPln), note: note || null });
      resetForm(); onUpdated(); loadTransactions(); setTab('transactions');
    } catch { setError(t('common.error')); } finally { setSaving(false); }
  };

  const handleWithdrawal = async (e: React.FormEvent) => {
    e.preventDefault(); setSaving(true);
    try {
      await recordWithdrawal(account.id, { date, amountPln: Number(amountPln), note: note || null });
      resetForm(); onUpdated(); loadTransactions(); setTab('transactions');
    } catch { setError(t('common.error')); } finally { setSaving(false); }
  };

  const handleInterest = async (e: React.FormEvent) => {
    e.preventDefault(); setSaving(true);
    try {
      await recordInterest(account.id, {
        date, amountPln: Number(amountPln),
        amountForeign: amountForeign ? Number(amountForeign) : null,
        note: note || null,
      });
      resetForm(); onUpdated(); loadTransactions(); setTab('transactions');
    } catch { setError(t('common.error')); } finally { setSaving(false); }
  };

  const handleSnapshot = async (e: React.FormEvent) => {
    e.preventDefault(); setSaving(true);
    try {
      await recordSnapshot(account.id, {
        date,
        valueForeign: isPlnAccount ? Number(amountPln) : Number(amountForeign),
        note: note || null,
      });
      resetForm(); onUpdated(); loadTransactions(); setTab('transactions');
    } catch { setError(t('common.error')); } finally { setSaving(false); }
  };

  // Analysis tabs: hide snapshot for interest-bearing accounts
  const analysisTabs: { id: AnalysisTab; label: string }[] = [
    { id: 'transactions', label: t('investments.accounts.transactions') },
    { id: 'deposit', label: t('investments.transactions.deposit') },
    { id: 'withdrawal', label: t('investments.transactions.withdrawal') },
    { id: 'interest', label: t('investments.transactions.interest') },
    ...(!interestBearing ? [{ id: 'snapshot' as AnalysisTab, label: t('investments.transactions.snapshot') }] : []),
  ];

  const configTabs: { id: ConfigTab; label: string }[] = [
    { id: 'edit', label: t('common.edit') },
    ...(!account.isReadOnly ? [{ id: 'access' as ConfigTab, label: t('investments.access.title') }] : []),
  ];

  const activeTabs = isConfigMode ? configTabs : analysisTabs;

  const groupedByMonth = transactions.reduce<Record<string, TransactionDto[]>>((acc, tx) => {
    const key = tx.date.slice(0, 7);
    if (!acc[key]) acc[key] = [];
    acc[key].push(tx);
    return acc;
  }, {});

  return (
    <div className="space-y-6">
      <div className="flex items-center gap-4">
        <button
          type="button"
          onClick={onBack}
          className="flex items-center gap-2 rounded-xl border border-light-300 px-4 py-2 text-sm font-bold text-dark-700 hover:bg-light-100 dark:border-dark-600 dark:text-gray-300 dark:hover:bg-dark-800"
        >
          <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M15 19l-7-7 7-7" />
          </svg>
          {t('investments.back')}
        </button>
        <div>
          <h2 className="text-2xl font-black text-dark-900 dark:text-white">{account.name}</h2>
          <p className="text-sm text-light-500 dark:text-gray-400">
            {account.currency} · {formatPln(account.currentValuePln)}
            {account.currentValueForeign != null && ` · ${formatForeign(account.currentValueForeign, account.currency)}`}
            {account.isReadOnly && (
              <span className="ml-2 rounded-full bg-light-200 px-2 py-0.5 text-xs dark:bg-dark-700">
                {t('investments.accounts.readOnly')}
              </span>
            )}
          </p>
        </div>
      </div>

      <div className="flex flex-wrap gap-2">
        {activeTabs.map(t_ => (
          <button
            key={t_.id}
            type="button"
            onClick={() => setTab(t_.id)}
            className={`rounded-xl px-4 py-2 text-sm font-bold transition-colors ${
              tab === t_.id
                ? 'bg-dark-900 text-white dark:bg-primary-500 dark:text-black'
                : 'border border-light-300 text-dark-700 hover:bg-light-100 dark:border-dark-600 dark:text-gray-300 dark:hover:bg-dark-800'
            }`}
          >
            {t_.label}
          </button>
        ))}
      </div>

      {error && <p className="text-sm text-red-600 dark:text-red-400">{error}</p>}

      {/* === ANALYSIS TABS === */}
      {tab === 'transactions' && (
        loading ? <p className="text-sm text-light-500">{t('common.processing')}</p> :
        transactions.length === 0 ? <p className="text-sm text-light-500">{t('investments.accounts.noTransactions')}</p> :
        <div className="space-y-6">
          {Object.entries(groupedByMonth).sort(([a], [b]) => b.localeCompare(a)).map(([month, txs]) => (
            <div key={month}>
              <p className="mb-2 text-xs font-black uppercase tracking-widest text-light-500 dark:text-gray-500">{month}</p>
              <div className="overflow-x-auto rounded-xl border border-light-200 dark:border-dark-700">
                <table className="w-full text-sm">
                  <thead className="bg-light-50 dark:bg-dark-900/50">
                    <tr>
                      <th className="px-4 py-2.5 text-left font-bold text-dark-700 dark:text-gray-300">{t('investments.transactions.date')}</th>
                      <th className="px-4 py-2.5 text-left font-bold text-dark-700 dark:text-gray-300">{t('investments.transactions.type')}</th>
                      <th className="px-4 py-2.5 text-right font-bold text-dark-700 dark:text-gray-300">{t('investments.transactions.amountPln')}</th>
                      {!isPlnAccount && <th className="px-4 py-2.5 text-right font-bold text-dark-700 dark:text-gray-300">{account.currency}</th>}
                      <th className="px-4 py-2.5 text-left font-bold text-dark-700 dark:text-gray-300">{t('investments.transactions.note')}</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-light-100 dark:divide-dark-800">
                    {txs.map(tx => (
                      <tr key={tx.id} className="hover:bg-light-50/50 dark:hover:bg-dark-800/30">
                        <td className="px-4 py-2.5 tabular-nums text-dark-700 dark:text-gray-300">{formatDate(tx.date)}</td>
                        <td className="px-4 py-2.5 font-medium text-dark-900 dark:text-white">{TRANSACTION_TYPE_LABELS[tx.transactionType] ?? tx.transactionType}</td>
                        <td className={`px-4 py-2.5 text-right tabular-nums font-bold ${
                          tx.transactionType === 'ExternalWithdrawal' ? 'text-red-600 dark:text-red-400' :
                          tx.transactionType === 'ExternalDeposit' ? 'text-green-600 dark:text-green-400' :
                          'text-dark-900 dark:text-white'
                        }`}>{formatPln(tx.amountPln)}</td>
                        {!isPlnAccount && <td className="px-4 py-2.5 text-right tabular-nums text-dark-700 dark:text-gray-300">{tx.amountForeign != null ? formatForeign(tx.amountForeign, account.currency) : '—'}</td>}
                        <td className="px-4 py-2.5 text-light-500 dark:text-gray-500">{tx.note ?? ''}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>
          ))}
        </div>
      )}

      {(tab === 'deposit' || tab === 'withdrawal') && !account.isReadOnly && (
        <form onSubmit={tab === 'deposit' ? handleDeposit : handleWithdrawal} className="max-w-md space-y-4">
          <div><label className={labelClass}>{t('investments.transactions.date')}</label>
            <input type="date" className={inputClass} value={date} onChange={e => setDate(e.target.value)} required /></div>
          <div><label className={labelClass}>{t('investments.transactions.amountPln')}</label>
            <AppNumberInput step="0.01" min="0.01" className={inputClass} value={amountPln} onChange={e => setAmountPln(e.target.value)} required /></div>
          <div><label className={labelClass}>{t('investments.transactions.note')}</label>
            <input className={inputClass} value={note} onChange={e => setNote(e.target.value)} /></div>
          <button type="submit" disabled={saving} className="rounded-xl bg-dark-900 px-6 py-3 font-bold text-white disabled:opacity-50 dark:bg-primary-500 dark:text-black">
            {saving ? t('common.saving') : t('common.save')}
          </button>
        </form>
      )}

      {tab === 'interest' && !account.isReadOnly && (
        <form onSubmit={handleInterest} className="max-w-md space-y-4">
          <div><label className={labelClass}>{t('investments.transactions.date')}</label>
            <input type="date" className={inputClass} value={date} onChange={e => setDate(e.target.value)} required /></div>
          <div><label className={labelClass}>{t('investments.transactions.amountPln')}</label>
            <AppNumberInput step="0.01" min="0" className={inputClass} value={amountPln} onChange={e => setAmountPln(e.target.value)} required /></div>
          {!isPlnAccount && (
            <div><label className={labelClass}>{t('investments.transactions.amountForeign', { currency: account.currency })}</label>
              <AppNumberInput step="0.0001" min="0" className={inputClass} value={amountForeign} onChange={e => setAmountForeign(e.target.value)} /></div>
          )}
          <div><label className={labelClass}>{t('investments.transactions.note')}</label>
            <input className={inputClass} value={note} onChange={e => setNote(e.target.value)} /></div>
          <button type="submit" disabled={saving} className="rounded-xl bg-dark-900 px-6 py-3 font-bold text-white disabled:opacity-50 dark:bg-primary-500 dark:text-black">
            {saving ? t('common.saving') : t('common.save')}
          </button>
        </form>
      )}

      {tab === 'snapshot' && !account.isReadOnly && !interestBearing && (
        <form onSubmit={handleSnapshot} className="max-w-md space-y-4">
          <p className="text-sm text-light-500 dark:text-gray-400">{t('investments.transactions.snapshotHint')}</p>
          <div><label className={labelClass}>{t('investments.transactions.date')}</label>
            <input type="date" className={inputClass} value={date} onChange={e => setDate(e.target.value)} required /></div>
          <div>
            <label className={labelClass}>
              {isPlnAccount ? t('investments.transactions.valuePln') : t('investments.transactions.amountForeign', { currency: account.currency })}
            </label>
            <AppNumberInput
              step="0.0001" min="0" className={inputClass}
              value={isPlnAccount ? amountPln : amountForeign}
              onChange={e => isPlnAccount ? setAmountPln(e.target.value) : setAmountForeign(e.target.value)}
              required
            />
          </div>
          {!isPlnAccount && <p className="text-xs text-light-500 dark:text-gray-500">{t('investments.transactions.snapshotNbpHint')}</p>}
          <div><label className={labelClass}>{t('investments.transactions.note')}</label>
            <input className={inputClass} value={note} onChange={e => setNote(e.target.value)} /></div>
          <button type="submit" disabled={saving} className="rounded-xl bg-dark-900 px-6 py-3 font-bold text-white disabled:opacity-50 dark:bg-primary-500 dark:text-black">
            {saving ? t('common.saving') : t('common.save')}
          </button>
        </form>
      )}

      {/* === CONFIG TABS === */}
      {tab === 'edit' && isConfigMode && (
        <AccountForm
          account={account}
          onSaved={() => { onUpdated(); onBack(); }}
          onCancel={onBack}
        />
      )}

      {tab === 'access' && isConfigMode && !account.isReadOnly && (
        <AccountAccessPanel accountId={account.id} />
      )}
    </div>
  );
}
