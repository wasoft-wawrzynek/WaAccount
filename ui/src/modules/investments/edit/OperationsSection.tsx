import { useTranslation } from 'react-i18next';
import type { OperationItem } from '../../../api/investments/models';
import { IconButton } from '../../../components/ui/IconButton';
import { formatCurrency, formatDate } from '../helpers';

interface Props {
  operations: OperationItem[];
  saving: boolean;
  onEditOperation: (operation: OperationItem) => void;
  onDeleteOperation: (operation: OperationItem) => void;
}

export function OperationsSection({
  operations,
  saving,
  onEditOperation,
  onDeleteOperation,
}: Props) {
  const { t } = useTranslation();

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
    <section className="rounded-2xl border border-primary-600/20 dark:border-primary-500/20 bg-white/60 dark:bg-dark-800/60 backdrop-blur-sm p-4 sm:p-5 space-y-4">
      <h3 className="text-lg font-bold text-dark-900 dark:text-white">{t('investments.edit.operationsTitle')}</h3>

      {operations.length === 0 ? (
        <p className="text-sm text-light-600 dark:text-gray-400">{t('investments.analysis.noHistory')}</p>
      ) : (
        <div className="overflow-x-auto">
          <table className="min-w-full text-sm">
            <thead>
              <tr className="text-left text-light-600 dark:text-gray-400 border-b border-primary-600/15 dark:border-primary-500/15">
                <th className="py-2 pr-3">{t('investments.analysis.table.date')}</th>
                <th className="py-2 pr-3">{t('investments.analysis.table.type')}</th>
                <th className="py-2 pr-3">{t('investments.analysis.table.sourceAccount')}</th>
                <th className="py-2 pr-3">{t('investments.analysis.table.destinationAccount')}</th>
                <th className="py-2 pr-3">{t('investments.analysis.table.amount')}</th>
                <th className="py-2 pr-3"></th>
              </tr>
            </thead>
            <tbody>
              {operations.map((item) => (
                <tr key={item.id} className="border-b border-primary-600/10 dark:border-primary-500/10">
                  <td className="py-2 pr-3 text-dark-800 dark:text-gray-200">{formatDate(item.date)}</td>
                  <td className="py-2 pr-3 text-dark-800 dark:text-gray-200">{t(`investments.types.${item.type}`)}</td>
                  <td className="py-2 pr-3 text-light-700 dark:text-gray-300">{item.sourceAccountName ?? '—'}</td>
                  <td className="py-2 pr-3 text-light-700 dark:text-gray-300">{item.destinationAccountName ?? '—'}</td>
                  <td className="py-2 pr-3 font-semibold text-dark-900 dark:text-primary-300">{formatOperationAmount(item)}</td>
                  <td className="py-2 pr-3">
                    <div className="flex items-center gap-2 justify-end">
                      <button type="button" onClick={() => onEditOperation(item)} className="text-xs font-bold text-primary-700 dark:text-primary-300">{t('common.edit')}</button>
                      <IconButton
                        variant="danger"
                        size="sm"
                        onClick={() => onDeleteOperation(item)}
                        disabled={saving}
                        aria-label={t('common.delete')}
                        title={t('common.delete')}
                      >
                        <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                          <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M19 7l-.867 12.142A2 2 0 0116.138 21H7.862a2 2 0 01-1.995-1.858L5 7m5 4v6m4-6v6m1-10V4a1 1 0 00-1-1h-4a1 1 0 00-1 1v3M4 7h16" />
                        </svg>
                      </IconButton>
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </section>
  );
}
