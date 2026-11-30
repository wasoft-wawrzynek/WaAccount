import { useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { getHolidayFundStatus } from '../../../api/index';
import type { HolidayFundCalculation } from '../../../api/index';
import { formatPln } from './helpers';

export function HolidayFundCard({ year, month }: { year: number; month: number }) {
  const { t } = useTranslation();
  // The result is tagged with the month it belongs to, so switching months shows the
  // loading state until that month's data arrives, without resetting state in the effect.
  const requestKey = `${year}-${month}`;
  const [result, setResult] = useState<{ key: string; fund: HolidayFundCalculation | null } | null>(null);

  useEffect(() => {
    let cancelled = false;
    const key = `${year}-${month}`;

    getHolidayFundStatus(year, month)
      .then((data) => {
        if (!cancelled) {
          setResult({ key, fund: data });
        }
      })
      .catch((err) => {
        if (!cancelled) {
          console.error("Failed to fetch holiday fund status", err);
          setResult({ key, fund: null });
        }
      });

    return () => { cancelled = true; };
  }, [year, month]);

  const loading = result?.key !== requestKey;
  const holidayFund = loading ? null : result.fund;

  if (loading) {
    return (
      <div className="bg-light-100/50 dark:bg-black/40 border-2 border-primary-600/20 dark:border-primary-500/20 rounded-2xl p-6 mt-6 flex justify-center items-center min-h-[160px]">
        <svg className="animate-spin h-8 w-8 text-primary-500" xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24">
          <circle className="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" strokeWidth="4"></circle>
          <path className="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4zm2 5.291A7.962 7.962 0 014 12H0c0 3.042 1.135 5.824 3 7.938l3-2.647z"></path>
        </svg>
      </div>
    );
  }

  if (!holidayFund) {
    return null;
  }

  return (
    <div className="bg-light-100/50 dark:bg-black/40 border-2 border-primary-600/20 dark:border-primary-500/20 rounded-2xl p-6 mt-6">
      <h3 className="font-bold text-dark-900 dark:text-white mb-4 text-lg">{t('invoices.status.holidayFund.title')}</h3>
      
      {/* Gross Summary Section */}
      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-4 text-sm">
        <InfoBlock label={t('invoices.status.holidayFund.expectedGross')} value={formatPln(holidayFund.baselineGrossIncome)} />
        <InfoBlock label={t('invoices.status.holidayFund.actualGross')} value={formatPln(holidayFund.currentGrossIncome)} />
        <InfoBlock 
          label={t('invoices.status.holidayFund.grossPercentage')} 
          value={`${holidayFund.grossIncomePercentage.toFixed(1)}%`} 
          highlight={holidayFund.grossIncomePercentage >= 100}
        />
      </div>

      <div className="mt-4 p-4 border-l-4 border-primary-500 bg-primary-50/30 dark:bg-primary-900/5">
        <div className="flex flex-col gap-2">
          <div className="flex items-center justify-between">
            <span className="font-medium text-dark-700 dark:text-gray-300">
              {holidayFund.fundActionAmount >= 0 
                ? t('invoices.status.holidayFund.actionDeposit') 
                : t('invoices.status.holidayFund.actionWithdraw')}
            </span>
            <span className={`font-bold text-lg ${holidayFund.fundActionAmount >= 0 ? 'text-green-600 dark:text-green-400' : 'text-amber-600 dark:text-amber-400'}`}>
              {formatPln(Math.abs(holidayFund.fundActionAmount))}
            </span>
          </div>
        </div>
      </div>
    </div>
  );
}

function InfoBlock({ label, value, highlight }: { label: string; value: string; highlight?: boolean }) {
  return (
    <div>
      <span className="text-dark-500 dark:text-gray-400">{label}</span>
      <p className={`font-bold text-base ${highlight === true ? 'text-green-600 dark:text-green-400' : highlight === false ? 'text-amber-600 dark:text-amber-400' : 'text-dark-900 dark:text-white'}`}>
        {value}
      </p>
    </div>
  );
}
