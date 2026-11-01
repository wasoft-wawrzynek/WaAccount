import { useCallback, useEffect, useMemo, useState, type FormEvent } from 'react';
import { useTranslation } from 'react-i18next';
import type { ApiError } from '../../../api';
import {
  archiveInvestmentsAccount,
  createInvestmentOperation,
  createInvestmentsAccount,
  createInvestmentsLoan,
  deleteInvestmentOperation,
  deleteInvestmentsLoan,
  getInvestmentsAccounts,
  getInvestmentsHistory,
  getInvestmentsLoans,
  updateInvestmentOperation,
  updateInvestmentsAccount,
  updateInvestmentsLoan,
} from '../../../api/investments/endpoints';
import type {
  AccountItem,
  InvestmentAccountKind,
  InvestmentAccountLiquidity,
  InvestmentOperationType,
  LoanItem,
  OperationItem,
} from '../../../api/investments/models';
import { toUtcIsoDate } from '../helpers';

interface Props {
  onChanged: () => void;
}

interface OpenOperationOptions {
  type: InvestmentOperationType;
  sourceAccountId?: number;
  destinationAccountId?: number;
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
  if (type === 'IncomeCredit' || type === 'MarketValuationAdjustment') {
    return getMonthStartDateInputValue();
  }

  return getTodayDateInputValue();
}

