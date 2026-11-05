import { useMemo, useState, type FormEvent } from 'react';
import { useTranslation } from 'react-i18next';
import type { ApiError } from '../../../api';
import {
  createInvestmentOperation,
  deleteInvestmentOperation,
  updateInvestmentOperation,
} from '../../../api/investments/endpoints';
import {
  InvestmentAccountKind,
  InvestmentOperationType,
  type AccountItem,
  type OperationItem,
} from '../../../api/investments/models';
import {
  MAIN_CURRENCY_CODE,
  haveSameCurrencyCodes,
  isMainCurrencyCode,
  normalizeCurrencyCode,
} from '../currency';
import { toUtcIsoDate } from '../helpers';

interface UseOperationEditorProps {
  accounts: AccountItem[];
  onCommitted: () => Promise<void>;
}

interface OpenOperationOptions {
  type: InvestmentOperationType;
  sourceAccountId?: number;
  destinationAccountId?: number;
  lockSource?: boolean;
  lockDestination?: boolean;
}

function getTodayDateInputValue(): string {
  return new Date().toISOString().slice(0, 10);
}

function getMonthStartDateInputValue(): string {
  const now = new Date();
  const year = now.getUTCFullYear();
  const month = String(now.getUTCMonth() + 1).padStart(2, '0');
  return `${year}-${month}-01`;
}

function getDefaultDateForOperation(type: InvestmentOperationType): string {
  if (type === InvestmentOperationType.IncomeCredit || type === InvestmentOperationType.MarketValuationAdjustment) {
    return getMonthStartDateInputValue();
  }

  return getTodayDateInputValue();
}

