import {
  createExternalFlowOperation,
  createIncomeCreditOperation,
  createLoanInterestAccrualOperation,
  createMarketValuationAdjustmentOperation,
  createTransferOperation,
  updateExternalFlowOperation,
  updateIncomeCreditOperation,
  updateLoanInterestAccrualOperation,
  updateMarketValuationAdjustmentOperation,
  updateTransferOperation,
} from '../../../api/investments/endpoints';
import { toUtcIsoDate } from '../shared/helpers';
import type { OperationValues } from './operationForm';
import { OperationKind } from './operationKinds';

/** Creates (`operationId` null) or updates an operation through the endpoint that stores its kind. */
export async function saveOperation(kind: OperationKind, operationId: number | null, values: OperationValues): Promise<void> {
  const { amount, destinationAmount, sourceAccountId, destinationAccountId, notes } = values;
  const date = toUtcIsoDate(values.date);

  switch (kind) {
    case OperationKind.Deposit:
    case OperationKind.Withdrawal:
      return upsert(
        operationId,
        { amount, destinationAmount, date, sourceAccountId, destinationAccountId, notes },
        createExternalFlowOperation,
        updateExternalFlowOperation
      );
    case OperationKind.Transfer:
    case OperationKind.LoanDisbursement:
    case OperationKind.LoanRepayment:
      return upsert(
        operationId,
        {
          amount,
          destinationAmount,
          date,
          sourceAccountId: required(sourceAccountId),
          destinationAccountId: required(destinationAccountId),
          notes,
        },
        createTransferOperation,
        updateTransferOperation
      );
    case OperationKind.IncomeCredit:
      return upsert(
        operationId,
        { amount, date, destinationAccountId: required(destinationAccountId), notes },
        createIncomeCreditOperation,
        updateIncomeCreditOperation
      );
    case OperationKind.MarketValuationAdjustment:
      return upsert(
        operationId,
        { currentAccountValue: required(values.currentAccountValue), date, destinationAccountId: required(destinationAccountId), notes },
        createMarketValuationAdjustmentOperation,
        updateMarketValuationAdjustmentOperation
      );
    case OperationKind.LoanInterestAccrual:
      return upsert(
        operationId,
        { amount, date, destinationAccountId: required(destinationAccountId), notes },
        createLoanInterestAccrualOperation,
        updateLoanInterestAccrualOperation
      );
  }
}

async function upsert<TRequest>(
  operationId: number | null,
  request: TRequest,
  create: (request: TRequest) => Promise<unknown>,
  update: (operationId: number, request: TRequest) => Promise<void>
): Promise<void> {
  if (operationId === null) {
    await create(request);
  } else {
    await update(operationId, request);
  }
}

/** `validateOperationDraft` guarantees the fields each kind needs; this only narrows the types. */
function required<T>(value: T | undefined): T {
  if (value === undefined) {
    throw new Error('Operation values were not validated for this kind.');
  }
  return value;
}
