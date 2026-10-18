import { useEffect, useState } from 'react';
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

  useEffect(() => {
    const load = async () => {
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
    };

    load();
  }, [refreshToken, t]);

  if (loading) {
    return <div className="text-sm font-semibold text-light-600 dark:text-gray-300">{t('common.loading')}</div>;
  }

  if (error) {
    return (
      <div className="rounded-xl border border-red-400/40 bg-red-500/10 px-4 py-3 text-sm text-red-700 dark:text-red-300">
        {error}
      </div>
    );
  }

  if (!summary) {
    return null;
  }

  return (
    <div className="space-y-6">
      <div className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-4">
        <StatCard title={t('investments.analysis.cards.mainBalance')} value={formatCurrency(summary.mainBalance)} />
        <StatCard title={t('investments.analysis.cards.totalDeposited')} value={formatCurrency(summary.totalDeposited)} />
        <StatCard title={t('investments.analysis.cards.totalInLoans')} value={formatCurrency(summary.totalInLoans)} />
        <StatCard title={t('investments.analysis.cards.activeLoans')} value={`${summary.activeLoans} / ${summary.totalLoans}`} />
      </div>

      <div className="rounded-2xl border border-primary-600/20 dark:border-primary-500/20 bg-white/60 dark:bg-dark-800/60 backdrop-blur-sm p-4 sm:p-5 space-y-3">
        <div className="flex items-center justify-between gap-3 flex-wrap">
          <h3 className="text-lg font-bold text-dark-900 dark:text-white">{t('investments.analysis.loansTitle')}</h3>
          <AppButton variant="primary" onClick={onOpenEdit}>{t('investments.analysis.manageButton')}</AppButton>
        </div>

        {loans.length === 0 ? (
          <p className="text-sm text-light-600 dark:text-gray-400">{t('investments.analysis.noLoans')}</p>
        ) : (
          <div className="grid gap-2">
            {loans.map((loan) => (
              <div key={loan.id} className="flex items-center justify-between gap-3 px-3 py-2 rounded-xl border border-primary-600/10 dark:border-primary-500/10">
                <div className="min-w-0">
                  <p className="font-semibold text-dark-900 dark:text-white truncate">{loan.name}</p>
                  <p className="text-xs text-light-600 dark:text-gray-400 truncate">{loan.purpose}</p>
                </div>
                <p className="font-bold text-dark-900 dark:text-primary-400">{formatCurrency(loan.balance)}</p>
              </div>
            ))}
          </div>
        )}
      </div>

      <div className="rounded-2xl border border-primary-600/20 dark:border-primary-500/20 bg-white/60 dark:bg-dark-800/60 backdrop-blur-sm p-4 sm:p-5 space-y-3">
        <h3 className="text-lg font-bold text-dark-900 dark:text-white">{t('investments.analysis.historyTitle')}</h3>

        {history.length === 0 ? (
          <p className="text-sm text-light-600 dark:text-gray-400">{t('investments.analysis.noHistory')}</p>
        ) : (
          <div className="overflow-x-auto">
            <table className="min-w-full text-sm">
              <thead>
                <tr className="text-left text-light-600 dark:text-gray-400 border-b border-primary-600/15 dark:border-primary-500/15">
                  <th className="py-2 pr-3">{t('investments.analysis.table.date')}</th>
                  <th className="py-2 pr-3">{t('investments.analysis.table.type')}</th>
                  <th className="py-2 pr-3">{t('investments.analysis.table.loan')}</th>
                  <th className="py-2 pr-3">{t('investments.analysis.table.amount')}</th>
                  <th className="py-2 pr-3">{t('investments.analysis.table.mainAfter')}</th>
                </tr>
              </thead>
              <tbody>
                {history.map((item) => (
                  <tr key={item.id} className="border-b border-primary-600/10 dark:border-primary-500/10">
                    <td className="py-2 pr-3 text-dark-800 dark:text-gray-200">{formatDate(item.date)}</td>
                    <td className="py-2 pr-3 text-dark-800 dark:text-gray-200">{t(`investments.types.${item.type}`)}</td>
                    <td className="py-2 pr-3 text-light-700 dark:text-gray-300">{item.loanName ?? '—'}</td>
                    <td className="py-2 pr-3 font-semibold text-dark-900 dark:text-primary-300">{formatCurrency(item.amount)}</td>
                    <td className="py-2 pr-3 text-dark-800 dark:text-gray-200">{formatCurrency(item.mainBalanceAfter)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>
    </div>
  );
}

function StatCard({ title, value }: { title: string; value: string }) {
  return (
    <div className="rounded-2xl border border-primary-600/20 dark:border-primary-500/20 bg-white/60 dark:bg-dark-800/60 backdrop-blur-sm p-4">
      <p className="text-xs uppercase tracking-wide font-bold text-light-600 dark:text-gray-400">{title}</p>
      <p className="mt-2 text-xl font-black text-dark-900 dark:text-primary-300">{value}</p>
    </div>
  );
}
