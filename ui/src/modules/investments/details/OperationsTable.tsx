import { useTranslation } from 'react-i18next';
import { InvestmentOperationType, type OperationItem } from '../../../api/investments/models';
import { IconButton } from '../../../components/ui/IconButton';
import { MAIN_CURRENCY_CODE, normalizeCurrencyCode } from '../currency';
import { getOperationTypeName } from '../enumLabels';
import {
  formatCurrency,
  formatDate,
  formatSignedCurrency,
  getSignedAmountClass,
} from '../helpers';

interface Props {
  operations: OperationItem[];
  canManage: boolean;
  busy: boolean;
  onEditOperation: (operation: OperationItem) => void;
  onDeleteOperation: (operation: OperationItem) => void;
}

type OperationDisplayType =
  | 'Deposit'
  | 'Withdrawal'
  | 'Transfer'
  | 'IncomeCredit'
  | 'MarketValuationAdjustment'
  | 'LoanInterestAccrual';

export function OperationsTable({ operations, canManage, busy, onEditOperation, onDeleteOperation }: Props) {
  const { t } = useTranslation();

  if (operations.length === 0) {
    return <p className="text-sm text-light-600 dark:text-gray-400 italic">{t('investments.detail.noOperations')}</p>;
  }

  return (
    <div className="divide-y divide-primary-600/10 dark:divide-primary-500/10">
      {operations.map((item) => {
        const displayType = resolveDisplayType(item);
        const signedValue = resolveSignedValue(item, displayType);
        const amountView = resolveOperationAmountView(item, displayType);

        return (
          <article key={item.id} className="py-3.5">
            <div className="flex items-start justify-between gap-3">
              <div className="min-w-0 space-y-1.5">
                <div className="flex items-center gap-2 flex-wrap">
                  <span className={`px-2 py-0.5 rounded-full text-[11px] font-bold uppercase tracking-wide ${resolveBadgeClass(signedValue)}`}>
                    {getDisplayTypeLabel(t, item, displayType)}
                  </span>
                  <span className="text-xs font-semibold text-light-600 dark:text-gray-400">{formatDate(item.date)}</span>
                </div>

                {renderOperationDetails(t, item, displayType)}
              </div>

              <div className="shrink-0 text-right flex items-start gap-2">
                <p className="text-base font-black whitespace-nowrap text-light-700 dark:text-gray-300">
                  {renderAmountView(amountView, getSignedAmountClass(signedValue))}
                </p>

                {canManage ? (
                  <div className="flex items-center gap-2">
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
                ) : null}
              </div>
            </div>
          </article>
        );
      })}
    </div>
  );
}

function resolveDisplayType(item: OperationItem): OperationDisplayType {
  if (item.type === InvestmentOperationType.ExternalFlow) {
    return item.sourceAccount ? 'Withdrawal' : 'Deposit';
  }

  if (item.type === InvestmentOperationType.Transfer) {
    return 'Transfer';
  }

  if (item.type === InvestmentOperationType.IncomeCredit) {
    return 'IncomeCredit';
  }

  if (item.type === InvestmentOperationType.MarketValuationAdjustment) {
    return 'MarketValuationAdjustment';
  }

  return 'LoanInterestAccrual';
}

function getDisplayTypeLabel(
  t: (key: string, options?: Record<string, unknown>) => string,
  item: OperationItem,
  displayType: OperationDisplayType
): string {
  if (displayType === 'Deposit') {
    return t('investments.types.Deposit');
  }

  if (displayType === 'Withdrawal') {
    return t('investments.types.Withdrawal');
  }

  return t(`investments.types.${getOperationTypeName(item.type)}`);
}

function renderOperationDetails(
  t: (key: string, options?: Record<string, unknown>) => string,
  item: OperationItem,
  displayType: OperationDisplayType
) {
  if (displayType === 'Deposit') {
    return (
      <p className="text-sm text-light-700 dark:text-gray-300">
        <span className="font-semibold text-light-600 dark:text-gray-400">{t('investments.analysis.table.destinationAccount')}:</span> {item.destinationAccount?.name ?? '—'}
      </p>
    );
  }

  if (displayType === 'Withdrawal') {
    return (
      <p className="text-sm text-light-700 dark:text-gray-300">
        <span className="font-semibold text-light-600 dark:text-gray-400">{t('investments.analysis.table.sourceAccount')}:</span> {item.sourceAccount?.name ?? '—'}
      </p>
    );
  }

  if (displayType === 'Transfer') {
    return (
      <p className="text-sm text-light-700 dark:text-gray-300">
        <span className="font-semibold text-light-600 dark:text-gray-400">{t('investments.analysis.table.sourceAccount')}:</span> {item.sourceAccount?.name ?? '—'}
        <span className="mx-2 text-light-500 dark:text-gray-500">→</span>
        <span className="font-semibold text-light-600 dark:text-gray-400">{t('investments.analysis.table.destinationAccount')}:</span> {item.destinationAccount?.name ?? '—'}
      </p>
    );
  }

  return (
    <p className="text-sm text-light-700 dark:text-gray-300">
      <span className="font-semibold text-light-600 dark:text-gray-400">{t('investments.analysis.table.destinationAccount')}:</span> {item.destinationAccount?.name ?? '—'}
    </p>
  );
}

