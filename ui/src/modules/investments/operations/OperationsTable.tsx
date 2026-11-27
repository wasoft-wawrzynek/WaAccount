import {
  IconCashBanknoteMinus,
  IconCashBanknotePlus,
  IconCirclePercentage,
  IconCreditCardPay,
  IconCreditCardRefund,
  IconMoneybagEdit,
  IconPencil,
  IconSwitchHorizontal,
  IconTrash,
  IconTrendingUp,
} from '@tabler/icons-react';
import { useTranslation } from 'react-i18next';
import {
  InvestmentAccountKind,
  InvestmentOperationType,
  type OperationItem,
} from '../../../api/investments/models';
import { IconButton } from '../../../components/ui/IconButton';
import { MAIN_CURRENCY_CODE, normalizeCurrencyCode } from '../shared/currency';
import {
  formatCurrency,
  formatDate,
  formatSignedCurrency,
  getSignedAmountClass,
} from '../shared/helpers';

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
  | 'LoanDisbursement'
  | 'LoanRepayment'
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
                  <span className={`px-2 py-0.5 rounded-full text-[11px] font-bold tracking-wide ${resolveBadgeClass(signedValue)}`}>
                    <span className="inline-flex items-center gap-1.5 min-w-0" title={t(`investments.types.${displayType}`)}>
                      {renderOperationTypeIcon(displayType, 'h-4 w-4 shrink-0')}
                      <span className="hidden sm:inline">{t(`investments.typesShort.${displayType}`)}</span>
                      <span className="sr-only sm:hidden">{t(`investments.types.${displayType}`)}</span>
                    </span>
                  </span>
                  <span className="text-xs font-semibold text-light-600 dark:text-gray-400">{formatDate(item.date)}</span>
                </div>

                {renderOperationDetails(item, displayType)}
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
                      <IconPencil className="w-4 h-4" aria-hidden="true" />
                    </IconButton>
                    <IconButton
                      variant="danger"
                      size="sm"
                      onClick={() => onDeleteOperation(item)}
                      disabled={busy}
                      aria-label={t('common.delete')}
                      title={t('common.delete')}
                    >
                      <IconTrash className="w-4 h-4" aria-hidden="true" />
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
    const sourceIsLoan = item.sourceAccount?.kind === InvestmentAccountKind.Loan;
    const destinationIsLoan = item.destinationAccount?.kind === InvestmentAccountKind.Loan;

    if (!sourceIsLoan && destinationIsLoan) {
      return 'LoanDisbursement';
    }

    if (sourceIsLoan && !destinationIsLoan) {
      return 'LoanRepayment';
    }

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

function renderOperationTypeIcon(type: OperationDisplayType, className: string) {
  switch (type) {
    case 'Deposit':
      return <IconCashBanknotePlus className={className} aria-hidden="true" />;
    case 'Withdrawal':
      return <IconCashBanknoteMinus className={className} aria-hidden="true" />;
    case 'Transfer':
      return <IconSwitchHorizontal className={className} aria-hidden="true" />;
    case 'IncomeCredit':
      return <IconCirclePercentage className={className} aria-hidden="true" />;
    case 'MarketValuationAdjustment':
      return <IconTrendingUp className={className} aria-hidden="true" />;
    case 'LoanDisbursement':
      return <IconCreditCardPay className={className} aria-hidden="true" />;
    case 'LoanRepayment':
      return <IconCreditCardRefund className={className} aria-hidden="true" />;
    case 'LoanInterestAccrual':
      return <IconMoneybagEdit className={className} aria-hidden="true" />;
    default:
      return <IconSwitchHorizontal className={className} aria-hidden="true" />;
  }
}

function renderOperationDetails(
  item: OperationItem,
  displayType: OperationDisplayType
) {
  if (displayType === 'Deposit') {
    return (
      <p className="text-sm text-light-700 dark:text-gray-300">
        {item.destinationAccount?.name ?? '—'}
      </p>
    );
  }

  if (displayType === 'Withdrawal') {
    return (
      <p className="text-sm text-light-700 dark:text-gray-300">
        {item.sourceAccount?.name ?? '—'}
      </p>
    );
  }

  if (displayType === 'Transfer' || displayType === 'LoanDisbursement' || displayType === 'LoanRepayment') {
    return (
      <p className="text-sm text-light-700 dark:text-gray-300">
        {item.sourceAccount?.name ?? '—'}
        <span className="mx-2 text-light-500 dark:text-gray-500">→</span>
        {item.destinationAccount?.name ?? '—'}
      </p>
    );
  }

  return (
    <p className="text-sm text-light-700 dark:text-gray-300">
      {item.destinationAccount?.name ?? '—'}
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

  if (displayType === 'LoanDisbursement' || displayType === 'LoanRepayment') {
    const amountCurrencyCode = normalizeCurrencyCode(displayType === 'LoanDisbursement'
      ? item.sourceAccount?.currencyCode
      : item.destinationAccount?.currencyCode);

    if (item.destinationAmount !== null) {
      const sourceCurrencyCode = normalizeCurrencyCode(item.sourceAccount?.currencyCode);
      const destinationCurrencyCode = normalizeCurrencyCode(item.destinationAccount?.currencyCode);
      return {
        main: displayType === 'LoanDisbursement'
          ? formatSignedCurrency(-Math.abs(item.amount), sourceCurrencyCode)
          : formatSignedCurrency(Math.abs(item.amount), sourceCurrencyCode),
        secondary: formatCurrency(item.destinationAmount, destinationCurrencyCode),
        mainFirst: true,
      };
    }

    return {
      main: displayType === 'LoanDisbursement'
        ? formatSignedCurrency(-Math.abs(item.amount), amountCurrencyCode)
        : formatSignedCurrency(Math.abs(item.amount), amountCurrencyCode),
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

  if (displayType === 'Withdrawal' || displayType === 'LoanDisbursement') {
    return -Math.abs(item.amount);
  }

  if (displayType === 'LoanRepayment') {
    return Math.abs(item.amount);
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
