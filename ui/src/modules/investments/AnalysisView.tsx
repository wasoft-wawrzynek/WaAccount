import { useCallback, useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';
import type { ApiError } from '../../api';
import { getInvestmentsHistory, getInvestmentsLoans, getInvestmentsSummary } from '../../api/investments/endpoints';
import type { InvestmentsSummary, LoanItem, OperationItem } from '../../api/investments/models';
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
  const [loans, setLoans] = useState<LoanItem[]>([]);
  const [history, setHistory] = useState<OperationItem[]>([]);

  const loadData = useCallback(async () => {
    try {
      setLoading(true);
      setError('');

      const [summaryData, loansData, historyData] = await Promise.all([
        getInvestmentsSummary(),
        getInvestmentsLoans(),
        getInvestmentsHistory(),
      ]);

      setSummary(summaryData);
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

  const totalFundValue = summary.mainBalance + summary.totalInLoans;
  const inLoansPercent = totalFundValue > 0 ? (summary.totalInLoans / totalFundValue) * 100 : 0;
  const activeLoansPercent = summary.totalLoans > 0 ? (summary.activeLoans / summary.totalLoans) * 100 : 0;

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

      <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
        <ProgressCard
          title={t('investments.analysis.cards.totalInLoans')}
          value={formatPercentValue(inLoansPercent)}
          helperText={`${formatCurrency(summary.totalInLoans)} / ${formatCurrency(totalFundValue)}`}
          percentage={inLoansPercent}
        />
        <ProgressCard
          title={t('investments.analysis.cards.activeLoans')}
          value={formatPercentValue(activeLoansPercent)}
          helperText={`${summary.activeLoans} / ${summary.totalLoans}`}
          percentage={activeLoansPercent}
        />
      </div>

      <div className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-3 gap-4">
        <StatCard title={t('investments.analysis.cards.totalDeposited')} value={formatCurrency(summary.totalDeposited)} />
        <StatCard title={t('investments.types.Withdrawal')} value={formatCurrency(summary.totalWithdrawn)} />
        <StatCard title={t('investments.types.LoanRepayment')} value={formatCurrency(summary.totalLoanRepaid)} />
      </div>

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
                  <th className="py-2 pr-3">{t('investments.analysis.table.loan')}</th>
                  <th className="py-2 pr-3">{t('investments.analysis.table.amount')}</th>
                  <th className="py-2 pr-3">{t('investments.analysis.table.mainAfter')}</th>
                </tr>
              </thead>
              <tbody>
                {history.map((item) => (
                  <tr key={item.id} className="border-b border-dark-200/40 dark:border-dark-700/40">
                    <td className="py-2 pr-3 text-dark-800 dark:text-dark-200">{formatDate(item.date)}</td>
                    <td className="py-2 pr-3 text-dark-800 dark:text-dark-200">{t(`investments.types.${item.type}`)}</td>
                    <td className="py-2 pr-3 text-dark-500 dark:text-dark-400">{item.loanName ?? '—'}</td>
                    <td className="py-2 pr-3 font-semibold text-dark-900 dark:text-primary-300">{formatCurrency(item.amount)}</td>
                    <td className="py-2 pr-3 text-dark-800 dark:text-dark-200">{formatCurrency(item.mainBalanceAfter)}</td>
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

const formatPercentValue = (value: number): string => `${value.toFixed(2)}%`;

function ProgressCard({
  title,
  value,
  helperText,
  percentage,
}: {
  title: string;
  value: string;
  helperText: string;
  percentage: number;
}) {
  return (
    <div className="p-5 border-l-4 border-primary-500 bg-white/30 dark:bg-dark-900/20">
      <h3 className="text-sm font-bold text-dark-700 dark:text-dark-300 mb-4">{title}</h3>
      <div className="mb-2 flex justify-between items-baseline gap-3">
        <span className="text-2xl font-black text-dark-900 dark:text-dark-100">{value}</span>
        <span className="text-xs font-semibold text-dark-400 dark:text-dark-500 text-right">{helperText}</span>
      </div>
      <div className="w-full bg-dark-100 dark:bg-dark-800 rounded-full h-2.5 overflow-hidden">
        <div
          className="bg-primary-500 h-2.5 rounded-full"
          style={{ width: `${Math.max(0, Math.min(100, percentage))}%` }}
        />
      </div>
    </div>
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
