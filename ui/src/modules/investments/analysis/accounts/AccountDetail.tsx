import { useState, useEffect, useCallback } from 'react';
import { useTranslation } from 'react-i18next';
import { getAccountTransactions } from '../../../../api/investments/endpoints';
import type { AccountDto, TransactionDto } from '../../../../api/investments/models';
import { formatPln, formatForeign, formatDate, TRANSACTION_TYPE_LABELS } from '../../shared/helpers';

interface Props {
  account: AccountDto;
  onBack: () => void;
  onUpdated?: () => void;
}

export function AccountDetail({ account, onBack }: Props) {
  const { t } = useTranslation();
  const [transactions, setTransactions] = useState<TransactionDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const loadTransactions = useCallback(async () => {
    try {
      setLoading(true);
      const data = await getAccountTransactions(account.id);
      setTransactions(data);
    } catch {
      setError(t('common.error'));
    } finally {
      setLoading(false);
    }
  }, [account.id, t]);

  useEffect(() => { loadTransactions(); }, [loadTransactions]);

  const groupedByMonth = transactions.reduce<Record<string, TransactionDto[]>>((acc, tx) => {
    const key = tx.date.slice(0, 7);
    if (!acc[key]) acc[key] = [];
    acc[key].push(tx);
    return acc;
  }, {});

  const isPlnAccount = account.currency === 'PLN';

  return (
    <div className="space-y-6">
      <div className="flex items-center gap-4">
        <button type="button" onClick={onBack} className="flex items-center gap-2 rounded-xl border border-light-300 px-4 py-2 text-sm font-bold text-dark-700 hover:bg-light-100 dark:border-dark-600 dark:text-gray-300 dark:hover:bg-dark-800">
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
              <span className="ml-2 rounded-full bg-light-200 px-2 py-0.5 text-xs dark:bg-dark-700">{t('investments.accounts.readOnly')}</span>
            )}
          </p>
        </div>
      </div>

      {error && <p className="text-sm text-red-600 dark:text-red-400">{error}</p>}

      <div className="space-y-4">
        <div className="flex items-center justify-between">
          <h3 className="text-lg font-black text-dark-900 dark:text-white">{t('investments.accounts.transactions')}</h3>
        </div>

        {loading ? <p className="text-sm text-light-500">{t('common.processing')}</p> :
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
        </div>}
      </div>
    </div>
  );
}
