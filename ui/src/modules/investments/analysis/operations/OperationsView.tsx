import { useState, useEffect, useCallback } from 'react';
import { useTranslation } from 'react-i18next';
import {
  getAccounts, getLoans, getHistory,
  recordDeposit, recordWithdrawal, recordLoanRepayment, recordLoanWithdrawal,
} from '../../../../api/investments/endpoints';
import type { AccountDto, SelfLoanDto, ExternalTransactionDto } from '../../../../api/investments/models';
import { inputClass, labelClass, today, formatPln, formatDate } from '../../shared/helpers';
import { AppSelect } from '../../../../components/ui/AppSelect';
import { AppNumberInput } from '../../../../components/ui/AppNumberInput';

type OperationType = 'deposit' | 'withdrawal' | 'loanRepayment' | 'loanWithdrawal';

export function OperationsView() {
  const { t } = useTranslation();
  const [accounts, setAccounts] = useState<AccountDto[]>([]);
  const [loans, setLoans] = useState<SelfLoanDto[]>([]);
  const [history, setHistory] = useState<ExternalTransactionDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);

  const [opType, setOpType] = useState<OperationType>('deposit');
  const [date, setDate] = useState(today());
  const [accountId, setAccountId] = useState('');
  const [loanId, setLoanId] = useState('');
  const [amountPln, setAmountPln] = useState('');
  const [note, setNote] = useState('');

  const needsLoan = opType === 'loanRepayment' || opType === 'loanWithdrawal';
  const selectedAccount = accounts.find(a => a.id === Number(accountId));
  const isNonPlnAccount = selectedAccount && selectedAccount.currency !== 'PLN';

  const load = useCallback(async () => {
    try {
      setLoading(true);
      const [accs, ls, hist] = await Promise.all([getAccounts(), getLoans(), getHistory()]);
      const activeAccounts = accs.filter(a => a.isActive && !a.isReadOnly);
      const activeLoans = ls.filter(l => l.isActive);
      setAccounts(activeAccounts);
      setLoans(activeLoans);
      setHistory(hist);
      if (activeAccounts.length > 0 && !accountId) setAccountId(String(activeAccounts[0].id));
      if (activeLoans.length > 0 && !loanId) setLoanId(String(activeLoans[0].id));
    } catch {
      setError(t('common.error'));
    } finally {
      setLoading(false);
    }
  }, [t]); // eslint-disable-line react-hooks/exhaustive-deps

  useEffect(() => { load(); }, [load]);

  const resetForm = () => { setDate(today()); setAmountPln(''); setNote(''); };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setSaving(true);
    setError(null);
    try {
      const amount = Number(amountPln);
      if (opType === 'deposit') {
        await recordDeposit({ accountId: Number(accountId), date, amountPln: amount, note: note || null });
      } else if (opType === 'withdrawal') {
        await recordWithdrawal({ accountId: Number(accountId), date, amountPln: amount, note: note || null });
      } else if (opType === 'loanRepayment') {
        await recordLoanRepayment({ accountId: Number(accountId), loanId: Number(loanId), date, amountPln: amount, note: note || null });
      } else {
        await recordLoanWithdrawal({ accountId: Number(accountId), loanId: Number(loanId), date, amountPln: amount, note: note || null });
      }
      resetForm();
      load();
    } catch {
      setError(t('common.error'));
    } finally {
      setSaving(false);
    }
  };

  const opTypeOptions = [
    { value: 'deposit', label: t('investments.operations.deposit') },
    { value: 'withdrawal', label: t('investments.operations.withdrawal') },
    { value: 'loanRepayment', label: t('investments.operations.loanRepayment') },
    { value: 'loanWithdrawal', label: t('investments.operations.loanWithdrawal') },
  ];

  const OPERATION_LABELS: Record<string, string> = {
    ExternalDeposit: t('investments.operations.deposit'),
    ExternalWithdrawal: t('investments.operations.withdrawal'),
  };

  const groupedByMonth = history.reduce<Record<string, ExternalTransactionDto[]>>((acc, tx) => {
    const key = tx.date.slice(0, 7);
    if (!acc[key]) acc[key] = [];
    acc[key].push(tx);
    return acc;
  }, {});

  if (loading) return <p className="text-sm text-light-500">{t('common.processing')}</p>;

  return (
    <div className="space-y-8">
      {/* Record operation form */}
      <div className="rounded-2xl border border-light-200 bg-white p-6 shadow-sm dark:border-dark-700 dark:bg-dark-900">
        <h3 className="mb-5 text-lg font-black text-dark-900 dark:text-white">{t('investments.operations.record')}</h3>
        <form onSubmit={handleSubmit} className="max-w-lg space-y-4">
          <div>
            <label className={labelClass}>{t('investments.operations.type')}</label>
            <AppSelect
              value={opType}
              onChange={v => setOpType(v as OperationType)}
              options={opTypeOptions}
            />
          </div>

          <div>
            <label className={labelClass}>{t('investments.operations.date')}</label>
            <input type="date" className={inputClass} value={date} onChange={e => setDate(e.target.value)} required />
          </div>

          <div>
            <label className={labelClass}>{t('investments.operations.account')}</label>
            <AppSelect
              value={accountId}
              onChange={v => setAccountId(v)}
              options={accounts.map(a => ({ value: String(a.id), label: `${a.name} (${a.currency})` }))}
              required
            />
            {isNonPlnAccount && (
              <p className="mt-1 text-xs text-light-500 dark:text-gray-500">
                {t('investments.transactions.snapshotNbpHint')}
              </p>
            )}
          </div>

          {needsLoan && (
            <div>
              <label className={labelClass}>{t('investments.operations.loan')}</label>
              <AppSelect
                value={loanId}
                onChange={v => setLoanId(v)}
                options={loans.map(l => ({ value: String(l.id), label: l.name }))}
                required
              />
            </div>
          )}

          <div>
            <label className={labelClass}>{t('investments.operations.amount')}</label>
            <AppNumberInput
              step="0.01"
              min="0.01"
              className={inputClass}
              value={amountPln}
              onChange={e => setAmountPln(e.target.value)}
              required
            />
          </div>

          <div>
            <label className={labelClass}>{t('investments.operations.note')}</label>
            <input className={inputClass} value={note} onChange={e => setNote(e.target.value)} />
          </div>

          {error && <p className="text-sm text-red-600 dark:text-red-400">{error}</p>}

          <button
            type="submit"
            disabled={saving}
            className="flex items-center gap-2 rounded-xl bg-dark-900 px-6 py-3 font-bold text-white disabled:opacity-50 dark:bg-primary-500 dark:text-black"
          >
            {saving && (
              <svg className="h-4 w-4 animate-spin" fill="none" viewBox="0 0 24 24">
                <circle className="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" strokeWidth="4" />
                <path className="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4z" />
              </svg>
            )}
            {saving ? t('common.saving') : t('common.save')}
          </button>
        </form>
      </div>

      {/* History */}
      <div>
        <h3 className="mb-4 text-lg font-black text-dark-900 dark:text-white">{t('investments.operations.title')}</h3>
        {history.length === 0 ? (
          <p className="text-sm text-light-500 dark:text-gray-400">{t('investments.operations.noHistory')}</p>
        ) : (
          <div className="space-y-6">
            {Object.entries(groupedByMonth)
              .sort(([a], [b]) => b.localeCompare(a))
              .map(([month, txs]) => (
                <div key={month}>
                  <p className="mb-2 text-xs font-black uppercase tracking-widest text-light-500 dark:text-gray-500">{month}</p>
                  <div className="overflow-x-auto rounded-xl border border-light-200 dark:border-dark-700">
                    <table className="w-full text-sm">
                      <thead className="bg-light-50 dark:bg-dark-900/50">
                        <tr>
                          <th className="px-4 py-2.5 text-left font-bold text-dark-700 dark:text-gray-300">{t('investments.operations.date')}</th>
                          <th className="px-4 py-2.5 text-left font-bold text-dark-700 dark:text-gray-300">{t('investments.operations.type')}</th>
                          <th className="px-4 py-2.5 text-left font-bold text-dark-700 dark:text-gray-300">{t('investments.operations.account')}</th>
                          <th className="px-4 py-2.5 text-left font-bold text-dark-700 dark:text-gray-300">{t('investments.operations.loan')}</th>
                          <th className="px-4 py-2.5 text-right font-bold text-dark-700 dark:text-gray-300">{t('investments.operations.amount')}</th>
                          <th className="px-4 py-2.5 text-left font-bold text-dark-700 dark:text-gray-300">{t('investments.operations.note')}</th>
                        </tr>
                      </thead>
                      <tbody className="divide-y divide-light-100 dark:divide-dark-800">
                        {txs.map(tx => (
                          <tr key={tx.id} className="hover:bg-light-50/50 dark:hover:bg-dark-800/30">
                            <td className="px-4 py-2.5 tabular-nums text-dark-700 dark:text-gray-300">{formatDate(tx.date)}</td>
                            <td className="px-4 py-2.5 font-medium text-dark-900 dark:text-white">
                              {tx.selfLoanId
                                ? (tx.transactionType === 'ExternalDeposit'
                                  ? t('investments.operations.loanRepayment')
                                  : t('investments.operations.loanWithdrawal'))
                                : (OPERATION_LABELS[tx.transactionType] ?? tx.transactionType)}
                            </td>
                            <td className="px-4 py-2.5 text-dark-700 dark:text-gray-300">{tx.accountName}</td>
                            <td className="px-4 py-2.5 text-dark-700 dark:text-gray-300">{tx.selfLoanName ?? '—'}</td>
                            <td className={`px-4 py-2.5 text-right tabular-nums font-bold ${
                              tx.transactionType === 'ExternalWithdrawal' ? 'text-red-600 dark:text-red-400' : 'text-green-600 dark:text-green-400'
                            }`}>
                              {formatPln(tx.amountPln)}
                            </td>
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
      </div>
    </div>
  );
}
