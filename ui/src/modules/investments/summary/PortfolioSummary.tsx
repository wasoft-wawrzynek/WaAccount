import { useState, useEffect } from 'react';
import { useTranslation } from 'react-i18next';
import { getPortfolioSummary } from '../../../api/investments/endpoints';
import type { PortfolioSummaryDto } from '../../../api/investments/models';
import { formatPln, formatForeign, ACCOUNT_TYPE_LABELS, LIQUIDITY_TYPE_LABELS } from '../shared/helpers';

export function PortfolioSummary() {
  const { t } = useTranslation();
  const [data, setData] = useState<PortfolioSummaryDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    getPortfolioSummary()
      .then(setData)
      .catch(() => setError(t('common.error')))
      .finally(() => setLoading(false));
  }, [t]);

  if (loading) return <p className="text-sm text-light-500">{t('common.processing')}</p>;
  if (error) return <p className="text-sm text-red-600 dark:text-red-400">{error}</p>;
  if (!data) return null;

  return (
    <div className="space-y-6">
      <div className="rounded-2xl border border-primary-600/20 bg-white/80 p-6 shadow-lg dark:border-primary-500/20 dark:bg-dark-800/80">
        <p className="text-xs font-black uppercase tracking-widest text-light-500 dark:text-gray-500">{t('investments.summary.totalValue')}</p>
        <p className="mt-2 text-4xl font-black tabular-nums text-dark-900 dark:text-white">{formatPln(data.totalValuePln)}</p>
      </div>

      <div className="overflow-x-auto rounded-2xl border border-light-200 dark:border-dark-700">
        <table className="w-full text-sm">
          <thead className="bg-light-50 dark:bg-dark-900/50">
            <tr>
              <th className="px-4 py-2.5 text-left font-bold text-dark-700 dark:text-gray-300">{t('investments.accounts.name')}</th>
              <th className="px-4 py-2.5 text-left font-bold text-dark-700 dark:text-gray-300">{t('investments.accounts.accountType')}</th>
              <th className="px-4 py-2.5 text-left font-bold text-dark-700 dark:text-gray-300">{t('investments.accounts.liquidityType')}</th>
              <th className="px-4 py-2.5 text-right font-bold text-dark-700 dark:text-gray-300">PLN</th>
              <th className="px-4 py-2.5 text-right font-bold text-dark-700 dark:text-gray-300">{t('investments.summary.share')}</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-light-100 dark:divide-dark-800">
            {data.accounts.map(a => (
              <tr key={a.id} className="hover:bg-light-50/50 dark:hover:bg-dark-800/30">
                <td className="px-4 py-2.5">
                  <p className="font-bold text-dark-900 dark:text-white">{a.name}</p>
                  {a.currentValueForeign != null && (
                    <p className="text-xs text-light-500 dark:text-gray-500">{formatForeign(a.currentValueForeign, a.currency)}</p>
                  )}
                </td>
                <td className="px-4 py-2.5 text-dark-700 dark:text-gray-300">{ACCOUNT_TYPE_LABELS[a.accountType] ?? a.accountType}</td>
                <td className="px-4 py-2.5 text-dark-700 dark:text-gray-300">{LIQUIDITY_TYPE_LABELS[a.liquidityType] ?? a.liquidityType}</td>
                <td className="px-4 py-2.5 text-right tabular-nums font-bold text-dark-900 dark:text-white">{formatPln(a.currentValuePln)}</td>
                <td className="px-4 py-2.5 text-right tabular-nums text-light-500 dark:text-gray-400">
                  {data.totalValuePln > 0 ? `${((a.currentValuePln / data.totalValuePln) * 100).toFixed(1)}%` : '—'}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}
