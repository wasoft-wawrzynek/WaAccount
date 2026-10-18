import { useCallback, useEffect, useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import type { ApiError } from '../../api';
import {
  createInvestmentOperation,
  createInvestmentsLoan,
  deleteInvestmentOperation,
  deleteInvestmentsLoan,
  getInvestmentsHistory,
  getInvestmentsLoans,
  updateInvestmentOperation,
  updateInvestmentsLoan,
} from '../../api/investments/endpoints';
import type { InvestmentOperationType, LoanItem, OperationItem } from '../../api/investments/models';
import { AppButton } from '../../components/ui/AppButton';
import { AppSelect } from '../../components/ui/AppSelect';
import { formatCurrency, formatDate, toUtcIsoDate } from './helpers';

interface Props {
  onChanged: () => void;
}

export function EditView({ onChanged }: Props) {
  const { t } = useTranslation();
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [saving, setSaving] = useState(false);
  const [loans, setLoans] = useState<LoanItem[]>([]);
  const [operations, setOperations] = useState<OperationItem[]>([]);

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
      setError('');
      const [loansData, historyData] = await Promise.all([getInvestmentsLoans(), getInvestmentsHistory()]);
      setLoans(loansData);
      setOperations(historyData);
    } catch (err) {
      setError((err as ApiError).message || t('common.error'));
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
      { value: 'Deposit', label: t('investments.types.Deposit') },
      { value: 'Withdrawal', label: t('investments.types.Withdrawal') },
      { value: 'LoanDisbursement', label: t('investments.types.LoanDisbursement') },
      { value: 'LoanRepayment', label: t('investments.types.LoanRepayment') },
      { value: 'LoanInterestAccrual', label: t('investments.types.LoanInterestAccrual') },
    ],
    [t]
  );

  const resetLoanForm = () => {
    setEditingLoanId(null);
    setLoanName('');
    setLoanPurpose('');
  };

  const resetOperationForm = () => {
    setEditingOperationId(null);
    setOperationType('Deposit');
    setOperationAmount('');
    setOperationDate(new Date().toISOString().slice(0, 10));
    setSelectedLoanId('');
    setInterestYear(String(new Date().getUTCFullYear()));
    setOperationNotes('');
  };

  const submitLoan = async (event: React.FormEvent) => {
    event.preventDefault();

    if (!loanName.trim()) {
      setError(t('investments.edit.loanNameRequired'));
      return;
    }

    try {
      setSaving(true);
      setError('');

      const payload = {
        name: loanName.trim(),
        purpose: loanPurpose.trim(),
      };

      if (editingLoanId) {
        await updateInvestmentsLoan(editingLoanId, payload);
      } else {
        await createInvestmentsLoan(payload);
      }

      resetLoanForm();
      await loadData();
      onChanged();
    } catch (err) {
      setError((err as ApiError).message || t('common.error'));
    } finally {
      setSaving(false);
    }
  };

  const submitOperation = async (event: React.FormEvent) => {
    event.preventDefault();

    const amount = Number(operationAmount);
    if (!Number.isFinite(amount) || amount <= 0) {
      setError(t('investments.edit.amountPositive'));
      return;
    }

    if (requiresLoan && !selectedLoanId) {
      setError(t('investments.edit.loanRequired'));
      return;
    }

    if (requiresInterestYear && !interestYear) {
      setError(t('investments.edit.interestYearRequired'));
      return;
    }

    try {
      setSaving(true);
      setError('');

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

      resetOperationForm();
      await loadData();
      onChanged();
    } catch (err) {
      setError((err as ApiError).message || t('common.error'));
    } finally {
      setSaving(false);
    }
  };

  const onEditLoan = (loan: LoanItem) => {
    setEditingLoanId(loan.id);
    setLoanName(loan.name);
    setLoanPurpose(loan.purpose);
  };

  const onEditOperation = (operation: OperationItem) => {
    setEditingOperationId(operation.id);
    setOperationType(operation.type);
    setOperationAmount(String(operation.amount));
    setOperationDate(operation.date.slice(0, 10));
    setSelectedLoanId(operation.loanId ? String(operation.loanId) : '');
    setInterestYear(operation.interestYear ? String(operation.interestYear) : String(new Date().getUTCFullYear()));
    setOperationNotes(operation.notes ?? '');
  };

  const onDeleteLoan = async (loan: LoanItem) => {
    if (!window.confirm(t('investments.edit.confirmDeleteLoan', { name: loan.name }))) {
      return;
    }

    try {
      setSaving(true);
      setError('');
      await deleteInvestmentsLoan(loan.id);
      await loadData();
      onChanged();
    } catch (err) {
      setError((err as ApiError).message || t('common.error'));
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
      setError('');
      await deleteInvestmentOperation(operation.id);
      await loadData();
      onChanged();
    } catch (err) {
      setError((err as ApiError).message || t('common.error'));
    } finally {
      setSaving(false);
    }
  };

  if (loading) {
    return <div className="text-sm font-semibold text-light-600 dark:text-gray-300">{t('common.loading')}</div>;
  }

  return (
    <div className="space-y-6">
      {error ? (
        <div className="rounded-xl border border-red-400/40 bg-red-500/10 px-4 py-3 text-sm text-red-700 dark:text-red-300">
          {error}
        </div>
      ) : null}

      <section className="rounded-2xl border border-primary-600/20 dark:border-primary-500/20 bg-white/60 dark:bg-dark-800/60 backdrop-blur-sm p-4 sm:p-5 space-y-4">
        <h3 className="text-lg font-bold text-dark-900 dark:text-white">{t('investments.edit.loansTitle')}</h3>

        <form onSubmit={submitLoan} className="grid grid-cols-1 md:grid-cols-3 gap-3">
          <input
            value={loanName}
            onChange={(event) => setLoanName(event.target.value)}
            placeholder={t('investments.edit.loanNamePlaceholder')}
            className="h-11 px-3 rounded-xl border border-light-300 dark:border-dark-600 bg-light-50/70 dark:bg-black/40"
          />
          <input
            value={loanPurpose}
            onChange={(event) => setLoanPurpose(event.target.value)}
            placeholder={t('investments.edit.loanPurposePlaceholder')}
            className="h-11 px-3 rounded-xl border border-light-300 dark:border-dark-600 bg-light-50/70 dark:bg-black/40"
          />
          <div className="flex gap-2">
            <AppButton variant="primary" type="submit" isLoading={saving}>
              {editingLoanId ? t('common.save') : t('common.add')}
            </AppButton>
            {editingLoanId ? (
              <AppButton variant="secondary" type="button" onClick={resetLoanForm} disabled={saving}>
                {t('common.discard')}
              </AppButton>
            ) : null}
          </div>
        </form>

        <div className="grid gap-2">
          {loans.map((loan) => (
            <div key={loan.id} className="flex flex-wrap items-center justify-between gap-3 p-3 rounded-xl border border-primary-600/10 dark:border-primary-500/10">
              <div className="min-w-0">
                <p className="font-semibold text-dark-900 dark:text-white truncate">{loan.name}</p>
                <p className="text-xs text-light-600 dark:text-gray-400 truncate">{loan.purpose || '—'}</p>
              </div>
              <div className="flex items-center gap-2">
                <span className="font-bold text-dark-900 dark:text-primary-300">{formatCurrency(loan.balance)}</span>
                <button type="button" onClick={() => onEditLoan(loan)} className="text-xs font-bold text-primary-700 dark:text-primary-300">{t('common.edit')}</button>
                <button type="button" onClick={() => onDeleteLoan(loan)} className="text-xs font-bold text-red-600 dark:text-red-400">{t('common.delete')}</button>
              </div>
            </div>
          ))}
        </div>
      </section>

      <section className="rounded-2xl border border-primary-600/20 dark:border-primary-500/20 bg-white/60 dark:bg-dark-800/60 backdrop-blur-sm p-4 sm:p-5 space-y-4">
        <h3 className="text-lg font-bold text-dark-900 dark:text-white">{t('investments.edit.operationsTitle')}</h3>

        <form onSubmit={submitOperation} className="grid grid-cols-1 md:grid-cols-2 xl:grid-cols-3 gap-3">
          <div>
            <label className="text-xs font-bold uppercase tracking-wide text-light-600 dark:text-gray-400">{t('investments.edit.typeLabel')}</label>
            <AppSelect
              value={operationType}
              onChange={(value) => setOperationType(value as InvestmentOperationType)}
              options={operationTypeOptions}
            />
          </div>

          <div>
            <label className="text-xs font-bold uppercase tracking-wide text-light-600 dark:text-gray-400">{t('investments.edit.amountLabel')}</label>
            <input
              type="number"
              step="0.01"
              min="0.01"
              value={operationAmount}
              onChange={(event) => setOperationAmount(event.target.value)}
              className="h-11 w-full px-3 rounded-xl border border-light-300 dark:border-dark-600 bg-light-50/70 dark:bg-black/40"
            />
          </div>

          <div>
            <label className="text-xs font-bold uppercase tracking-wide text-light-600 dark:text-gray-400">{t('investments.edit.dateLabel')}</label>
            <input
              type="date"
              value={operationDate}
              onChange={(event) => setOperationDate(event.target.value)}
              className="h-11 w-full px-3 rounded-xl border border-light-300 dark:border-dark-600 bg-light-50/70 dark:bg-black/40"
            />
          </div>

          {requiresLoan ? (
            <div>
              <label className="text-xs font-bold uppercase tracking-wide text-light-600 dark:text-gray-400">{t('investments.edit.loanLabel')}</label>
              <AppSelect
                value={selectedLoanId}
                onChange={setSelectedLoanId}
                options={loanOptions}
              />
            </div>
          ) : null}

          {requiresInterestYear ? (
            <div>
              <label className="text-xs font-bold uppercase tracking-wide text-light-600 dark:text-gray-400">{t('investments.edit.interestYearLabel')}</label>
              <input
                type="number"
                min="2000"
                max="2100"
                value={interestYear}
                onChange={(event) => setInterestYear(event.target.value)}
                className="h-11 w-full px-3 rounded-xl border border-light-300 dark:border-dark-600 bg-light-50/70 dark:bg-black/40"
              />
            </div>
          ) : null}

          <div className="xl:col-span-2">
            <label className="text-xs font-bold uppercase tracking-wide text-light-600 dark:text-gray-400">{t('investments.edit.notesLabel')}</label>
            <input
              value={operationNotes}
              onChange={(event) => setOperationNotes(event.target.value)}
              className="h-11 w-full px-3 rounded-xl border border-light-300 dark:border-dark-600 bg-light-50/70 dark:bg-black/40"
            />
          </div>

          <div className="flex gap-2 items-end">
            <AppButton variant="primary" type="submit" isLoading={saving}>
              {editingOperationId ? t('common.save') : t('common.add')}
            </AppButton>
            {editingOperationId ? (
              <AppButton variant="secondary" type="button" onClick={resetOperationForm} disabled={saving}>
                {t('common.discard')}
              </AppButton>
            ) : null}
          </div>
        </form>

        <div className="overflow-x-auto">
          <table className="min-w-full text-sm">
            <thead>
              <tr className="text-left text-light-600 dark:text-gray-400 border-b border-primary-600/15 dark:border-primary-500/15">
                <th className="py-2 pr-3">{t('investments.analysis.table.date')}</th>
                <th className="py-2 pr-3">{t('investments.analysis.table.type')}</th>
                <th className="py-2 pr-3">{t('investments.analysis.table.loan')}</th>
                <th className="py-2 pr-3">{t('investments.analysis.table.amount')}</th>
                <th className="py-2 pr-3"></th>
              </tr>
            </thead>
            <tbody>
              {operations.map((item) => (
                <tr key={item.id} className="border-b border-primary-600/10 dark:border-primary-500/10">
                  <td className="py-2 pr-3 text-dark-800 dark:text-gray-200">{formatDate(item.date)}</td>
                  <td className="py-2 pr-3 text-dark-800 dark:text-gray-200">{t(`investments.types.${item.type}`)}</td>
                  <td className="py-2 pr-3 text-light-700 dark:text-gray-300">{item.loanName ?? '—'}</td>
                  <td className="py-2 pr-3 font-semibold text-dark-900 dark:text-primary-300">{formatCurrency(item.amount)}</td>
                  <td className="py-2 pr-3">
                    <div className="flex items-center gap-2 justify-end">
                      <button type="button" onClick={() => onEditOperation(item)} className="text-xs font-bold text-primary-700 dark:text-primary-300">{t('common.edit')}</button>
                      <button type="button" onClick={() => onDeleteOperation(item)} className="text-xs font-bold text-red-600 dark:text-red-400">{t('common.delete')}</button>
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </section>
    </div>
  );
}
