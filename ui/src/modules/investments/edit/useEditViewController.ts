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
import { formatCurrency, toUtcIsoDate } from '../helpers';

interface Props {
  onChanged: () => void;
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
  const [operationDate, setOperationDate] = useState(new Date().toISOString().slice(0, 10));
  const [sourceAccountId, setSourceAccountId] = useState('');
  const [destinationAccountId, setDestinationAccountId] = useState('');
  const [interestYear, setInterestYear] = useState(String(new Date().getUTCFullYear()));
  const [operationNotes, setOperationNotes] = useState('');

  const requiresSourceAccount = operationType === 'Withdrawal' || operationType === 'LoanDisbursement' || operationType === 'LoanRepayment';
  const requiresDestinationAccount = operationType === 'Deposit' || operationType === 'LoanDisbursement' || operationType === 'LoanRepayment' || operationType === 'LoanInterestAccrual';
  const requiresInterestYear = operationType === 'LoanInterestAccrual';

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

  const nonLoanAccountOptions = useMemo(
    () =>
      accounts
        .filter((account) => account.kind !== 'Loan' && !account.isArchived)
        .map((account) => ({ value: String(account.id), label: `${account.name} (${account.currencyCode})` })),
    [accounts]
  );

  const loanAccountOptions = useMemo(
    () => loans.map((loan) => ({ value: String(loan.id), label: `${loan.name} (${formatCurrency(loan.balance)})` })),
    [loans]
  );

  const operationTypeOptions = useMemo(
    () => [
      { value: 'Deposit' as const, label: t('investments.types.Deposit') },
      { value: 'Withdrawal' as const, label: t('investments.types.Withdrawal') },
      { value: 'LoanDisbursement' as const, label: t('investments.types.LoanDisbursement') },
      { value: 'LoanRepayment' as const, label: t('investments.types.LoanRepayment') },
      { value: 'LoanInterestAccrual' as const, label: t('investments.types.LoanInterestAccrual') },
    ],
    [t]
  );

  const sourceAccountOptions = useMemo(() => {
    if (operationType === 'Withdrawal' || operationType === 'LoanDisbursement') {
      return nonLoanAccountOptions;
    }

    if (operationType === 'LoanRepayment') {
      return loanAccountOptions;
    }

    return [];
  }, [operationType, nonLoanAccountOptions, loanAccountOptions]);

  const destinationAccountOptions = useMemo(() => {
    if (operationType === 'Deposit' || operationType === 'LoanRepayment') {
      return nonLoanAccountOptions;
    }

    if (operationType === 'LoanDisbursement' || operationType === 'LoanInterestAccrual') {
      return loanAccountOptions;
    }

    return [];
  }, [operationType, nonLoanAccountOptions, loanAccountOptions]);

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
    setOperationDate(new Date().toISOString().slice(0, 10));
    setSourceAccountId('');
    setDestinationAccountId('');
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

  const openAddOperationModal = () => {
    resetOperationForm();
    setOperationModalOpen(true);
  };

  const onOperationTypeChange = (value: InvestmentOperationType) => {
    setOperationType(value);
    setSourceAccountId('');
    setDestinationAccountId('');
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

    const amount = Number(operationAmount);
    if (!Number.isFinite(amount) || amount <= 0) {
      setOperationModalError(t('investments.edit.amountPositive'));
      return;
    }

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

    try {
      setSaving(true);
      setOperationModalError('');

      const payload = {
        type: operationType,
        amount,
        date: toUtcIsoDate(operationDate),
        sourceAccountId: requiresSourceAccount ? Number(sourceAccountId) : undefined,
        destinationAccountId: requiresDestinationAccount ? Number(destinationAccountId) : undefined,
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
    setOperationDate(operation.date.slice(0, 10));
    setSourceAccountId(operation.sourceAccountId ? String(operation.sourceAccountId) : '');
    setDestinationAccountId(operation.destinationAccountId ? String(operation.destinationAccountId) : '');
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
    accounts,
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
    operationType,
    operationAmount,
    operationDate,
    sourceAccountId,
    destinationAccountId,
    interestYear,
    operationNotes,
    requiresSourceAccount,
    requiresDestinationAccount,
    requiresInterestYear,
    accountKindOptions,
    accountLiquidityOptions,
    sourceAccountOptions,
    destinationAccountOptions,
    operationTypeOptions,
    setAccountName,
    setAccountCurrencyCode,
    setAccountKind,
    setAccountLiquidity,
    setLoanName,
    setLoanPurpose,
    setOperationType: onOperationTypeChange,
    setOperationAmount,
    setOperationDate,
    setSourceAccountId,
    setDestinationAccountId,
    setInterestYear,
    setOperationNotes,
    openAddAccountModal,
    openAddLoanModal,
    openAddOperationModal,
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
  };
}
