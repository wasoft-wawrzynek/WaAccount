import { useCallback, useEffect, useMemo, useState, type FormEvent } from 'react';
import { useTranslation } from 'react-i18next';
import type { ApiError } from '../../../api';
import {
  createInvestmentOperation,
  createInvestmentsLoan,
  deleteInvestmentOperation,
  deleteInvestmentsLoan,
  getInvestmentsHistory,
  getInvestmentsLoans,
  updateInvestmentOperation,
  updateInvestmentsLoan,
} from '../../../api/investments/endpoints';
import type { InvestmentOperationType, LoanItem, OperationItem } from '../../../api/investments/models';
import { formatCurrency, toUtcIsoDate } from '../helpers';

interface Props {
  onChanged: () => void;
}

export function useEditViewController({ onChanged }: Props) {
  const { t } = useTranslation();
  const [loading, setLoading] = useState(true);
  const [pageError, setPageError] = useState('');
  const [loanModalError, setLoanModalError] = useState('');
  const [operationModalError, setOperationModalError] = useState('');
  const [saving, setSaving] = useState(false);
  const [loans, setLoans] = useState<LoanItem[]>([]);
  const [operations, setOperations] = useState<OperationItem[]>([]);
  const [isLoanModalOpen, setLoanModalOpen] = useState(false);
  const [isOperationModalOpen, setOperationModalOpen] = useState(false);

  const [editingLoanId, setEditingLoanId] = useState<number | null>(null);
  const [loanName, setLoanName] = useState('');
  const [loanPurpose, setLoanPurpose] = useState('');

  const [editingOperationId, setEditingOperationId] = useState<number | null>(null);
  const [operationType, setOperationType] = useState<InvestmentOperationType>('Deposit');
  const [operationAmount, setOperationAmount] = useState('');
  const [operationDate, setOperationDate] = useState(new Date().toISOString().slice(0, 10));
  const [selectedLoanId, setSelectedLoanId] = useState('');
  const [interestYear, setInterestYear] = useState(String(new Date().getUTCFullYear()));
  const [operationNotes, setOperationNotes] = useState('');

  const requiresLoan = operationType === 'LoanDisbursement' || operationType === 'LoanRepayment' || operationType === 'LoanInterestAccrual';
  const requiresInterestYear = operationType === 'LoanInterestAccrual';

  const loadData = useCallback(async () => {
    try {
      setLoading(true);
      setPageError('');
      const [loansData, historyData] = await Promise.all([getInvestmentsLoans(), getInvestmentsHistory()]);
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

  const loanOptions = useMemo(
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
    setSelectedLoanId('');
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

  const openAddOperationModal = () => {
    resetOperationForm();
    setOperationModalOpen(true);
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

    if (requiresLoan && !selectedLoanId) {
      setOperationModalError(t('investments.edit.loanRequired'));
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
        loanId: requiresLoan ? Number(selectedLoanId) : undefined,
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

  const onEditOperation = (operation: OperationItem) => {
    setEditingOperationId(operation.id);
    setOperationType(operation.type);
    setOperationAmount(String(operation.amount));
    setOperationDate(operation.date.slice(0, 10));
    setSelectedLoanId(operation.loanId ? String(operation.loanId) : '');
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
    loanModalError,
    operationModalError,
    loans,
    operations,
    isLoanModalOpen,
    isOperationModalOpen,
    isEditingLoan: editingLoanId !== null,
    isEditingOperation: editingOperationId !== null,
    loanName,
    loanPurpose,
    operationType,
    operationAmount,
    operationDate,
    selectedLoanId,
    interestYear,
    operationNotes,
    requiresLoan,
    requiresInterestYear,
    loanOptions,
    operationTypeOptions,
    setLoanName,
    setLoanPurpose,
    setOperationType,
    setOperationAmount,
    setOperationDate,
    setSelectedLoanId,
    setInterestYear,
    setOperationNotes,
    openAddLoanModal,
    openAddOperationModal,
    closeLoanModal,
    closeOperationModal,
    submitLoan,
    submitOperation,
    onEditLoan,
    onEditOperation,
    onDeleteLoan,
    onDeleteOperation,
  };
}
