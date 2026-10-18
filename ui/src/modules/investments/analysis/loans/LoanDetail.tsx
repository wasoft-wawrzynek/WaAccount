import { useState, useEffect, useCallback } from 'react';
import { useTranslation } from 'react-i18next';
import { getLoanDetail } from '../../../../api/investments/endpoints';
import type { SelfLoanDto, SelfLoanDetailDto } from '../../../../api/investments/models';
import { formatPln, formatDate } from '../../shared/helpers';

interface Props {
  loan: SelfLoanDto;
  onBack: () => void;
  onUpdated: () => void;
}

export function LoanDetail({ loan: initialLoan, onBack }: Props) {
  const { t } = useTranslation();
  const [detail, setDetail] = useState<SelfLoanDetailDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const load = useCallback(async () => {
    try {
      setLoading(true);
      const data = await getLoanDetail(initialLoan.id);
      setDetail(data);
    } catch {
      setError(t('common.error'));
    } finally {
      setLoading(false);
    }
  }, [initialLoan.id, t]);

  useEffect(() => { load(); }, [load]);

  const currentLoan = detail?.loan ?? initialLoan;

  return (
    <div className="space-y-6">
      <div className="flex items-center gap-4">
        <button type="button" onClick={onBack} className="rounded-xl border border-light-300 px-4 py-2 text-sm font-bold text-dark-700 hover:bg-light-100 dark:border-dark-600 dark:text-gray-300 dark:hover:bg-dark-800">← {t('investments.back')}</button>
        <div>
          <h2 className="text-2xl font-black text-dark-900 dark:text-white">{currentLoan.name}</h2>
          <p className={`text-lg font-black tabular-nums ${currentLoan.currentBalance > 0 ? 'text-red-600 dark:text-red-400' : 'text-dark-900 dark:text-white'}`}>{formatPln(currentLoan.currentBalance)}</p>
          <p className="text-xs text-light-500 dark:text-gray-500">{t('investments.loans.rate', { rate: currentLoan.interestRatePercent })}</p>
        </div>
      </div>

      {error && <p className="text-sm text-red-600 dark:text-red-400">{error}</p>}

      {loading ? <p className="text-sm text-light-500">{t('common.processing')}</p> :
      !detail?.transactions.length ? <p className="text-sm text-light-500">{t('investments.loans.noTransactions')}</p> :
      <div className="overflow-x-auto rounded-lg border border-light-200 dark:border-dark-700">
        <table className="w-full text-sm">
          <thead className="bg-light-50 dark:bg-dark-900/50">
            <tr>
              <th className="px-4 py-2.5 text-left font-bold text-dark-700 dark:text-gray-300">{t('investments.transactions.date')}</th>
              <th className="px-4 py-2.5 text-right font-bold text-dark-700 dark:text-gray-300">{t('investments.transactions.amount')}</th>
              <th className="px-4 py-2.5 text-left font-bold text-dark-700 dark:text-gray-300">{t('investments.transactions.note')}</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-light-100 dark:divide-dark-800">
            {detail.transactions.map(tx => (
              <tr key={tx.id} className="hover:bg-light-50/50 dark:hover:bg-dark-800/30">
                <td className="px-4 py-2.5 tabular-nums text-dark-700 dark:text-gray-300">{formatDate(tx.date)}</td>
                <td className={`px-4 py-2.5 text-right tabular-nums font-bold ${tx.amount > 0 ? 'text-red-600 dark:text-red-400' : 'text-green-600 dark:text-green-400'}`}>{tx.amount > 0 ? '+' : ''}{formatPln(tx.amount)}</td>
                <td className="px-4 py-2.5 text-light-500 dark:text-gray-500">{tx.note ?? ''}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>}
    </div>
  );
}