export function useEditViewController({ onChanged }: Props) {
  const { t } = useTranslation();
  const [loading, setLoading] = useState(true);
  const [pageError, setPageError] = useState('');
  const [accountModalError, setAccountModalError] = useState('');
  const [loanModalError, setLoanModalError] = useState('');
  const [operationModalError, setOperationModalError] = useState('');
  const [saving, setSaving] = useState(false);
  const [accounts, setAccounts] = useState<AccountItem[]>([]);
  const [loans, setLoans] = useState<LoanItem[]>([]);
  const [operations, setOperations] = useState<OperationItem[]>([]);
  const [isAccountModalOpen, setAccountModalOpen] = useState(false);
  const [isLoanModalOpen, setLoanModalOpen] = useState(false);
  const [isOperationModalOpen, setOperationModalOpen] = useState(false);

  const [editingAccountId, setEditingAccountId] = useState<number | null>(null);
  const [accountName, setAccountName] = useState('');
  const [accountCurrencyCode, setAccountCurrencyCode] = useState('PLN');
  const [accountKind, setAccountKind] = useState<InvestmentAccountKind>('CapitalProtected');
  const [accountLiquidity, setAccountLiquidity] = useState<InvestmentAccountLiquidity>('Instant');

  const [editingLoanId, setEditingLoanId] = useState<number | null>(null);
  const [loanName, setLoanName] = useState('');
  const [loanPurpose, setLoanPurpose] = useState('');

  const [editingOperationId, setEditingOperationId] = useState<number | null>(null);
  const [operationType, setOperationType] = useState<InvestmentOperationType>('Deposit');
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

  const loadData = useCallback(async () => {
    try {
      setLoading(true);
      setPageError('');
      const [accountsData, loansData, historyData] = await Promise.all([
        getInvestmentsAccounts(),
        getInvestmentsLoans(),
        getInvestmentsHistory(),
      ]);
      setAccounts(accountsData);
      setLoans(loansData);
      setOperations(historyData);
    } catch (err) {
      setPageError((err as ApiError).message || t('common.error'));
    } finally {
      setLoading(false);
    }
  }, [t]);

  useEffect(() => {
    loadData();
  }, [loadData]);

  const nonLoanAccounts = useMemo(
    () => accounts.filter((account) => account.kind !== 'Loan'),
    [accounts]
  );

  const activeNonLoanAccounts = useMemo(
    () => nonLoanAccounts.filter((account) => !account.isArchived),
    [nonLoanAccounts]
  );

  const activeLoanAccounts = useMemo(
    () => accounts.filter((account) => account.kind === 'Loan' && !account.isArchived),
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

  const requiresSourceAccount =
    operationType === 'Withdrawal' ||
    operationType === 'LoanDisbursement' ||
    operationType === 'LoanRepayment' ||
    operationType === 'Transfer';

  const requiresDestinationAccount =
    operationType === 'Deposit' ||
    operationType === 'LoanDisbursement' ||
    operationType === 'LoanRepayment' ||
    operationType === 'LoanInterestAccrual' ||
    operationType === 'IncomeCredit' ||
    operationType === 'MarketValuationAdjustment' ||
    operationType === 'Transfer';

  const requiresInterestYear = operationType === 'LoanInterestAccrual';
  const requiresCurrentAccountValue = operationType === 'MarketValuationAdjustment';

  const transferCurrenciesDiffer =
    operationType === 'Transfer' &&
    !!selectedSourceAccount &&
    !!selectedDestinationAccount &&
    selectedSourceAccount.currencyCode.toUpperCase() !== selectedDestinationAccount.currencyCode.toUpperCase();

  const requiresDestinationAmount = transferCurrenciesDiffer;
  const showAmountInput = !requiresCurrentAccountValue;

  const operationTypeLabel = useMemo(
    () => t(`investments.types.${operationType}`),
    [operationType, t]
  );

  const sourceAccountOptions = useMemo(() => {
    if (operationType === 'Withdrawal' || operationType === 'LoanDisbursement' || operationType === 'Transfer') {
      const candidates = operationType === 'Transfer' && destinationAccountId
        ? activeNonLoanAccounts.filter((account) => String(account.id) !== destinationAccountId)
        : activeNonLoanAccounts;

      return candidates.map((account) => ({
        value: String(account.id),
        label: `${account.name} (${account.currencyCode})`,
      }));
    }

    if (operationType === 'LoanRepayment') {
      return activeLoanAccounts.map((account) => ({
        value: String(account.id),
        label: `${account.name} (${account.currencyCode})`,
      }));
    }

    return [];
  }, [operationType, activeNonLoanAccounts, activeLoanAccounts, destinationAccountId]);

  const destinationAccountOptions = useMemo(() => {
    if (operationType === 'Deposit' || operationType === 'LoanRepayment') {
      return activeNonLoanAccounts.map((account) => ({
        value: String(account.id),
        label: `${account.name} (${account.currencyCode})`,
      }));
    }

    if (operationType === 'LoanDisbursement' || operationType === 'LoanInterestAccrual') {
      return activeLoanAccounts.map((account) => ({
        value: String(account.id),
        label: `${account.name} (${account.currencyCode})`,
      }));
    }

    if (operationType === 'IncomeCredit') {
      return activeNonLoanAccounts
        .filter((account) => account.kind === 'CapitalProtected')
        .map((account) => ({
          value: String(account.id),
          label: `${account.name} (${account.currencyCode})`,
        }));
    }

    if (operationType === 'MarketValuationAdjustment') {
      return activeNonLoanAccounts
        .filter((account) => account.kind === 'MarketValued')
        .map((account) => ({
          value: String(account.id),
          label: `${account.name} (${account.currencyCode})`,
        }));
    }

    if (operationType === 'Transfer') {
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

  const accountKindOptions = useMemo(
    () => [
      { value: 'CapitalProtected' as const, label: t('investments.accountKind.CapitalProtected') },
      { value: 'MarketValued' as const, label: t('investments.accountKind.MarketValued') },
    ],
    [t]
  );

  const accountLiquidityOptions = useMemo(
    () => [
      { value: 'Instant' as const, label: t('investments.accountLiquidity.Instant') },
      { value: 'Delayed' as const, label: t('investments.accountLiquidity.Delayed') },
      {
        value: 'LockedUntilRetirement' as const,
        label: t('investments.accountLiquidity.LockedUntilRetirement'),
      },
    ],
    [t]
  );

  const resetAccountForm = () => {
    setEditingAccountId(null);
    setAccountName('');
    setAccountCurrencyCode('PLN');
    setAccountKind('CapitalProtected');
    setAccountLiquidity('Instant');
    setAccountModalError('');
  };

  const resetLoanForm = () => {
    setEditingLoanId(null);
    setLoanName('');
    setLoanPurpose('');
    setLoanModalError('');
  };

  const resetOperationForm = () => {
    setEditingOperationId(null);
    setOperationType('Deposit');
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

  const closeLoanModal = () => {
    if (saving) {
      return;
    }

    setLoanModalOpen(false);
    resetLoanForm();
  };

  const closeAccountModal = () => {
    if (saving) {
      return;
    }

    setAccountModalOpen(false);
    resetAccountForm();
  };

  const closeOperationModal = () => {
    if (saving) {
      return;
    }

    setOperationModalOpen(false);
    resetOperationForm();
  };

  const openAddLoanModal = () => {
    resetLoanForm();
    setLoanModalOpen(true);
  };

  const openAddAccountModal = () => {
    resetAccountForm();
    setAccountModalOpen(true);
  };

  const openOperationModal = (options: OpenOperationOptions) => {
    setEditingOperationId(null);
    setOperationType(options.type);
    setOperationAmount('');
    setOperationDestinationAmount('');
    setOperationCurrentAccountValue('');
    setOperationDate(getDefaultDateForOperation(options.type));
    setSourceAccountId(options.sourceAccountId ? String(options.sourceAccountId) : '');
    setDestinationAccountId(options.destinationAccountId ? String(options.destinationAccountId) : '');
    setSourceAccountLocked(options.sourceAccountId !== undefined);
    setDestinationAccountLocked(options.destinationAccountId !== undefined);
    setInterestYear(String(new Date().getUTCFullYear()));
    setOperationNotes('');
    setOperationModalError('');
    setOperationModalOpen(true);
  };

  const submitAccount = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();

    const normalizedName = accountName.trim();
    const normalizedCurrency = accountCurrencyCode.trim().toUpperCase();

    if (!normalizedName) {
      setAccountModalError(t('investments.edit.accountNameRequired'));
      return;
    }

    if (!/^[A-Z]{3}$/.test(normalizedCurrency)) {
      setAccountModalError(t('investments.edit.accountCurrencyInvalid'));
      return;
    }

    try {
      setSaving(true);
      setAccountModalError('');

      const payload = {
        name: normalizedName,
        currencyCode: normalizedCurrency,
        kind: accountKind,
        liquidity: accountLiquidity,
      };

      if (editingAccountId) {
        await updateInvestmentsAccount(editingAccountId, payload);
      } else {
        await createInvestmentsAccount(payload);
      }

      setAccountModalOpen(false);
      resetAccountForm();
      await loadData();
      onChanged();
    } catch (err) {
      setAccountModalError((err as ApiError).message || t('common.error'));
    } finally {
      setSaving(false);
    }
  };

  const submitLoan = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();

    if (!loanName.trim()) {
      setLoanModalError(t('investments.edit.loanNameRequired'));
      return;
    }

    try {
      setSaving(true);
      setLoanModalError('');

      const payload = {
        name: loanName.trim(),
        purpose: loanPurpose.trim(),
      };

      if (editingLoanId) {
        await updateInvestmentsLoan(editingLoanId, payload);
      } else {
        await createInvestmentsLoan(payload);
      }

      setLoanModalOpen(false);
      resetLoanForm();
      await loadData();
      onChanged();
    } catch (err) {
      setLoanModalError((err as ApiError).message || t('common.error'));
    } finally {
      setSaving(false);
    }
  };

  const submitOperation = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();

    const sourceId = requiresSourceAccount ? Number(sourceAccountId) : undefined;
    const destinationId = requiresDestinationAccount ? Number(destinationAccountId) : undefined;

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
      await loadData();
      onChanged();
    } catch (err) {
      setOperationModalError((err as ApiError).message || t('common.error'));
    } finally {
      setSaving(false);
    }
  };

  const onEditLoan = (loan: LoanItem) => {
    setEditingLoanId(loan.id);
    setLoanName(loan.name);
    setLoanPurpose(loan.purpose);
    setLoanModalError('');
    setLoanModalOpen(true);
  };

  const onEditAccount = (account: AccountItem) => {
    setEditingAccountId(account.id);
    setAccountName(account.name);
    setAccountCurrencyCode(account.currencyCode);
    setAccountKind(account.kind);
    setAccountLiquidity(account.liquidity);
    setAccountModalError('');
    setAccountModalOpen(true);
  };

  const onEditOperation = (operation: OperationItem) => {
    setEditingOperationId(operation.id);
    setOperationType(operation.type);
    setOperationAmount(String(operation.amount));
    setOperationDestinationAmount(operation.destinationAmount ? String(operation.destinationAmount) : '');
    setOperationCurrentAccountValue('');
    setOperationDate(operation.date.slice(0, 10));
    setSourceAccountId(operation.sourceAccountId ? String(operation.sourceAccountId) : '');
    setDestinationAccountId(operation.destinationAccountId ? String(operation.destinationAccountId) : '');
    setSourceAccountLocked(false);
    setDestinationAccountLocked(false);
    setInterestYear(operation.interestYear ? String(operation.interestYear) : String(new Date().getUTCFullYear()));
    setOperationNotes(operation.notes ?? '');
    setOperationModalError('');
    setOperationModalOpen(true);
  };

  const onDeleteLoan = async (loan: LoanItem) => {
    if (!window.confirm(t('investments.edit.confirmDeleteLoan', { name: loan.name }))) {
      return;
    }

    try {
      setSaving(true);
      setPageError('');
      await deleteInvestmentsLoan(loan.id);
      await loadData();
      onChanged();
    } catch (err) {
      setPageError((err as ApiError).message || t('common.error'));
    } finally {
      setSaving(false);
    }
  };

  const onArchiveAccount = async (account: AccountItem) => {
    if (!window.confirm(t('investments.edit.confirmArchiveAccount', { name: account.name }))) {
      return;
    }

    try {
      setSaving(true);
      setPageError('');
      await archiveInvestmentsAccount(account.id);
      await loadData();
      onChanged();
    } catch (err) {
      setPageError((err as ApiError).message || t('common.error'));
    } finally {
      setSaving(false);
    }
  };

  const onDeleteOperation = async (operation: OperationItem) => {
    if (!window.confirm(t('investments.edit.confirmDeleteOperation'))) {
      return;
    }

    try {
      setSaving(true);
      setPageError('');
      await deleteInvestmentOperation(operation.id);
      await loadData();
      onChanged();
    } catch (err) {
      setPageError((err as ApiError).message || t('common.error'));
    } finally {
      setSaving(false);
    }
  };

  return {
    loading,
    saving,
    pageError,
    accountModalError,
    loanModalError,
    operationModalError,
    nonLoanAccounts,
    loans,
    operations,
    isAccountModalOpen,
    isLoanModalOpen,
    isOperationModalOpen,
    isEditingAccount: editingAccountId !== null,
    isEditingLoan: editingLoanId !== null,
    isEditingOperation: editingOperationId !== null,
    accountName,
    accountCurrencyCode,
    accountKind,
    accountLiquidity,
    loanName,
    loanPurpose,
    operationTypeLabel,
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
    accountKindOptions,
    accountLiquidityOptions,
    sourceAccountOptions,
    destinationAccountOptions,
    setAccountName,
    setAccountCurrencyCode,
    setAccountKind,
    setAccountLiquidity,
    setLoanName,
    setLoanPurpose,
    setOperationAmount,
    setOperationDestinationAmount,
    setOperationCurrentAccountValue,
    setOperationDate,
    setSourceAccountId,
    setDestinationAccountId,
    setInterestYear,
    setOperationNotes,
    openAddAccountModal,
    openAddLoanModal,
    closeAccountModal,
    closeLoanModal,
    closeOperationModal,
    submitAccount,
    submitLoan,
    submitOperation,
    onEditAccount,
    onEditLoan,
    onEditOperation,
    onArchiveAccount,
    onDeleteLoan,
    onDeleteOperation,
    onAddDeposit: (account: AccountItem) => openOperationModal({ type: 'Deposit', destinationAccountId: account.id }),
    onAddWithdrawal: (account: AccountItem) => openOperationModal({ type: 'Withdrawal', sourceAccountId: account.id }),
    onAddIncomeCredit: (account: AccountItem) => openOperationModal({ type: 'IncomeCredit', destinationAccountId: account.id }),
    onAddMarketValuation: (account: AccountItem) => openOperationModal({ type: 'MarketValuationAdjustment', destinationAccountId: account.id }),
    onAddTransfer: (account: AccountItem) => openOperationModal({ type: 'Transfer', sourceAccountId: account.id }),
    onAddLoanDisbursement: (loan: LoanItem) => openOperationModal({ type: 'LoanDisbursement', destinationAccountId: loan.id }),
    onAddLoanRepayment: (loan: LoanItem) => openOperationModal({ type: 'LoanRepayment', sourceAccountId: loan.id }),
    onAddLoanInterest: (loan: LoanItem) => openOperationModal({ type: 'LoanInterestAccrual', destinationAccountId: loan.id }),
  };
}
