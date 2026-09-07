import { useState, useEffect, useCallback } from 'react';
import { useTranslation } from 'react-i18next';
import { getLoanDetail, recordLoanRepayment, recordLoanWithdrawal, capitaliseLoanInterest, updateLoan } from '../../../api/investments/endpoints';
import type { SelfLoanDto, SelfLoanDetailDto } from '../../../api/investments/models';
import { formatPln, formatDate, inputClass, labelClass, today } from '../shared/helpers';
import { AppNumberInput } from '../../../components/ui/AppNumberInput';

interface Props {
  loan: SelfLoanDto;
  onBack: () => void;
  onUpdated: () => void;
  isConfigMode?: boolean;
}

type Tab = 'transactions' | 'repay' | 'withdraw' | 'capitalise' | 'edit';

export function LoanDetail({ loan: initialLoan, onBack, onUpdated, isConfigMode }: Props) {
  const { t } = useTranslation();
  const [detail, setDetail] = useState<SelfLoanDetailDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [tab, setTab] = useState<Tab>(isConfigMode ? 'edit' : 'transactions');
  const [date, setDate] = useState(today());
  const [amount, setAmount] = useState('');
  const [note, setNote] = useState('');
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  // edit form state
  const [editName, setEditName] = useState(initialLoan.name);
  const [editRate, setEditRate] = useState(String(initialLoan.interestRatePercent));
  const [editActive, setEditActive] = useState(initialLoan.isActive);

  const load = useCallback(async () => {
    try {
      setLoading(true);
      const data = await getLoanDetail(initialLoan.id);
      setDetail(data);
    } catch {
      setError(t('common.error'));
    } finally {
      setLoading(false);
    }
  }, [initialLoan.id, t]);

  useEffect(() => { load(); }, [load]);

  const resetForm = () => { setDate(today()); setAmount(''); setNote(''); };

  const handleRepay = async (e: React.FormEvent) => {
    e.preventDefault();
    setSaving(true);
    try {
      await recordLoanRepayment(initialLoan.id, { date, amount: Number(amount), note: note || null });
      resetForm(); onUpdated(); load(); setTab('transactions');
    } catch { setError(t('common.error')); }
    finally { setSaving(false); }
  };

  const handleWithdraw = async (e: React.FormEvent) => {
    e.preventDefault();
    setSaving(true);
    try {
      await recordLoanWithdrawal(initialLoan.id, { date, amount: Number(amount), note: note || null });
      resetForm(); onUpdated(); load(); setTab('transactions');
    } catch { setError(t('common.error')); }
    finally { setSaving(false); }
  };

  const handleCapitalise = async () => {
    if (!window.confirm(t('investments.loans.confirmCapitalise'))) return;
    setSaving(true);
    try {
      await capitaliseLoanInterest(initialLoan.id);
      onUpdated(); load(); setTab('transactions');
    } catch { setError(t('common.error')); }
    finally { setSaving(false); }
  };

  const handleEdit = async (e: React.FormEvent) => {
    e.preventDefault();
    setSaving(true);
    setError(null);
    try {
      await updateLoan(initialLoan.id, { name: editName, interestRatePercent: Number(editRate), isActive: editActive });
      onUpdated();
    } catch { setError(t('common.error')); }
    finally { setSaving(false); }
  };

  const currentLoan = detail?.loan ?? initialLoan;

  const analysisTabs: { id: Tab; label: string }[] = [
    { id: 'transactions', label: t('investments.loans.transactions') },
    { id: 'repay', label: t('investments.loans.repay') },
    { id: 'withdraw', label: t('investments.loans.withdraw') },
    { id: 'capitalise', label: t('investments.loans.capitalise') },
  ];

  const configTabs: { id: Tab; label: string }[] = [
    { id: 'edit', label: t('investments.loans.edit') },
  ];

  const tabs = isConfigMode ? configTabs : analysisTabs;

  return (
    <div className="space-y-6">
      <div className="flex items-center gap-4">
        <button type="button" onClick={onBack} className="rounded-xl border border-light-300 px-4 py-2 text-sm font-bold text-dark-700 hover:bg-light-100 dark:border-dark-600 dark:text-gray-300 dark:hover:bg-dark-800">
          ← {t('investments.back')}
        </button>
        <div>
          <h2 className="text-2xl font-black text-dark-900 dark:text-white">{currentLoan.name}</h2>
          <p className={`text-lg font-black tabular-nums ${currentLoan.currentBalance > 0 ? 'text-red-600 dark:text-red-400' : 'text-dark-900 dark:text-white'}`}>
            {formatPln(currentLoan.currentBalance)}
          </p>
          <p className="text-xs text-light-500 dark:text-gray-500">{t('investments.loans.rate', { rate: currentLoan.interestRatePercent })}</p>
        </div>
      </div>

      <div className="flex flex-wrap gap-2">
        {tabs.map(tab_ => (
          <button
            key={tab_.id}
            type="button"
            onClick={() => setTab(tab_.id)}
            className={`rounded-xl px-4 py-2 text-sm font-bold transition-colors ${
              tab === tab_.id
                ? 'bg-dark-900 text-white dark:bg-primary-500 dark:text-black'
                : 'border border-light-300 text-dark-700 hover:bg-light-100 dark:border-dark-600 dark:text-gray-300 dark:hover:bg-dark-800'
            }`}
          >
            {tab_.label}
          </button>
        ))}
      </div>

      {error && <p className="text-sm text-red-600 dark:text-red-400">{error}</p>}

      {tab === 'edit' && (
        <form onSubmit={handleEdit} className="max-w-lg space-y-5">
          <div>
            <label className={labelClass}>{t('investments.loans.name')}</label>
            <input className={inputClass} value={editName} onChange={e => setEditName(e.target.value)} required autoFocus />
          </div>
          <div>
            <label className={labelClass}>{t('investments.loans.interestRate')}</label>
            <AppNumberInput step="0.1" min="0" className={inputClass} value={editRate} onChange={e => setEditRate(e.target.value)} required />
          </div>
          <div className="flex items-center gap-3">
            <input type="checkbox" id="loanActive" checked={editActive} onChange={e => setEditActive(e.target.checked)} className="h-4 w-4 rounded" />
            <label htmlFor="loanActive" className={labelClass}>{t('investments.loans.isActive')}</label>
          </div>
          <button type="submit" disabled={saving} className="flex items-center gap-2 rounded-xl bg-dark-900 px-6 py-3 font-bold text-white disabled:opacity-50 dark:bg-primary-500 dark:text-black">
            {saving && <svg className="h-4 w-4 animate-spin" fill="none" viewBox="0 0 24 24"><circle className="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" strokeWidth="4" /><path className="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4z" /></svg>}
            {saving ? t('common.saving') : t('common.save')}
          </button>
        </form>
      )}

      {tab === 'transactions' && (
        loading ? <p className="text-sm text-light-500">{t('common.processing')}</p> :
        !detail?.transactions.length ? <p className="text-sm text-light-500">{t('investments.loans.noTransactions')}</p> :
        <div className="overflow-x-auto rounded-lg border border-light-200 dark:border-dark-700">
          <table className="w-full text-sm">
            <thead className="bg-light-50 dark:bg-dark-900/50">
              <tr>
                <th className="px-4 py-2.5 text-left font-bold text-dark-700 dark:text-gray-300">{t('investments.transactions.date')}</th>
                <th className="px-4 py-2.5 text-right font-bold text-dark-700 dark:text-gray-300">{t('investments.transactions.amount')}</th>
                <th className="px-4 py-2.5 text-left font-bold text-dark-700 dark:text-gray-300">{t('investments.transactions.note')}</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-light-100 dark:divide-dark-800">
              {detail.transactions.map(tx => (
                <tr key={tx.id} className="hover:bg-light-50/50 dark:hover:bg-dark-800/30">
                  <td className="px-4 py-2.5 tabular-nums text-dark-700 dark:text-gray-300">{formatDate(tx.date)}</td>
                  <td className={`px-4 py-2.5 text-right tabular-nums font-bold ${tx.amount > 0 ? 'text-red-600 dark:text-red-400' : 'text-green-600 dark:text-green-400'}`}>
                    {tx.amount > 0 ? '+' : ''}{formatPln(tx.amount)}
                  </td>
                  <td className="px-4 py-2.5 text-light-500 dark:text-gray-500">{tx.note ?? ''}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {(tab === 'repay' || tab === 'withdraw') && (
        <form onSubmit={tab === 'repay' ? handleRepay : handleWithdraw} className="max-w-md space-y-4">
          <div>
            <label className={labelClass}>{t('investments.transactions.date')}</label>
            <input type="date" className={inputClass} value={date} onChange={e => setDate(e.target.value)} required />
          </div>
          <div>
            <label className={labelClass}>{t('investments.transactions.amountPln')}</label>
            <AppNumberInput step="0.01" min="0.01" className={inputClass} value={amount} onChange={e => setAmount(e.target.value)} required />
          </div>
          <div>
            <label className={labelClass}>{t('investments.transactions.note')}</label>
            <input className={inputClass} value={note} onChange={e => setNote(e.target.value)} />
          </div>
          <button type="submit" disabled={saving} className="rounded-xl bg-dark-900 px-6 py-3 font-bold text-white disabled:opacity-50 dark:bg-primary-500 dark:text-black">
            {saving ? t('common.saving') : t('common.save')}
          </button>
        </form>
      )}

      {tab === 'capitalise' && (
        <div className="max-w-md space-y-4">
          <p className="text-sm text-dark-700 dark:text-gray-300">{t('investments.loans.capitaliseHint', { rate: currentLoan.interestRatePercent, balance: formatPln(currentLoan.currentBalance) })}</p>
          <button
            type="button"
            disabled={saving || currentLoan.currentBalance <= 0}
            onClick={handleCapitalise}
            className="rounded-xl bg-dark-900 px-6 py-3 font-bold text-white disabled:opacity-50 dark:bg-primary-500 dark:text-black"
          >
            {saving ? t('common.processing') : t('investments.loans.capitaliseAction')}
          </button>
        </div>
      )}
    </div>
  );
}
