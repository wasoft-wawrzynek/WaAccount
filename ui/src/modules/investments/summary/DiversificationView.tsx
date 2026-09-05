import { useState, useEffect } from 'react';
import { useTranslation } from 'react-i18next';
import { getDiversification } from '../../../api/investments/endpoints';
import type { DiversificationDto } from '../../../api/investments/models';
import { formatPln, ACCOUNT_TYPE_LABELS, LIQUIDITY_TYPE_LABELS } from '../shared/helpers';

function BreakdownBar({ percentage }: { percentage: number }) {
  return (
    <div className="mt-1 h-1.5 w-full rounded-full bg-light-200 dark:bg-dark-700">
      <div className="h-full rounded-full bg-primary-500" style={{ width: `${Math.min(percentage, 100)}%` }} />
    </div>
  );
}

function BreakdownTable({ title, rows }: { title: string; rows: { label: string; valuePln: number; percentage: number }[] }) {
  const { t } = useTranslation();
  return (
    <div className="rounded-2xl border border-light-200 bg-white/80 p-5 dark:border-dark-700 dark:bg-dark-800/80">
      <p className="mb-4 text-xs font-black uppercase tracking-widest text-light-500 dark:text-gray-500">{title}</p>
      <div className="space-y-3">
        {rows.map(row => (
          <div key={row.label}>
            <div className="flex items-center justify-between gap-2">
              <span className="text-sm font-bold text-dark-900 dark:text-white">{row.label}</span>
              <span className="tabular-nums text-sm text-dark-700 dark:text-gray-300">{formatPln(row.valuePln)}</span>
            </div>
            <div className="flex items-center gap-2">
              <BreakdownBar percentage={row.percentage} />
              <span className="w-14 shrink-0 text-right text-xs tabular-nums text-light-500 dark:text-gray-500">{row.percentage.toFixed(1)}%</span>
            </div>
          </div>
        ))}
      </div>
    </div>
  );
}

export function DiversificationView() {
  const { t } = useTranslation();
  const [data, setData] = useState<DiversificationDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    getDiversification()
      .then(setData)
      .catch(() => setError(t('common.error')))
      .finally(() => setLoading(false));
  }, [t]);

  if (loading) return <p className="text-sm text-light-500">{t('common.processing')}</p>;
  if (error) return <p className="text-sm text-red-600 dark:text-red-400">{error}</p>;
  if (!data) return null;

  const plnPct = data.totalValuePln > 0 ? (data.plnValuePln / data.totalValuePln) * 100 : 0;
  const foreignPct = data.totalValuePln > 0 ? (data.foreignValuePln / data.totalValuePln) * 100 : 0;

  return (
    <div className="space-y-6">
      <div className="grid grid-cols-2 gap-4">
        <div className="rounded-2xl border border-primary-600/20 bg-white/80 p-5 dark:border-primary-500/20 dark:bg-dark-800/80">
          <p className="text-xs font-black uppercase tracking-widest text-light-500 dark:text-gray-500">{t('investments.diversification.pln')}</p>
          <p className="mt-2 text-2xl font-black tabular-nums text-dark-900 dark:text-white">{formatPln(data.plnValuePln)}</p>
          <BreakdownBar percentage={plnPct} />
          <p className="mt-1 text-xs tabular-nums text-light-500 dark:text-gray-500">{plnPct.toFixed(1)}%</p>
        </div>
        <div className="rounded-2xl border border-primary-600/20 bg-white/80 p-5 dark:border-primary-500/20 dark:bg-dark-800/80">
          <p className="text-xs font-black uppercase tracking-widest text-light-500 dark:text-gray-500">{t('investments.diversification.foreign')}</p>
          <p className="mt-2 text-2xl font-black tabular-nums text-dark-900 dark:text-white">{formatPln(data.foreignValuePln)}</p>
          <BreakdownBar percentage={foreignPct} />
          <p className="mt-1 text-xs tabular-nums text-light-500 dark:text-gray-500">{foreignPct.toFixed(1)}%</p>
        </div>
      </div>

      <div className="grid gap-4 sm:grid-cols-3">
        <BreakdownTable
          title={t('investments.diversification.byCurrency')}
          rows={data.byCurrency.map(r => ({ label: r.currency, valuePln: r.valuePln, percentage: r.percentage }))}
        />
        <BreakdownTable
          title={t('investments.diversification.byType')}
          rows={data.byType.map(r => ({ label: ACCOUNT_TYPE_LABELS[r.accountType] ?? r.accountType, valuePln: r.valuePln, percentage: r.percentage }))}
        />
        <BreakdownTable
          title={t('investments.diversification.byLiquidity')}
          rows={data.byLiquidity.map(r => ({ label: LIQUIDITY_TYPE_LABELS[r.liquidityType] ?? r.liquidityType, valuePln: r.valuePln, percentage: r.percentage }))}
        />
      </div>
    </div>
  );
}