interface OperationAmountView {
  main: string;
  secondary: string | null;
  mainFirst: boolean;
}

function resolveOperationAmountView(item: OperationItem, displayType: OperationDisplayType): OperationAmountView {
  if (displayType === 'Deposit') {
    if (item.destinationAmount !== null) {
      const destinationCurrencyCode = normalizeCurrencyCode(item.destinationAccount?.currencyCode);
      return {
        main: formatSignedCurrency(item.amount, MAIN_CURRENCY_CODE),
        secondary: formatCurrency(item.destinationAmount, destinationCurrencyCode),
        mainFirst: true,
      };
    }

    return {
      main: formatSignedCurrency(item.amount, MAIN_CURRENCY_CODE),
      secondary: null,
      mainFirst: true,
    };
  }

  if (displayType === 'Withdrawal') {
    if (item.destinationAmount !== null) {
      const sourceCurrencyCode = normalizeCurrencyCode(item.sourceAccount?.currencyCode);
      return {
        main: formatSignedCurrency(-Math.abs(item.amount), MAIN_CURRENCY_CODE),
        secondary: formatCurrency(item.destinationAmount, sourceCurrencyCode),
        mainFirst: false,
      };
    }

    return {
      main: formatSignedCurrency(-Math.abs(item.amount), MAIN_CURRENCY_CODE),
      secondary: null,
      mainFirst: true,
    };
  }

  if (displayType === 'Transfer' && item.destinationAmount !== null) {
    const sourceCurrencyCode = normalizeCurrencyCode(item.sourceAccount?.currencyCode);
    const destinationCurrencyCode = normalizeCurrencyCode(item.destinationAccount?.currencyCode);
    return {
      main: formatCurrency(item.amount, sourceCurrencyCode),
      secondary: formatCurrency(item.destinationAmount, destinationCurrencyCode),
      mainFirst: true,
    };
  }

  const amountCurrencyCode = normalizeCurrencyCode(item.destinationAccount?.currencyCode ?? item.sourceAccount?.currencyCode);
  return {
    main: displayType === 'MarketValuationAdjustment'
      ? formatSignedCurrency(item.amount, amountCurrencyCode)
      : formatCurrency(item.amount, amountCurrencyCode),
    secondary: null,
    mainFirst: true,
  };
}

function renderAmountView(view: OperationAmountView, mainClass: string) {
  if (!view.secondary) {
    return <span className={mainClass}>{view.main}</span>;
  }

  if (view.mainFirst) {
    return (
      <>
        <span className={mainClass}>{view.main}</span>
        <span className="mx-1.5 text-light-500 dark:text-gray-500">→</span>
        <span className="font-semibold">{view.secondary}</span>
      </>
    );
  }

  return (
    <>
      <span className="font-semibold">{view.secondary}</span>
      <span className="mx-1.5 text-light-500 dark:text-gray-500">→</span>
      <span className={mainClass}>{view.main}</span>
    </>
  );
}

function resolveSignedValue(item: OperationItem, displayType: OperationDisplayType): number {
  if (displayType === 'Deposit') {
    return Math.abs(item.amount);
  }

  if (displayType === 'Withdrawal') {
    return -Math.abs(item.amount);
  }

  if (displayType === 'MarketValuationAdjustment') {
    return item.amount;
  }

  return item.amount;
}

function resolveBadgeClass(signedValue: number): string {
  if (signedValue > 0) {
    return 'bg-primary-100 dark:bg-primary-900/40 text-primary-800 dark:text-primary-300';
  }

  if (signedValue < 0) {
    return 'bg-red-100 dark:bg-red-950/45 text-red-800 dark:text-red-300';
  }

  return 'bg-dark-200/70 dark:bg-dark-800/80 text-dark-700 dark:text-gray-200';
}
