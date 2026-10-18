import { useState, useEffect } from 'react';
import { useTranslation } from 'react-i18next';
import { getProfitability } from '../../../../api/investments/endpoints';
import type { ProfitabilityDto } from '../../../../api/investments/models';
import { formatPln, formatPercent } from '../../shared/helpers';

export function ProfitabilityView() {
  const { t } = useTranslation();
  const [data, setData] = useState<ProfitabilityDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    getProfitability()
      .then(setData)
      .catch(() => setError(t('common.error')))
      .finally(() => setLoading(false));
  }, [t]);

  if (loading) return <p className="text-sm text-light-500">{t('common.processing')}</p>;
  if (error) return <p className="text-sm text-red-600 dark:text-red-400">{error}</p>;
  if (!data) return null;

  const accountsWithData = data.accounts.filter(a => a.yearlyResults.length > 0);

  if (accountsWithData.length === 0) {
    return <p className="text-sm text-light-500 dark:text-gray-400">{t('investments.profitability.noData')}</p>;
  }

  return (
    <div className="space-y-8">
      {accountsWithData.map(account => (
        <div key={account.accountId}>
          <h3 className="mb-3 text-base font-black text-dark-900 dark:text-white">
            {account.accountName} <span className="text-xs font-bold text-light-500 dark:text-gray-500">({account.currency})</span>
          </h3>
          <div className="overflow-x-auto rounded-lg border border-light-200 dark:border-dark-700">
            <table className="w-full text-sm">
              <thead className="bg-light-50 dark:bg-dark-900/50">
                <tr>
                  <th className="px-4 py-2.5 text-left font-bold text-dark-700 dark:text-gray-300">{t('investments.profitability.year')}</th>
                  <th className="px-4 py-2.5 text-right font-bold text-dark-700 dark:text-gray-300">{t('investments.profitability.startValue')}</th>
                  <th className="px-4 py-2.5 text-right font-bold text-dark-700 dark:text-gray-300">{t('investments.profitability.netInvested')}</th>
                  <th className="px-4 py-2.5 text-right font-bold text-dark-700 dark:text-gray-300">{t('investments.profitability.endValue')}</th>
                  <th className="px-4 py-2.5 text-right font-bold text-dark-700 dark:text-gray-300">{t('investments.profitability.gainLoss')}</th>
                  <th className="px-4 py-2.5 text-right font-bold text-dark-700 dark:text-gray-300">{t('investments.profitability.return')}</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-light-100 dark:divide-dark-800">
                {account.yearlyResults.map(yr => (
                  <tr key={yr.year} className="hover:bg-light-50/50 dark:hover:bg-dark-800/30">
                    <td className="px-4 py-2.5 font-bold text-dark-900 dark:text-white">{yr.year}</td>
                    <td className="px-4 py-2.5 text-right tabular-nums text-dark-700 dark:text-gray-300">{formatPln(yr.startValuePln)}</td>
                    <td className="px-4 py-2.5 text-right tabular-nums text-dark-700 dark:text-gray-300">{formatPln(yr.netInvestedPln)}</td>
                    <td className="px-4 py-2.5 text-right tabular-nums font-bold text-dark-900 dark:text-white">{formatPln(yr.endValuePln)}</td>
                    <td className={`px-4 py-2.5 text-right tabular-nums font-bold ${yr.gainLossPln >= 0 ? 'text-green-600 dark:text-green-400' : 'text-red-600 dark:text-red-400'}`}>
                      {yr.gainLossPln >= 0 ? '+' : ''}{formatPln(yr.gainLossPln)}
                    </td>
                    <td className={`px-4 py-2.5 text-right tabular-nums font-black ${yr.returnPercent == null ? 'text-light-500' : yr.returnPercent >= 0 ? 'text-green-600 dark:text-green-400' : 'text-red-600 dark:text-red-400'}`}>
                      {formatPercent(yr.returnPercent)}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      ))}
    </div>
  );
}
