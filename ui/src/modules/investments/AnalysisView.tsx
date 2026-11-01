import { useCallback, useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';
import type { ApiError } from '../../api';
import { getInvestmentsAccounts, getInvestmentsHistory, getInvestmentsLoans, getInvestmentsSummary } from '../../api/investments/endpoints';
import type { AccountItem, InvestmentsSummary, LoanItem, OperationItem } from '../../api/investments/models';
import { AppButton } from '../../components/ui/AppButton';
import { formatCurrency, formatDate } from './helpers';

interface Props {
  refreshToken: number;
  onOpenEdit: () => void;
}

export function AnalysisView({ refreshToken, onOpenEdit }: Props) {
  const { t } = useTranslation();
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [summary, setSummary] = useState<InvestmentsSummary | null>(null);
  const [accounts, setAccounts] = useState<AccountItem[]>([]);
  const [loans, setLoans] = useState<LoanItem[]>([]);
  const [history, setHistory] = useState<OperationItem[]>([]);

  const loadData = useCallback(async () => {
    try {
      setLoading(true);
      setError('');

      const [summaryData, accountsData, loansData, historyData] = await Promise.all([
        getInvestmentsSummary(),
        getInvestmentsAccounts(),
        getInvestmentsLoans(),
        getInvestmentsHistory(),
      ]);

      setSummary(summaryData);
      setAccounts(accountsData);
      setLoans(loansData);
      setHistory(historyData);
    } catch (err) {
      setError((err as ApiError).message || t('common.error'));
    } finally {
      setLoading(false);
    }
  }, [t]);

  useEffect(() => {
    loadData();
  }, [loadData, refreshToken]);

  if (loading) {
    return (
      <section className="rounded-2xl border border-dark-200/70 dark:border-dark-700/80 bg-gradient-to-br from-white/60 to-white/35 dark:from-dark-900/40 dark:to-dark-900/20 p-4 md:p-5 animate-pulse">
        <div className="h-4 w-48 rounded bg-dark-200/60 dark:bg-dark-700/70" />
        <div className="mt-4 grid grid-cols-1 md:grid-cols-2 gap-4">
          <div className="h-32 rounded-xl bg-dark-100/80 dark:bg-dark-800/60" />
          <div className="h-32 rounded-xl bg-dark-100/80 dark:bg-dark-800/60" />
        </div>
      </section>
    );
  }

  if (error) {
    return (
      <section className="rounded-2xl border border-red-300/70 dark:border-red-500/30 bg-red-50/60 dark:bg-red-950/20 px-4 py-3 flex items-center gap-3">
        <p className="text-sm text-red-700 dark:text-red-300">{error}</p>
        <button
          type="button"
          onClick={loadData}
          className="ml-auto text-sm font-semibold text-red-700 dark:text-red-300 underline underline-offset-2 hover:text-red-800 dark:hover:text-red-200"
        >
          {t('common.retry')}
        </button>
      </section>
    );
  }

  if (!summary) {
    return null;
  }

  const formatOperationAmount = (item: OperationItem): string => {
    const sourceCurrencyCode = item.sourceAccountCurrencyCode ?? item.destinationAccountCurrencyCode ?? 'PLN';
    const destinationCurrencyCode = item.destinationAccountCurrencyCode ?? sourceCurrencyCode;

    if (item.destinationAmount !== null && item.destinationAmount !== item.amount) {
      return `${formatCurrency(item.amount, sourceCurrencyCode)} -> ${formatCurrency(item.destinationAmount, destinationCurrencyCode)}`;
    }

    const amountCurrencyCode = item.destinationAccountCurrencyCode ?? item.sourceAccountCurrencyCode ?? 'PLN';
    return formatCurrency(item.amount, amountCurrencyCode);
  };

  return (
    <section className="space-y-6">
      <header className="flex flex-col md:flex-row gap-4 justify-between items-start md:items-end p-5 md:p-6 rounded-2xl border border-primary-200/70 dark:border-primary-900/40 bg-gradient-to-br from-primary-50/60 to-white/30 dark:from-dark-800/80 dark:to-dark-900/60">
        <div>
          <h2 className="text-[11px] font-black uppercase tracking-[0.2em] text-primary-700 dark:text-primary-400 mb-1">
            {t('investments.analysis.cards.mainBalance')}
          </h2>
          <div className="text-3xl md:text-4xl font-extrabold tracking-tight text-dark-900 dark:text-dark-100">
            {formatCurrency(summary.mainBalance)}
          </div>
        </div>
        <AppButton variant="primary" onClick={onOpenEdit}>{t('investments.analysis.manageButton')}</AppButton>
      </header>

      <div className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-4">
        <StatCard title={t('investments.analysis.cards.totalDeposited')} value={formatCurrency(summary.totalDeposited)} />
        <StatCard title={t('investments.types.Withdrawal')} value={formatCurrency(summary.totalWithdrawn)} />
        <StatCard title={t('investments.analysis.cards.totalInLoans')} value={formatCurrency(summary.totalInLoans)} />
        <StatCard title={t('investments.analysis.cards.activeLoans')} value={`${summary.activeLoans}/${summary.totalLoans}`} />
      </div>

      <section className="p-5 border-l-4 border-primary-500 bg-white/30 dark:bg-dark-900/20 space-y-3">
        <h3 className="text-[11px] font-black uppercase tracking-[0.2em] text-dark-500 dark:text-dark-400">
          {t('investments.analysis.accountsTitle')}
        </h3>

        {accounts.length === 0 ? (
          <p className="text-sm text-dark-500 dark:text-dark-400 italic">{t('investments.edit.noAccounts')}</p>
        ) : (
          <div className="grid gap-2">
            {accounts.map((account) => (
              <div key={account.id} className="flex items-center justify-between gap-3 px-3 py-2.5 bg-dark-100/30 dark:bg-dark-800/30 border-l-2 border-dark-300 dark:border-dark-700">
                <div className="min-w-0">
                  <p className="font-semibold text-dark-900 dark:text-dark-100 truncate">{account.name}</p>
                  <p className="text-xs text-dark-500 dark:text-dark-400 truncate">
                    {account.currencyCode} · {t(`investments.accountKind.${account.kind}`)}
                  </p>
                </div>
                <p className="font-bold text-dark-900 dark:text-primary-300 whitespace-nowrap">
                  {formatCurrency(account.balance, account.currencyCode)}
                </p>
              </div>
            ))}
          </div>
        )}
      </section>

      <section className="p-5 border-l-4 border-primary-500 bg-white/30 dark:bg-dark-900/20 space-y-3">
        <h3 className="text-[11px] font-black uppercase tracking-[0.2em] text-dark-500 dark:text-dark-400">
          {t('investments.analysis.loansTitle')}
        </h3>

        {loans.length === 0 ? (
          <p className="text-sm text-dark-500 dark:text-dark-400 italic">{t('investments.analysis.noLoans')}</p>
        ) : (
          <div className="grid gap-2">
            {loans.map((loan) => (
              <div key={loan.id} className="flex items-center justify-between gap-3 px-3 py-2.5 bg-dark-100/30 dark:bg-dark-800/30 border-l-2 border-dark-300 dark:border-dark-700">
                <div className="min-w-0">
                  <p className="font-semibold text-dark-900 dark:text-dark-100 truncate">{loan.name}</p>
                  <p className="text-xs text-dark-500 dark:text-dark-400 truncate">{loan.purpose}</p>
                </div>
                <p className="font-bold text-dark-900 dark:text-primary-300">{formatCurrency(loan.balance)}</p>
              </div>
            ))}
          </div>
        )}
      </section>

      <section className="p-5 border-l-4 border-primary-500 bg-white/30 dark:bg-dark-900/20 space-y-3">
        <h3 className="text-[11px] font-black uppercase tracking-[0.2em] text-dark-500 dark:text-dark-400">
          {t('investments.analysis.historyTitle')}
        </h3>

        {history.length === 0 ? (
          <p className="text-sm text-dark-500 dark:text-dark-400 italic">{t('investments.analysis.noHistory')}</p>
        ) : (
          <div className="overflow-x-auto">
            <table className="min-w-full text-sm">
              <thead>
                <tr className="text-left text-dark-500 dark:text-dark-400 border-b border-dark-200/50 dark:border-dark-700/50">
                  <th className="py-2 pr-3">{t('investments.analysis.table.date')}</th>
                  <th className="py-2 pr-3">{t('investments.analysis.table.type')}</th>
                  <th className="py-2 pr-3">{t('investments.analysis.table.sourceAccount')}</th>
                  <th className="py-2 pr-3">{t('investments.analysis.table.destinationAccount')}</th>
                  <th className="py-2 pr-3">{t('investments.analysis.table.amount')}</th>
                  <th className="py-2 pr-3">{t('investments.analysis.table.mainAfter')}</th>
                </tr>
              </thead>
              <tbody>
                {history.map((item) => (
                  <tr key={item.id} className="border-b border-dark-200/40 dark:border-dark-700/40">
                    <td className="py-2 pr-3 text-dark-800 dark:text-dark-200">{formatDate(item.date)}</td>
                    <td className="py-2 pr-3 text-dark-800 dark:text-dark-200">{t(`investments.types.${item.type}`)}</td>
                    <td className="py-2 pr-3 text-dark-500 dark:text-dark-400">{item.sourceAccountName ?? '—'}</td>
                    <td className="py-2 pr-3 text-dark-500 dark:text-dark-400">{item.destinationAccountName ?? '—'}</td>
                    <td className="py-2 pr-3 font-semibold text-dark-900 dark:text-primary-300">{formatOperationAmount(item)}</td>
                    <td className="py-2 pr-3 text-dark-800 dark:text-dark-200">{formatCurrency(item.mainBalanceAfter, 'PLN')}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>
    </section>
  );
}

function StatCard({ title, value }: { title: string; value: string }) {
  return (
    <div className="rounded-xl border border-dark-200/70 dark:border-dark-700/80 bg-dark-100/20 dark:bg-dark-900/35 p-4">
      <p className="text-xs uppercase tracking-wide font-bold text-dark-500 dark:text-dark-400">{title}</p>
      <p className="mt-2 text-xl font-black text-dark-900 dark:text-primary-300">{value}</p>
    </div>
  );
}
