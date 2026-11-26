import { useMemo, useState, type FormEvent } from 'react';
import { useTranslation } from 'react-i18next';
import type { ApiError } from '../../../api';
import {
  createExternalFlowOperation,
  createIncomeCreditOperation,
  createLoanInterestAccrualOperation,
  createMarketValuationAdjustmentOperation,
  createTransferOperation,
  deleteInvestmentOperation,
  updateExternalFlowOperation,
  updateIncomeCreditOperation,
  updateLoanInterestAccrualOperation,
  updateMarketValuationAdjustmentOperation,
  updateTransferOperation,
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
import { getLocalDateInputValue, toUtcIsoDate } from '../helpers';

export const OperationEditorType = {
  Deposit: 'Deposit',
  Withdrawal: 'Withdrawal',
  Transfer: 'Transfer',
  LoanDisbursement: 'LoanDisbursement',
  LoanRepayment: 'LoanRepayment',
  LoanInterestAccrual: 'LoanInterestAccrual',
  IncomeCredit: 'IncomeCredit',
  MarketValuationAdjustment: 'MarketValuationAdjustment',
} as const;

export type OperationEditorType = (typeof OperationEditorType)[keyof typeof OperationEditorType];

interface UseOperationEditorProps {
  accounts: AccountItem[];
  onCommitted: () => Promise<void>;
}

interface OpenOperationOptions {
  type: OperationEditorType;
  sourceAccountId?: number;
  destinationAccountId?: number;
  lockSource?: boolean;
  lockDestination?: boolean;
}

function getTodayDateInputValue(): string {
  return getLocalDateInputValue();
}

function getMonthStartDateInputValue(): string {
  return `${getLocalDateInputValue().slice(0, 7)}-01`;
}

function getDefaultDateForOperation(type: OperationEditorType): string {
  if (type === OperationEditorType.IncomeCredit || type === OperationEditorType.MarketValuationAdjustment) {
    return getMonthStartDateInputValue();
  }

  return getTodayDateInputValue();
}

function resolveEditorType(operation: OperationItem, accountById: Map<number, AccountItem>): OperationEditorType {
  switch (operation.type) {
    case InvestmentOperationType.ExternalFlow:
      return operation.sourceAccount ? OperationEditorType.Withdrawal : OperationEditorType.Deposit;
    case InvestmentOperationType.Transfer: {
      const sourceAccountKind = operation.sourceAccount
        ? accountById.get(operation.sourceAccount.id)?.kind
        : undefined;
      const destinationAccountKind = operation.destinationAccount
        ? accountById.get(operation.destinationAccount.id)?.kind
        : undefined;

      if (sourceAccountKind === InvestmentAccountKind.Loan && destinationAccountKind !== InvestmentAccountKind.Loan) {
        return OperationEditorType.LoanRepayment;
      }

      if (destinationAccountKind === InvestmentAccountKind.Loan && sourceAccountKind !== InvestmentAccountKind.Loan) {
        return OperationEditorType.LoanDisbursement;
      }

      return OperationEditorType.Transfer;
    }
    case InvestmentOperationType.IncomeCredit:
      return OperationEditorType.IncomeCredit;
    case InvestmentOperationType.MarketValuationAdjustment:
      return OperationEditorType.MarketValuationAdjustment;
    case InvestmentOperationType.LoanInterestAccrual:
      return OperationEditorType.LoanInterestAccrual;
    default:
      return OperationEditorType.Transfer;
  }
}

export function useOperationEditor({ accounts, onCommitted }: UseOperationEditorProps) {
  const { t } = useTranslation();
  const [saving, setSaving] = useState(false);
  const [operationModalError, setOperationModalError] = useState('');
  const [isOperationModalOpen, setOperationModalOpen] = useState(false);

  const [editingOperationId, setEditingOperationId] = useState<number | null>(null);
  const [operationType, setOperationType] = useState<OperationEditorType>(OperationEditorType.Deposit);
  const [operationAmount, setOperationAmount] = useState('');
  const [operationDestinationAmount, setOperationDestinationAmount] = useState('');
  const [operationCurrentAccountValue, setOperationCurrentAccountValue] = useState('');
  const [operationDate, setOperationDate] = useState(getTodayDateInputValue());
  const [sourceAccountId, setSourceAccountId] = useState('');
  const [destinationAccountId, setDestinationAccountId] = useState('');
  const [sourceAccountLocked, setSourceAccountLocked] = useState(false);
  const [destinationAccountLocked, setDestinationAccountLocked] = useState(false);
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

  const isTransferLikeOperation =
    operationType === OperationEditorType.Transfer ||
    operationType === OperationEditorType.LoanDisbursement ||
    operationType === OperationEditorType.LoanRepayment;

  const isExternalFlowDeposit = operationType === OperationEditorType.Deposit;
  const isExternalFlowWithdrawal = operationType === OperationEditorType.Withdrawal;

  const requiresSourceAccount =
    operationType === OperationEditorType.Withdrawal ||
    operationType === OperationEditorType.LoanDisbursement ||
    operationType === OperationEditorType.LoanRepayment ||
    operationType === OperationEditorType.Transfer;

  const requiresDestinationAccount =
    operationType === OperationEditorType.Deposit ||
    operationType === OperationEditorType.LoanDisbursement ||
    operationType === OperationEditorType.LoanRepayment ||
    operationType === OperationEditorType.LoanInterestAccrual ||
    operationType === OperationEditorType.IncomeCredit ||
    operationType === OperationEditorType.MarketValuationAdjustment ||
    operationType === OperationEditorType.Transfer;

  const requiresCurrentAccountValue = operationType === OperationEditorType.MarketValuationAdjustment;

  const transferCurrenciesDiffer =
    isTransferLikeOperation &&
    !!selectedSourceAccount &&
    !!selectedDestinationAccount &&
    !haveSameCurrencyCodes(selectedSourceAccount.currencyCode, selectedDestinationAccount.currencyCode);

  const externalFlowDepositRequiresDestinationAmount =
    isExternalFlowDeposit &&
    !!selectedDestinationAccount &&
    !isMainCurrencyCode(selectedDestinationAccount.currencyCode);

  const externalFlowWithdrawalRequiresDestinationAmount =
    isExternalFlowWithdrawal &&
    !!selectedSourceAccount &&
    !isMainCurrencyCode(selectedSourceAccount.currencyCode);

  const requiresDestinationAmount =
    transferCurrenciesDiffer ||
    externalFlowDepositRequiresDestinationAmount ||
    externalFlowWithdrawalRequiresDestinationAmount;

  const showAmountInput = !requiresCurrentAccountValue;
  const depositAmountCurrencyCode = isExternalFlowDeposit
    ? (externalFlowDepositRequiresDestinationAmount
      ? MAIN_CURRENCY_CODE
      : selectedDestinationAccountCurrencyCode)
    : undefined;
  // Withdrawal from a non-PLN account: the amount is the PLN received, the extra field is what leaves the account.
  const withdrawalAmountCurrencyCode = isExternalFlowWithdrawal
    ? (externalFlowWithdrawalRequiresDestinationAmount
      ? MAIN_CURRENCY_CODE
      : selectedSourceAccountCurrencyCode)
    : undefined;

  const sourceAccountOptions = useMemo(() => {
    if (operationType === OperationEditorType.Withdrawal || operationType === OperationEditorType.LoanDisbursement || operationType === OperationEditorType.Transfer) {
      const candidates = operationType === OperationEditorType.Transfer && destinationAccountId
        ? activeNonLoanAccounts.filter((account) => String(account.id) !== destinationAccountId)
        : activeNonLoanAccounts;

      return candidates.map((account) => ({
        value: String(account.id),
        label: `${account.name} (${account.currencyCode})`,
      }));
    }

    if (operationType === OperationEditorType.LoanRepayment) {
      return activeLoanAccounts.map((account) => ({
        value: String(account.id),
        label: `${account.name} (${account.currencyCode})`,
      }));
    }

    return [];
  }, [operationType, activeNonLoanAccounts, activeLoanAccounts, destinationAccountId]);

  const destinationAccountOptions = useMemo(() => {
    if (operationType === OperationEditorType.Deposit || operationType === OperationEditorType.LoanRepayment) {
      return activeNonLoanAccounts.map((account) => ({
        value: String(account.id),
        label: `${account.name} (${account.currencyCode})`,
      }));
    }

    if (operationType === OperationEditorType.LoanDisbursement || operationType === OperationEditorType.LoanInterestAccrual) {
      return activeLoanAccounts.map((account) => ({
        value: String(account.id),
        label: `${account.name} (${account.currencyCode})`,
      }));
    }

    if (operationType === OperationEditorType.IncomeCredit) {
      return activeNonLoanAccounts
        .filter((account) => account.kind === InvestmentAccountKind.CapitalProtected)
        .map((account) => ({
          value: String(account.id),
          label: `${account.name} (${account.currencyCode})`,
        }));
    }

    if (operationType === OperationEditorType.MarketValuationAdjustment) {
      return activeNonLoanAccounts
        .filter((account) => account.kind === InvestmentAccountKind.MarketValued)
        .map((account) => ({
          value: String(account.id),
          label: `${account.name} (${account.currencyCode})`,
        }));
    }

    if (operationType === OperationEditorType.Transfer) {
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
    setOperationType(OperationEditorType.Deposit);
    setOperationAmount('');
    setOperationDestinationAmount('');
    setOperationCurrentAccountValue('');
    setOperationDate(getTodayDateInputValue());
    setSourceAccountId('');
    setDestinationAccountId('');
    setSourceAccountLocked(false);
    setDestinationAccountLocked(false);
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
    setOperationNotes('');
    setOperationModalError('');
    setOperationModalOpen(true);
  };

  const openEditOperation = (operation: OperationItem) => {
    const resolvedOperationType = resolveEditorType(operation, accountById);

    setEditingOperationId(operation.id);
    setOperationType(resolvedOperationType);
    setOperationAmount(String(operation.amount));
    setOperationDestinationAmount(operation.destinationAmount ? String(operation.destinationAmount) : '');
    // A market valuation pins the account to a value; prefill it so editing only notes/date keeps it.
    setOperationCurrentAccountValue(
      resolvedOperationType === OperationEditorType.MarketValuationAdjustment && operation.destinationAccountBalanceAfter != null
        ? String(operation.destinationAccountBalanceAfter)
        : '',
    );
    setOperationDate(operation.date.slice(0, 10));
    setSourceAccountId(operation.sourceAccount ? String(operation.sourceAccount.id) : '');
    setDestinationAccountId(operation.destinationAccount ? String(operation.destinationAccount.id) : '');
    setSourceAccountLocked(false);
    setDestinationAccountLocked(false);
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
      // Number('') is 0, so an empty field must be rejected explicitly.
      currentAccountValue = operationCurrentAccountValue.trim() === '' ? Number.NaN : Number(operationCurrentAccountValue);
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

      const normalizedNotes = operationNotes.trim() || undefined;
      const date = toUtcIsoDate(operationDate);

      if (operationType === OperationEditorType.Deposit || operationType === OperationEditorType.Withdrawal) {
        const payload = {
          amount,
          destinationAmount,
          date,
          sourceAccountId: sourceId,
          destinationAccountId: destinationId,
          notes: normalizedNotes,
        };

        if (editingOperationId) {
          await updateExternalFlowOperation(editingOperationId, payload);
        } else {
          await createExternalFlowOperation(payload);
        }
      } else if (
        operationType === OperationEditorType.Transfer ||
        operationType === OperationEditorType.LoanDisbursement ||
        operationType === OperationEditorType.LoanRepayment
      ) {
        if (!sourceId || !destinationId) {
          setOperationModalError(t('common.error'));
          return;
        }

        const payload = {
          amount,
          destinationAmount,
          date,
          sourceAccountId: sourceId,
          destinationAccountId: destinationId,
          notes: normalizedNotes,
        };

        if (editingOperationId) {
          await updateTransferOperation(editingOperationId, payload);
        } else {
          await createTransferOperation(payload);
        }
      } else if (operationType === OperationEditorType.IncomeCredit) {
        if (!destinationId) {
          setOperationModalError(t('common.error'));
          return;
        }

        const payload = {
          amount,
          date,
          destinationAccountId: destinationId,
          notes: normalizedNotes,
        };

        if (editingOperationId) {
          await updateIncomeCreditOperation(editingOperationId, payload);
        } else {
          await createIncomeCreditOperation(payload);
        }
      } else if (operationType === OperationEditorType.MarketValuationAdjustment) {
        if (!destinationId || currentAccountValue === undefined) {
          setOperationModalError(t('common.error'));
          return;
        }

        const payload = {
          currentAccountValue,
          date,
          destinationAccountId: destinationId,
          notes: normalizedNotes,
        };

        if (editingOperationId) {
          await updateMarketValuationAdjustmentOperation(editingOperationId, payload);
        } else {
          await createMarketValuationAdjustmentOperation(payload);
        }
      } else {
        if (!destinationId) {
          setOperationModalError(t('common.error'));
          return;
        }

        const payload = {
          amount,
          date,
          destinationAccountId: destinationId,
          notes: normalizedNotes,
        };

        if (editingOperationId) {
          await updateLoanInterestAccrualOperation(editingOperationId, payload);
        } else {
          await createLoanInterestAccrualOperation(payload);
        }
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
    operationNotes,
    showAmountInput,
    requiresSourceAccount,
    requiresDestinationAccount,
    requiresDestinationAmount,
    requiresCurrentAccountValue,
    selectedSourceAccountCurrencyCode,
    selectedDestinationAccountCurrencyCode,
    depositAmountCurrencyCode,
    withdrawalAmountCurrencyCode,
    sourceAccountOptions,
    destinationAccountOptions,
    setOperationAmount,
    setOperationDestinationAmount,
    setOperationCurrentAccountValue,
    setOperationDate,
    setSourceAccountId,
    setDestinationAccountId,
    setOperationNotes,
    closeOperationModal,
    openCreateOperation,
    openEditOperation,
    submitOperation,
    deleteOperation,
  };
}
