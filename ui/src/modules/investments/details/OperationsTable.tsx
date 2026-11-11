import { useTranslation } from 'react-i18next';
import { InvestmentOperationType, type OperationItem } from '../../../api/investments/models';
import { IconButton } from '../../../components/ui/IconButton';
import { MAIN_CURRENCY_CODE, normalizeCurrencyCode } from '../currency';
import { getOperationTypeName } from '../enumLabels';
import { formatCurrency, formatDate } from '../helpers';

interface Props {
  operations: OperationItem[];
  canManage: boolean;
  busy: boolean;
  onEditOperation: (operation: OperationItem) => void;
  onDeleteOperation: (operation: OperationItem) => void;
}

function formatOperationAmount(item: OperationItem): string {
  if (item.type === InvestmentOperationType.ExternalFlow) {
    const isDeposit = !!item.destinationAccount && !item.sourceAccount;
    const isWithdrawal = !!item.sourceAccount && !item.destinationAccount;

    if (isDeposit && item.destinationAmount !== null) {
      const destinationCurrencyCode = normalizeCurrencyCode(item.destinationAccount?.currencyCode);
      return `${formatCurrency(item.amount, MAIN_CURRENCY_CODE)} -> ${formatCurrency(item.destinationAmount, destinationCurrencyCode)}`;
    }

    if (isWithdrawal && item.destinationAmount !== null) {
      const sourceCurrencyCode = normalizeCurrencyCode(item.sourceAccount?.currencyCode);
      return `${formatCurrency(item.destinationAmount, sourceCurrencyCode)} -> ${formatCurrency(item.amount, MAIN_CURRENCY_CODE)}`;
    }

    if (isDeposit) {
      return `+${formatCurrency(item.amount, MAIN_CURRENCY_CODE)}`;
    }

    if (isWithdrawal) {
      return `-${formatCurrency(item.amount, MAIN_CURRENCY_CODE)}`;
    }

    return formatCurrency(item.amount, MAIN_CURRENCY_CODE);
  }

  if (item.destinationAmount !== null) {
    const sourceCurrencyCode = normalizeCurrencyCode(item.sourceAccount?.currencyCode);
    const destinationCurrencyCode = normalizeCurrencyCode(item.destinationAccount?.currencyCode);
    return `${formatCurrency(item.amount, sourceCurrencyCode)} -> ${formatCurrency(item.destinationAmount, destinationCurrencyCode)}`;
  }

  const amountCurrencyCode = normalizeCurrencyCode(item.destinationAccount?.currencyCode ?? item.sourceAccount?.currencyCode);
  return formatCurrency(item.amount, amountCurrencyCode);
}

export function OperationsTable({ operations, canManage, busy, onEditOperation, onDeleteOperation }: Props) {
  const { t } = useTranslation();

  if (operations.length === 0) {
    return <p className="text-sm text-light-600 dark:text-gray-400 italic">{t('investments.detail.noOperations')}</p>;
  }

  return (
    <div className="overflow-x-auto">
      <table className="min-w-full text-sm">
        <thead>
          <tr className="text-left text-light-600 dark:text-gray-400 border-b border-primary-600/15 dark:border-primary-500/15">
            <th className="py-2 pr-3">{t('investments.analysis.table.date')}</th>
            <th className="py-2 pr-3">{t('investments.analysis.table.type')}</th>
            <th className="py-2 pr-3">{t('investments.analysis.table.sourceAccount')}</th>
            <th className="py-2 pr-3">{t('investments.analysis.table.destinationAccount')}</th>
            <th className="py-2 pr-3">{t('investments.analysis.table.amount')}</th>
            {canManage ? <th className="py-2 pr-3"></th> : null}
          </tr>
        </thead>
        <tbody>
          {operations.map((item) => (
            <tr key={item.id} className="border-b border-primary-600/10 dark:border-primary-500/10">
              <td className="py-2 pr-3 text-dark-800 dark:text-gray-200">{formatDate(item.date)}</td>
              <td className="py-2 pr-3 text-dark-800 dark:text-gray-200">{t(`investments.types.${getOperationTypeName(item.type)}`)}</td>
              <td className="py-2 pr-3 text-light-700 dark:text-gray-300">{item.sourceAccount?.name ?? '—'}</td>
              <td className="py-2 pr-3 text-light-700 dark:text-gray-300">{item.destinationAccount?.name ?? '—'}</td>
              <td className="py-2 pr-3 font-semibold text-dark-900 dark:text-primary-300">{formatOperationAmount(item)}</td>
              {canManage ? (
                <td className="py-2 pr-3">
                  <div className="flex items-center gap-2 justify-end">
                    <IconButton
                      variant="default"
                      size="sm"
                      onClick={() => onEditOperation(item)}
                      aria-label={t('common.edit')}
                      title={t('common.edit')}
                    >
                      <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                        <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M16.862 3.487a2.25 2.25 0 113.182 3.182L8.25 18.463 3 21l2.537-5.25L16.862 3.487z" />
                      </svg>
                    </IconButton>
                    <IconButton
                      variant="danger"
                      size="sm"
                      onClick={() => onDeleteOperation(item)}
                      disabled={busy}
                      aria-label={t('common.delete')}
                      title={t('common.delete')}
                    >
                      <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                        <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M19 7l-.867 12.142A2 2 0 0116.138 21H7.862a2 2 0 01-1.995-1.858L5 7m5 4v6m4-6v6m1-10V4a1 1 0 00-1-1h-4a1 1 0 00-1 1v3M4 7h16" />
                      </svg>
                    </IconButton>
                  </div>
                </td>
              ) : null}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
