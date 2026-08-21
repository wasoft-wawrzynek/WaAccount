import { useCallback, useEffect, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { getMortgageStats } from '../../../../../api/mortgage/endpoints';
import type { MortgageStats } from '../../../../../api/mortgage/models';
import type { ApiError } from '../../../../../api';
import { formatCurrency, formatDate } from '../../../shared/helpers';
import { AddOverpaymentModal } from '../../setup/overpayments/AddOverpaymentModal';
import { AppButton } from '../../../../../components/ui/AppButton';

interface Props {
  mortgageId: number;
}

const formatPercentValue = (value: number): string => `${value.toFixed(2)}%`;

export function OverviewView({ mortgageId }: Props) {
  const { t } = useTranslation();
  const tRef = useRef(t);
  tRef.current = t;
  const [stats, setStats] = useState<MortgageStats | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [showAddModal, setShowAddModal] = useState(false);

  const loadStats = useCallback(async () => {
    try {
      setLoading(true);
      setError('');
      const data = await getMortgageStats(mortgageId);
      setStats(data);
    } catch (err) {
      setError((err as ApiError).message || tRef.current('common.error'));
    } finally {
      setLoading(false);
    }
  }, [mortgageId]);

  useEffect(() => {
    loadStats();
  }, [loadStats]);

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

  if (error || !stats) {
    return (
      <section className="rounded-2xl border border-red-300/70 dark:border-red-500/30 bg-red-50/60 dark:bg-red-950/20 px-4 py-3 flex items-center gap-3">
        <p className="text-sm text-red-700 dark:text-red-300">{error || t('common.error')}</p>
        <button
          type="button"
          onClick={loadStats}
          className="ml-auto text-sm font-semibold text-red-700 dark:text-red-300 underline underline-offset-2 hover:text-red-800 dark:hover:text-red-200"
        >
          {t('common.retry')}
        </button>
      </section>
    );
  }

  return (
    <section className="space-y-6">
      <header className="flex flex-col md:flex-row gap-4 justify-between items-start md:items-end p-5 md:p-6 rounded-2xl border border-primary-200/70 dark:border-primary-900/40 bg-gradient-to-br from-primary-50/60 to-white/30 dark:from-dark-800/80 dark:to-dark-900/60">
        <div>
          <h2 className="text-[11px] font-black uppercase tracking-[0.2em] text-primary-700 dark:text-primary-400 mb-1">
            {t('mortgage.overview.balance')}
          </h2>
          <div className="text-3xl md:text-4xl font-extrabold tracking-tight text-dark-900 dark:text-dark-100">
            {formatCurrency(stats.currentBalance)}
          </div>
        </div>
      </header>

      {/* Progress Section */}
      <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
        <div className="p-5 rounded-2xl border border-dark-200/70 dark:border-dark-700/80 bg-white/50 dark:bg-dark-900/30">
          <h3 className="text-sm font-bold text-dark-700 dark:text-dark-300 mb-4">{t('mortgage.overview.progress.installments')}</h3>
          <div className="mb-2 flex justify-between items-baseline">
            <span className="text-2xl font-black text-dark-900 dark:text-dark-100">{formatPercentValue(stats.progress.installments.percentage)}</span>
            <span className="text-xs font-semibold text-dark-400 dark:text-dark-500">
              {t('mortgage.overview.progress.installmentsCount', { paid: stats.progress.installments.paid, total: stats.progress.installments.total })}
            </span>
          </div>
          <div className="w-full bg-dark-100 dark:bg-dark-800 rounded-full h-2.5 overflow-hidden">
            <div className="bg-primary-500 h-2.5 rounded-full" style={{ width: `${Math.min(100, stats.progress.installments.percentage)}%` }} />
          </div>
        </div>

        <div className="p-5 rounded-2xl border border-dark-200/70 dark:border-dark-700/80 bg-white/50 dark:bg-dark-900/30">
          <h3 className="text-sm font-bold text-dark-700 dark:text-dark-300 mb-4">{t('mortgage.overview.progress.principal')}</h3>
          <div className="mb-2 flex justify-between items-baseline">
            <span className="text-2xl font-black text-dark-900 dark:text-dark-100">{formatPercentValue(stats.progress.principal.percentage)}</span>
            <span className="text-xs font-semibold text-dark-400 dark:text-dark-500">
              {t('mortgage.overview.progress.principalAmount', { paid: formatCurrency(stats.progress.principal.paid), total: formatCurrency(stats.progress.principal.total) })}
            </span>
          </div>
          <div className="w-full bg-dark-100 dark:bg-dark-800 rounded-full h-2.5 overflow-hidden">
            <div className="bg-primary-500 h-2.5 rounded-full" style={{ width: `${Math.min(100, stats.progress.principal.percentage)}%` }} />
          </div>
        </div>
      </div>

      <div className="grid grid-cols-1 xl:grid-cols-3 gap-4">
        {/* Next Installment */}
        <div className="p-5 rounded-2xl border border-dark-200/70 dark:border-dark-700/80 bg-white/50 dark:bg-dark-900/30 xl:col-span-1">
          <h3 className="text-[11px] font-black uppercase tracking-[0.2em] text-dark-500 dark:text-dark-400 mb-4">
            {t('mortgage.overview.nextInstallment.title')}
          </h3>
          
          <div className="space-y-4">
            <div>
              <p className="text-xs font-semibold text-dark-500 dark:text-dark-400 mb-1">{t('mortgage.overview.nextInstallment.date')}</p>
              {stats.nextInstallment.date && stats.nextInstallment.daysLeft !== null ? (
                <div className="flex items-baseline gap-2">
                  <p className="text-lg font-bold text-dark-900 dark:text-dark-100">{formatDate(stats.nextInstallment.date)}</p>
                  <p className="text-xs font-semibold text-dark-500 dark:text-dark-400">
                    {stats.nextInstallment.daysLeft === 0 
                      ? t('mortgage.overview.nextInstallment.today')
                      : stats.nextInstallment.daysLeft === 1
                        ? t('mortgage.overview.nextInstallment.inOneDay')
                        : t('mortgage.overview.nextInstallment.inDays', { count: stats.nextInstallment.daysLeft, days: stats.nextInstallment.daysLeft })}
                  </p>
                </div>
              ) : (
                <p className="text-lg font-bold text-dark-900 dark:text-dark-100">-</p>
              )}
            </div>

            <div>
              <p className="text-xs font-semibold text-dark-500 dark:text-dark-400 mb-1">{t('mortgage.overview.nextInstallment.amount')}</p>
              <p className="text-lg font-bold text-dark-900 dark:text-dark-100">{formatCurrency(stats.nextInstallment.amount)}</p>
            </div>
            
            <div>
              <p className="text-xs font-semibold text-dark-500 dark:text-dark-400 mb-1">{t('mortgage.overview.nextInstallment.suggestedOverpayment')}</p>
              {stats.nextInstallment.suggestedOverpayment !== null ? (
                <div className="flex items-center gap-3">
                  <p className="text-lg font-bold text-primary-600 dark:text-primary-400">
                    {formatCurrency(stats.nextInstallment.suggestedOverpayment)}
                  </p>
                  <AppButton 
                    variant="softPrimary"
                    size="sm"
                    onClick={() => setShowAddModal(true)}
                    disabled={stats.nextInstallment.overpaymentRegistered}
                  >
                    {stats.nextInstallment.overpaymentRegistered ? t('common.added') : t('common.add')}
                  </AppButton>
                </div>
              ) : (
                <p className="text-sm font-medium text-dark-400 dark:text-dark-500 italic">
                  {t('mortgage.overview.nextInstallment.noSuggestion')}
                </p>
              )}
            </div>
          </div>
        </div>

        {/* Payments To Date */}
        <div className="p-5 rounded-2xl border border-dark-200/70 dark:border-dark-700/80 bg-white/50 dark:bg-dark-900/30 xl:col-span-1 flex flex-col">
          <h3 className="text-[11px] font-black uppercase tracking-[0.2em] text-dark-500 dark:text-dark-400 mb-4">
            {t('mortgage.overview.paymentsToDate.title')}
          </h3>
          
          <div className="flex-1 flex flex-col">
            <div className="space-y-3 flex-1">
              <div className="flex justify-between items-center text-sm">
                <span className="font-semibold text-dark-600 dark:text-dark-300">{t('mortgage.overview.paymentsToDate.installments')}</span>
                <span className="font-bold text-dark-900 dark:text-dark-100">{formatCurrency(stats.paymentsToDate.installments.total)}</span>
              </div>
              <div className="flex justify-between items-center text-sm">
                <span className="font-semibold text-dark-600 dark:text-dark-300">{t('mortgage.overview.paymentsToDate.overpayments')}</span>
                <span className="font-bold text-dark-900 dark:text-dark-100">{formatCurrency(stats.paymentsToDate.overpayments.total)}</span>
              </div>
            </div>

            <div className="pt-3 mt-3 border-t border-dark-200/50 dark:border-dark-700/50">
              <div className="flex justify-between items-center mb-3">
                <span className="font-bold text-dark-800 dark:text-dark-200">{t('mortgage.overview.paymentsToDate.total')}</span>
                <span className="font-black text-lg text-primary-600 dark:text-primary-400">
                  {formatCurrency(stats.paymentsToDate.installments.total + stats.paymentsToDate.overpayments.total)}
                </span>
              </div>
              
              <div className="grid grid-cols-2 gap-2 text-xs">
                <div className="bg-dark-100/50 dark:bg-dark-800/50 p-2.5 rounded-lg border border-dark-200/30 dark:border-dark-700/30">
                  <p className="text-dark-500 dark:text-dark-400 mb-1 font-semibold">{t('mortgage.overview.paymentsToDate.principal')}</p>
                  <p className="font-bold text-dark-800 dark:text-dark-200 text-sm">{formatCurrency(stats.paymentsToDate.installments.principal + stats.paymentsToDate.overpayments.principal)}</p>
                </div>
                <div className="bg-dark-100/50 dark:bg-dark-800/50 p-2.5 rounded-lg border border-dark-200/30 dark:border-dark-700/30">
                  <p className="text-dark-500 dark:text-dark-400 mb-1 font-semibold">{t('mortgage.overview.paymentsToDate.interest')}</p>
                  <p className="font-bold text-dark-800 dark:text-dark-200 text-sm">{formatCurrency(stats.paymentsToDate.installments.interest + stats.paymentsToDate.overpayments.interest)}</p>
                </div>
              </div>
            </div>
          </div>
        </div>

        {/* Estimates */}
        <div className="p-5 rounded-2xl border border-dark-200/70 dark:border-dark-700/80 bg-white/50 dark:bg-dark-900/30 xl:col-span-1 flex flex-col">
          <h3 className="text-[11px] font-black uppercase tracking-[0.2em] text-dark-500 dark:text-dark-400 mb-4">
            {t('mortgage.overview.estimates.title')}
          </h3>
          
          {!stats.estimates ? (
            <p className="text-sm text-dark-500 dark:text-dark-400 italic">
              {t('mortgage.overview.estimates.noData')}
            </p>
          ) : (
            <div className="flex-1 flex flex-col">
              <div className="space-y-3 flex-1 mb-4">
                {stats.estimates.milestones.map((milestone, index) => (
                  <div key={index} className="flex justify-between items-center text-xs">
                    <span className="font-medium text-dark-500 dark:text-dark-400">
                      {t('mortgage.overview.estimates.milestone', { amount: formatCurrency(milestone.thresholdAmount) })}
                    </span>
                    <span className="font-semibold text-dark-700 dark:text-dark-300">
                      {formatDate(milestone.crossedOn)}
                    </span>
                  </div>
                ))}
              </div>
              
              <div className="flex justify-between items-center pt-3 border-t border-dark-200/50 dark:border-dark-700/50">
                <span className="font-bold text-dark-800 dark:text-dark-200">{t('mortgage.overview.estimates.payoffDate')}</span>
                <span className="font-black text-lg text-primary-600 dark:text-primary-400">
                  {stats.estimates.finalPayoffDate ? formatDate(stats.estimates.finalPayoffDate) : '-'}
                </span>
              </div>
            </div>
          )}
        </div>
      </div>

      {showAddModal && stats.nextInstallment.date !== null && stats.nextInstallment.suggestedOverpayment !== null && (
        <AddOverpaymentModal
          mortgageId={mortgageId}
          initialDate={stats.nextInstallment.date.slice(0, 10)}
          initialAmount={stats.nextInstallment.suggestedOverpayment.toString()}
          onSuccess={() => { setShowAddModal(false); loadStats(); }}
          onCancel={() => setShowAddModal(false)}
        />
      )}
    </section>
  );
}