export function useOperationEditor({ accounts, onCommitted }: UseOperationEditorProps) {
  const { t } = useTranslation();
  const [saving, setSaving] = useState(false);
  const [operationModalError, setOperationModalError] = useState('');
  const [isOperationModalOpen, setOperationModalOpen] = useState(false);

  const [editingOperationId, setEditingOperationId] = useState<number | null>(null);
  const [operationType, setOperationType] = useState<InvestmentOperationType>(InvestmentOperationType.Deposit);
  const [operationAmount, setOperationAmount] = useState('');
  const [operationDestinationAmount, setOperationDestinationAmount] = useState('');
  const [operationCurrentAccountValue, setOperationCurrentAccountValue] = useState('');
  const [operationDate, setOperationDate] = useState(getTodayDateInputValue());
  const [sourceAccountId, setSourceAccountId] = useState('');
  const [destinationAccountId, setDestinationAccountId] = useState('');
  const [sourceAccountLocked, setSourceAccountLocked] = useState(false);
  const [destinationAccountLocked, setDestinationAccountLocked] = useState(false);
  const [interestYear, setInterestYear] = useState(String(new Date().getUTCFullYear()));
  const [operationNotes, setOperationNotes] = useState('');

  const activeNonLoanAccounts = useMemo(
    () => accounts.filter((account) => account.kind !== InvestmentAccountKind.Loan && !account.isArchived),
    [accounts]
  );

  const activeLoanAccounts = useMemo(
    () => accounts.filter((account) => account.kind === InvestmentAccountKind.Loan && !account.isArchived),
    [accounts]
  );

  const accountById = useMemo(() => {
    const result = new Map<number, AccountItem>();
    for (const account of accounts) {
      result.set(account.id, account);
    }
    return result;
  }, [accounts]);

  const selectedSourceAccount = sourceAccountId ? accountById.get(Number(sourceAccountId)) : undefined;
  const selectedDestinationAccount = destinationAccountId ? accountById.get(Number(destinationAccountId)) : undefined;
  const selectedSourceAccountCurrencyCode = selectedSourceAccount
    ? normalizeCurrencyCode(selectedSourceAccount.currencyCode)
    : undefined;
  const selectedDestinationAccountCurrencyCode = selectedDestinationAccount
    ? normalizeCurrencyCode(selectedDestinationAccount.currencyCode)
    : undefined;

  const requiresSourceAccount =
    operationType === InvestmentOperationType.Withdrawal ||
    operationType === InvestmentOperationType.LoanDisbursement ||
    operationType === InvestmentOperationType.LoanRepayment ||
    operationType === InvestmentOperationType.Transfer;

  const requiresDestinationAccount =
    operationType === InvestmentOperationType.Deposit ||
    operationType === InvestmentOperationType.LoanDisbursement ||
    operationType === InvestmentOperationType.LoanRepayment ||
    operationType === InvestmentOperationType.LoanInterestAccrual ||
    operationType === InvestmentOperationType.IncomeCredit ||
    operationType === InvestmentOperationType.MarketValuationAdjustment ||
    operationType === InvestmentOperationType.Transfer;

  const requiresInterestYear = operationType === InvestmentOperationType.LoanInterestAccrual;
  const requiresCurrentAccountValue = operationType === InvestmentOperationType.MarketValuationAdjustment;

  const transferCurrenciesDiffer =
    operationType === InvestmentOperationType.Transfer &&
    !!selectedSourceAccount &&
    !!selectedDestinationAccount &&
    !haveSameCurrencyCodes(selectedSourceAccount.currencyCode, selectedDestinationAccount.currencyCode);

  const depositRequiresDestinationAmount =
    operationType === InvestmentOperationType.Deposit &&
    !!selectedDestinationAccount &&
    !isMainCurrencyCode(selectedDestinationAccount.currencyCode);

  const requiresDestinationAmount = transferCurrenciesDiffer || depositRequiresDestinationAmount;
  const showAmountInput = !requiresCurrentAccountValue;
  const depositAmountCurrencyCode = depositRequiresDestinationAmount
    ? MAIN_CURRENCY_CODE
    : selectedDestinationAccountCurrencyCode;

  const sourceAccountOptions = useMemo(() => {
    if (operationType === InvestmentOperationType.Withdrawal || operationType === InvestmentOperationType.LoanDisbursement || operationType === InvestmentOperationType.Transfer) {
      const candidates = operationType === InvestmentOperationType.Transfer && destinationAccountId
        ? activeNonLoanAccounts.filter((account) => String(account.id) !== destinationAccountId)
        : activeNonLoanAccounts;

      return candidates.map((account) => ({
        value: String(account.id),
        label: `${account.name} (${account.currencyCode})`,
      }));
    }

    if (operationType === InvestmentOperationType.LoanRepayment) {
      return activeLoanAccounts.map((account) => ({
        value: String(account.id),
        label: `${account.name} (${account.currencyCode})`,
      }));
    }

    return [];
  }, [operationType, activeNonLoanAccounts, activeLoanAccounts, destinationAccountId]);

  const destinationAccountOptions = useMemo(() => {
    if (operationType === InvestmentOperationType.Deposit || operationType === InvestmentOperationType.LoanRepayment) {
      return activeNonLoanAccounts.map((account) => ({
        value: String(account.id),
        label: `${account.name} (${account.currencyCode})`,
      }));
    }

    if (operationType === InvestmentOperationType.LoanDisbursement || operationType === InvestmentOperationType.LoanInterestAccrual) {
      return activeLoanAccounts.map((account) => ({
        value: String(account.id),
        label: `${account.name} (${account.currencyCode})`,
      }));
    }

    if (operationType === InvestmentOperationType.IncomeCredit) {
      return activeNonLoanAccounts
        .filter((account) => account.kind === InvestmentAccountKind.CapitalProtected)
        .map((account) => ({
          value: String(account.id),
          label: `${account.name} (${account.currencyCode})`,
        }));
    }

    if (operationType === InvestmentOperationType.MarketValuationAdjustment) {
      return activeNonLoanAccounts
        .filter((account) => account.kind === InvestmentAccountKind.MarketValued)
        .map((account) => ({
          value: String(account.id),
          label: `${account.name} (${account.currencyCode})`,
        }));
    }

    if (operationType === InvestmentOperationType.Transfer) {
      const candidates = sourceAccountId
        ? activeNonLoanAccounts.filter((account) => String(account.id) !== sourceAccountId)
        : activeNonLoanAccounts;

      return candidates.map((account) => ({
        value: String(account.id),
        label: `${account.name} (${account.currencyCode})`,
      }));
    }

    return [];
  }, [operationType, activeNonLoanAccounts, activeLoanAccounts, sourceAccountId]);

  const resetOperationForm = () => {
    setEditingOperationId(null);
    setOperationType(InvestmentOperationType.Deposit);
    setOperationAmount('');
    setOperationDestinationAmount('');
    setOperationCurrentAccountValue('');
    setOperationDate(getTodayDateInputValue());
    setSourceAccountId('');
    setDestinationAccountId('');
    setSourceAccountLocked(false);
    setDestinationAccountLocked(false);
    setInterestYear(String(new Date().getUTCFullYear()));
    setOperationNotes('');
    setOperationModalError('');
  };

  const closeOperationModal = () => {
    if (saving) {
      return;
    }

    setOperationModalOpen(false);
    resetOperationForm();
  };

  const openCreateOperation = ({
    type,
    sourceAccountId: nextSourceAccountId,
    destinationAccountId: nextDestinationAccountId,
    lockSource = false,
    lockDestination = false,
  }: OpenOperationOptions) => {
    setEditingOperationId(null);
    setOperationType(type);
    setOperationAmount('');
    setOperationDestinationAmount('');
    setOperationCurrentAccountValue('');
    setOperationDate(getDefaultDateForOperation(type));
    setSourceAccountId(nextSourceAccountId ? String(nextSourceAccountId) : '');
    setDestinationAccountId(nextDestinationAccountId ? String(nextDestinationAccountId) : '');
    setSourceAccountLocked(lockSource);
    setDestinationAccountLocked(lockDestination);
    setInterestYear(String(new Date().getUTCFullYear()));
    setOperationNotes('');
    setOperationModalError('');
    setOperationModalOpen(true);
  };

  const openEditOperation = (operation: OperationItem) => {
    setEditingOperationId(operation.id);
    setOperationType(operation.type);
    setOperationAmount(String(operation.amount));
    setOperationDestinationAmount(operation.destinationAmount ? String(operation.destinationAmount) : '');
    setOperationCurrentAccountValue('');
    setOperationDate(operation.date.slice(0, 10));
    setSourceAccountId(operation.sourceAccount ? String(operation.sourceAccount.id) : '');
    setDestinationAccountId(operation.destinationAccount ? String(operation.destinationAccount.id) : '');
    setSourceAccountLocked(false);
    setDestinationAccountLocked(false);
    setInterestYear(operation.interestYear ? String(operation.interestYear) : String(new Date().getUTCFullYear()));
    setOperationNotes(operation.notes ?? '');
    setOperationModalError('');
    setOperationModalOpen(true);
  };

  const submitOperation = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();

    const sourceId = requiresSourceAccount && sourceAccountId ? Number(sourceAccountId) : undefined;
    const destinationId = requiresDestinationAccount && destinationAccountId ? Number(destinationAccountId) : undefined;

    if (requiresSourceAccount && !sourceAccountId) {
      setOperationModalError(t('investments.edit.sourceAccountRequired'));
      return;
    }

    if (requiresDestinationAccount && !destinationAccountId) {
      setOperationModalError(t('investments.edit.destinationAccountRequired'));
      return;
    }

    if (requiresSourceAccount && requiresDestinationAccount && sourceAccountId === destinationAccountId) {
      setOperationModalError(t('investments.edit.accountsMustDiffer'));
      return;
    }

    if (requiresInterestYear && !interestYear) {
      setOperationModalError(t('investments.edit.interestYearRequired'));
      return;
    }

    let amount = 0;
    if (showAmountInput) {
      amount = Number(operationAmount);
      if (!Number.isFinite(amount) || amount <= 0) {
        setOperationModalError(t('investments.edit.amountPositive'));
        return;
      }
    }

    let currentAccountValue: number | undefined;
    if (requiresCurrentAccountValue) {
      currentAccountValue = Number(operationCurrentAccountValue);
      if (!Number.isFinite(currentAccountValue) || currentAccountValue < 0) {
        setOperationModalError(t('investments.edit.currentAccountValueInvalid'));
        return;
      }
    }

    let destinationAmount: number | undefined;
    if (requiresDestinationAmount) {
      destinationAmount = Number(operationDestinationAmount);
      if (!Number.isFinite(destinationAmount) || destinationAmount <= 0) {
        setOperationModalError(t('investments.edit.destinationAmountPositive'));
        return;
      }
    }

    try {
      setSaving(true);
      setOperationModalError('');

      const payload = {
        type: operationType,
        amount,
        destinationAmount,
        currentAccountValue,
        date: toUtcIsoDate(operationDate),
        sourceAccountId: sourceId,
        destinationAccountId: destinationId,
        interestYear: requiresInterestYear ? Number(interestYear) : undefined,
        notes: operationNotes.trim() || undefined,
      };

      if (editingOperationId) {
        await updateInvestmentOperation(editingOperationId, payload);
      } else {
        await createInvestmentOperation(payload);
      }

      setOperationModalOpen(false);
      resetOperationForm();
      await onCommitted();
    } catch (err) {
      setOperationModalError((err as ApiError).message || t('common.error'));
    } finally {
      setSaving(false);
    }
  };

  const deleteOperation = async (operation: OperationItem) => {
    if (!window.confirm(t('investments.edit.confirmDeleteOperation'))) {
      return;
    }

    try {
      setSaving(true);
      await deleteInvestmentOperation(operation.id);
      await onCommitted();
    } catch (err) {
      setOperationModalError((err as ApiError).message || t('common.error'));
    } finally {
      setSaving(false);
    }
  };

  return {
    saving,
    operationModalError,
    isOperationModalOpen,
    isEditingOperation: editingOperationId !== null,
    operationType,
    operationAmount,
    operationDestinationAmount,
    operationCurrentAccountValue,
    operationDate,
    sourceAccountId,
    destinationAccountId,
    sourceAccountLocked,
    destinationAccountLocked,
    interestYear,
    operationNotes,
    showAmountInput,
    requiresSourceAccount,
    requiresDestinationAccount,
    requiresDestinationAmount,
    requiresCurrentAccountValue,
    requiresInterestYear,
    selectedSourceAccountCurrencyCode,
    selectedDestinationAccountCurrencyCode,
    depositAmountCurrencyCode,
    sourceAccountOptions,
    destinationAccountOptions,
    setOperationAmount,
    setOperationDestinationAmount,
    setOperationCurrentAccountValue,
    setOperationDate,
    setSourceAccountId,
    setDestinationAccountId,
    setInterestYear,
    setOperationNotes,
    closeOperationModal,
    openCreateOperation,
    openEditOperation,
    submitOperation,
    deleteOperation,
  };
}
