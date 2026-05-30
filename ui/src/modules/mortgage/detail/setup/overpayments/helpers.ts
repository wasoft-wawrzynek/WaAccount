import type { Overpayment } from '../../../../../api/mortgage/models';
import { toInputDate } from '../../../shared/helpers';

export interface EditableOverpayment {
  key: string;
  id: number | null;
  amount: string;
  paymentDate: string;
  accruedInterest: number;
  principalReduction: number;
  isDeleted: boolean;
}

export const mapOverpaymentsToDraftRows = (rows: Overpayment[]): EditableOverpayment[] =>
  [...rows]
    .sort((a, b) => {
      const dateDiff = new Date(a.paymentDate).getTime() - new Date(b.paymentDate).getTime();
      if (dateDiff !== 0) {
        return dateDiff;
      }

      return a.id - b.id;
    })
    .map((row) => ({
      key: `existing-${row.id}`,
      id: row.id,
      amount: row.amount.toFixed(2),
      paymentDate: toInputDate(row.paymentDate),
      accruedInterest: row.accruedInterest,
      principalReduction: row.principalReduction,
      isDeleted: false
    }));

export const cloneOverpaymentDraft = (rows: EditableOverpayment[]): EditableOverpayment[] =>
  rows.map((row) => ({ ...row }));

export const createNewOverpaymentDraft = (key: string): EditableOverpayment => ({
  key,
  id: null,
  amount: '',
  paymentDate: '',
  accruedInterest: 0,
  principalReduction: 0,
  isDeleted: false
});

const toComparableAmount = (value: string): number | null => {
  const parsed = Number.parseFloat(value);
  if (!Number.isFinite(parsed)) {
    return null;
  }

  return Number(parsed.toFixed(2));
};

export const hasOverpaymentsDraftChanges = (
  baselineRows: EditableOverpayment[],
  draftRows: EditableOverpayment[]
): boolean => {
  if (baselineRows.length !== draftRows.length) {
    return true;
  }

  return draftRows.some((row, index) => {
    const baseline = baselineRows[index];
    if (!baseline) {
      return true;
    }

    return (
      row.id !== baseline.id ||
      row.isDeleted !== baseline.isDeleted ||
      row.paymentDate !== baseline.paymentDate ||
      toComparableAmount(row.amount) !== toComparableAmount(baseline.amount)
    );
  });
};