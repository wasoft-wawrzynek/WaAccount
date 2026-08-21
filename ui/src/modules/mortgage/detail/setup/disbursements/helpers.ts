import type { Disbursement } from '../../../../../api/mortgage/models';
import { toInputDate } from '../../../shared/helpers';

export interface EditableDisbursement {
  id: number;
  amount: number;
  baselineDate: string;
  draftDate: string;
}

export const mapDisbursementsToDraftRows = (rows: Disbursement[]): EditableDisbursement[] =>
  [...rows]
    .sort((a, b) => b.id - a.id)
    .map((row) => {
      const normalized = toInputDate(row.disbursementDate);
      return {
        id: row.id,
        amount: row.amount,
        baselineDate: normalized,
        draftDate: normalized
      };
    });

export const cloneDisbursementDraft = (rows: EditableDisbursement[]): EditableDisbursement[] =>
  rows.map((row) => ({ ...row }));

export const hasDisbursementDraftChanges = (rows: EditableDisbursement[]): boolean =>
  rows.some((row) => row.baselineDate !== row.draftDate);