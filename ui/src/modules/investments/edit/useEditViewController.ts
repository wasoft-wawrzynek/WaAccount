import { useCallback, useEffect, useMemo, useState, type FormEvent } from 'react';
import { useTranslation } from 'react-i18next';
import type { ApiError } from '../../../api';
import {
  archiveInvestmentsAccount,
  createInvestmentsAccount,
  createInvestmentsLoan,
  deleteInvestmentsLoan,
  getInvestmentsAccounts,
  getInvestmentsLoans,
  updateInvestmentsAccount,
  updateInvestmentsLoan,
} from '../../../api/investments/endpoints';
import {
  InvestmentAccountKind,
  InvestmentAccountLiquidity,
  type AccountItem,
  type LoanItem,
} from '../../../api/investments/models';
import { MAIN_CURRENCY_CODE } from '../currency';

interface Props {
  onChanged: () => void;
  refreshToken: number;
}

export function useEditViewController({ onChanged, refreshToken }: Props) {
  const { t } = useTranslation();
  const [loading, setLoading] = useState(true);
  const [pageError, setPageError] = useState('');
  const [accountModalError, setAccountModalError] = useState('');
  const [loanModalError, setLoanModalError] = useState('');
  const [saving, setSaving] = useState(false);
  const [accounts, setAccounts] = useState<AccountItem[]>([]);
  const [loans, setLoans] = useState<LoanItem[]>([]);
  const [isAccountModalOpen, setAccountModalOpen] = useState(false);
  const [isLoanModalOpen, setLoanModalOpen] = useState(false);

  const [editingAccountId, setEditingAccountId] = useState<number | null>(null);
  const [accountName, setAccountName] = useState('');
  const [accountCurrencyCode, setAccountCurrencyCode] = useState(MAIN_CURRENCY_CODE);
  const [accountKind, setAccountKind] = useState<InvestmentAccountKind>(InvestmentAccountKind.CapitalProtected);
  const [accountLiquidity, setAccountLiquidity] = useState<InvestmentAccountLiquidity>(InvestmentAccountLiquidity.Instant);

  const [editingLoanId, setEditingLoanId] = useState<number | null>(null);
  const [loanName, setLoanName] = useState('');
  const [loanPurpose, setLoanPurpose] = useState('');

  const loadData = useCallback(async () => {
    try {
      setLoading(true);
      setPageError('');
      const [accountsData, loansData] = await Promise.all([
        getInvestmentsAccounts(),
        getInvestmentsLoans(),
      ]);
      setAccounts(accountsData);
      setLoans(loansData);
    } catch (err) {
      setPageError((err as ApiError).message || t('common.error'));
    } finally {
      setLoading(false);
    }
  }, [t]);

  useEffect(() => {
    loadData();
  }, [loadData, refreshToken]);

  const nonLoanAccounts = useMemo(
    () => accounts.filter((account) => account.kind !== InvestmentAccountKind.Loan),
    [accounts]
  );

  const accountKindOptions = useMemo(
    () => [
      { value: InvestmentAccountKind.CapitalProtected, label: t('investments.accountKind.CapitalProtected') },
      { value: InvestmentAccountKind.MarketValued, label: t('investments.accountKind.MarketValued') },
    ],
    [t]
  );

  const accountLiquidityOptions = useMemo(
    () => [
      { value: InvestmentAccountLiquidity.Instant, label: t('investments.accountLiquidity.Instant') },
      { value: InvestmentAccountLiquidity.Delayed, label: t('investments.accountLiquidity.Delayed') },
      {
        value: InvestmentAccountLiquidity.LockedUntilRetirement,
        label: t('investments.accountLiquidity.LockedUntilRetirement'),
      },
    ],
    [t]
  );

  const resetAccountForm = () => {
    setEditingAccountId(null);
    setAccountName('');
    setAccountCurrencyCode(MAIN_CURRENCY_CODE);
    setAccountKind(InvestmentAccountKind.CapitalProtected);
    setAccountLiquidity(InvestmentAccountLiquidity.Instant);
    setAccountModalError('');
  };

  const resetLoanForm = () => {
    setEditingLoanId(null);
    setLoanName('');
    setLoanPurpose('');
    setLoanModalError('');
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

  const openAddLoanModal = () => {
    resetLoanForm();
    setLoanModalOpen(true);
  };

  const openAddAccountModal = () => {
    resetAccountForm();
    setAccountModalOpen(true);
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

  return {
    loading,
    saving,
    pageError,
    accountModalError,
    loanModalError,
    nonLoanAccounts,
    loans,
    isAccountModalOpen,
    isLoanModalOpen,
    isEditingAccount: editingAccountId !== null,
    isEditingLoan: editingLoanId !== null,
    accountName,
    accountCurrencyCode,
    accountKind,
    accountLiquidity,
    loanName,
    loanPurpose,
    accountKindOptions,
    accountLiquidityOptions,
    setAccountName,
    setAccountCurrencyCode,
    setAccountKind,
    setAccountLiquidity,
    setLoanName,
    setLoanPurpose,
    openAddAccountModal,
    openAddLoanModal,
    closeAccountModal,
    closeLoanModal,
    submitAccount,
    submitLoan,
    onEditAccount,
    onEditLoan,
    onArchiveAccount,
    onDeleteLoan,
  };
}
