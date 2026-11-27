import { describe, expect, it } from 'vitest';
import {
  InvestmentAccountKind,
  InvestmentAccountLiquidity,
  InvestmentOperationType,
  type AccountItem,
  type OperationItem,
} from '../../../api/investments/models';
import {
  createDraftFromOperation,
  createOperationDraft,
  getAccountOptions,
  getOperationFormRules,
  validateOperationDraft,
  type OperationDraft,
} from './operationForm';
import { OperationKind } from './operationKinds';

function account(id: number, kind: InvestmentAccountKind, currencyCode = 'PLN', isArchived = false): AccountItem {
  return {
    id,
    name: `Account ${id}`,
    purpose: '',
    currencyCode,
    kind,
    liquidity: InvestmentAccountLiquidity.Instant,
    isArchived,
    balance: 100,
    approximateBalancePln: null,
    createdAt: '2026-01-01T00:00:00Z',
    updatedAt: '2026-01-01T00:00:00Z',
  };
}

const plnSavings = account(1, InvestmentAccountKind.CapitalProtected);
const eurSavings = account(2, InvestmentAccountKind.CapitalProtected, 'EUR');
const plnFund = account(3, InvestmentAccountKind.MarketValued);
const loan = account(4, InvestmentAccountKind.Loan);
const archivedSavings = account(5, InvestmentAccountKind.CapitalProtected, 'PLN', true);
const accounts = [plnSavings, eurSavings, plnFund, loan, archivedSavings];

function draft(kind: OperationKind, changes: Partial<OperationDraft> = {}): OperationDraft {
  return {
    kind,
    operationId: null,
    sourceAccountId: null,
    destinationAccountId: null,
    lockedSide: null,
    amount: '10',
    destinationAmount: '',
    currentAccountValue: '',
    date: '2026-03-15',
    notes: '',
    ...changes,
  };
}

describe('createOperationDraft', () => {
  it('puts the viewed account on the source side when the kind allows it there', () => {
    const transfer = createOperationDraft(OperationKind.Transfer, plnSavings, '2026-03-15');
    expect(transfer).toMatchObject({ sourceAccountId: 1, destinationAccountId: null, lockedSide: 'source' });

    const repayment = createOperationDraft(OperationKind.LoanRepayment, loan, '2026-03-15');
    expect(repayment).toMatchObject({ sourceAccountId: 4, lockedSide: 'source' });
  });

  it('puts the viewed account on the destination side otherwise', () => {
    const deposit = createOperationDraft(OperationKind.Deposit, plnSavings, '2026-03-15');
    expect(deposit).toMatchObject({ sourceAccountId: null, destinationAccountId: 1, lockedSide: 'destination' });

    const disbursement = createOperationDraft(OperationKind.LoanDisbursement, loan, '2026-03-15');
    expect(disbursement).toMatchObject({ sourceAccountId: null, destinationAccountId: 4, lockedSide: 'destination' });
  });

  it('dates monthly statement kinds to the start of the month', () => {
    expect(createOperationDraft(OperationKind.IncomeCredit, plnSavings, '2026-03-15').date).toBe('2026-03-01');
    expect(createOperationDraft(OperationKind.MarketValuationAdjustment, plnFund, '2026-03-15').date).toBe('2026-03-01');
    expect(createOperationDraft(OperationKind.Deposit, plnSavings, '2026-03-15').date).toBe('2026-03-15');
  });
});

describe('createDraftFromOperation', () => {
  it('resolves the kind from the accounts sent with the operation and prefills the market value', () => {
    const operation: OperationItem = {
      id: 7,
      type: InvestmentOperationType.MarketValuationAdjustment,
      amount: 5,
      destinationAmount: null,
      date: '2026-02-01T00:00:00Z',
      sourceAccount: null,
      destinationAccount: { id: 3, name: 'Fund', currencyCode: 'PLN', kind: InvestmentAccountKind.MarketValued },
      notes: null,
      mainBalanceAfter: 0,
      loanBalanceAfter: null,
      destinationAccountBalanceAfter: 1234.5,
      createdAt: '',
      updatedAt: '',
    };

    expect(createDraftFromOperation(operation)).toMatchObject({
      kind: OperationKind.MarketValuationAdjustment,
      operationId: 7,
      destinationAccountId: 3,
      currentAccountValue: '1234.5',
      date: '2026-02-01',
      notes: '',
    });
  });
});

describe('getOperationFormRules', () => {
  it('asks for the converted amount when a deposit goes to a foreign-currency account', () => {
    const rules = getOperationFormRules(draft(OperationKind.Deposit, { destinationAccountId: 2 }), accounts);
    expect(rules.amountCurrency).toBe('PLN');
    expect(rules.convertedAmount).toEqual({ currency: 'EUR', labelKey: 'investments.edit.destinationAmountLabel' });
  });

  it('labels the converted amount of a withdrawal as the amount withdrawn', () => {
    const rules = getOperationFormRules(draft(OperationKind.Withdrawal, { sourceAccountId: 2 }), accounts);
    expect(rules.convertedAmount?.labelKey).toBe('investments.edit.withdrawnAmountLabel');
  });

  it('asks for the converted amount only when transfer currencies differ', () => {
    const samePln = getOperationFormRules(draft(OperationKind.Transfer, { sourceAccountId: 1, destinationAccountId: 3 }), accounts);
    expect(samePln.convertedAmount).toBeNull();

    const plnToEur = getOperationFormRules(draft(OperationKind.Transfer, { sourceAccountId: 1, destinationAccountId: 2 }), accounts);
    expect(plnToEur.amountCurrency).toBe('PLN');
    expect(plnToEur.convertedAmount?.currency).toBe('EUR');
  });

  it('uses the account value instead of an amount for market valuations', () => {
    const rules = getOperationFormRules(draft(OperationKind.MarketValuationAdjustment, { destinationAccountId: 3 }), accounts);
    expect(rules).toMatchObject({ valueField: 'currentAccountValue', usesSourceAccount: false, usesDestinationAccount: true });
  });
});

describe('getAccountOptions', () => {
  it('offers active accounts of the allowed kinds, without the other side\'s account', () => {
    const options = getAccountOptions(draft(OperationKind.Transfer, { sourceAccountId: 1 }), 'destination', accounts);
    expect(options.map((item) => item.id)).toEqual([2, 3]);
  });

  it('keeps the selected account even when it is archived', () => {
    const options = getAccountOptions(draft(OperationKind.Deposit, { destinationAccountId: 5 }), 'destination', accounts);
    expect(options.map((item) => item.id)).toEqual([1, 2, 3, 5]);
  });

  it('offers only loans where a loan is expected', () => {
    const options = getAccountOptions(draft(OperationKind.LoanDisbursement), 'destination', accounts);
    expect(options.map((item) => item.id)).toEqual([4]);
  });
});

describe('validateOperationDraft', () => {
  const validate = (value: OperationDraft) => validateOperationDraft(value, getOperationFormRules(value, accounts));

  it('requires the accounts the kind uses, and different ones', () => {
    expect(validate(draft(OperationKind.Transfer, { destinationAccountId: 2 }))).toEqual({
      ok: false,
      errorKey: 'investments.edit.sourceAccountRequired',
    });
    expect(validate(draft(OperationKind.Transfer, { sourceAccountId: 1 }))).toEqual({
      ok: false,
      errorKey: 'investments.edit.destinationAccountRequired',
    });
    expect(validate(draft(OperationKind.Transfer, { sourceAccountId: 1, destinationAccountId: 1 }))).toEqual({
      ok: false,
      errorKey: 'investments.edit.accountsMustDiffer',
    });
  });

  it.each(['', '0', '-5', 'abc'])('rejects amount %j', (amount) => {
    expect(validate(draft(OperationKind.Deposit, { destinationAccountId: 1, amount }))).toEqual({
      ok: false,
      errorKey: 'investments.edit.amountPositive',
    });
  });

  it('accepts a zero market value but not a blank one', () => {
    const valuation = (currentAccountValue: string) =>
      validate(draft(OperationKind.MarketValuationAdjustment, { destinationAccountId: 3, currentAccountValue }));

    expect(valuation('0')).toMatchObject({ ok: true, values: { currentAccountValue: 0 } });
    expect(valuation(' ')).toEqual({ ok: false, errorKey: 'investments.edit.currentAccountValueInvalid' });
  });

  it('requires the converted amount when the currency changes', () => {
    expect(validate(draft(OperationKind.Deposit, { destinationAccountId: 2 }))).toEqual({
      ok: false,
      errorKey: 'investments.edit.destinationAmountPositive',
    });
  });

  it('returns only the values the kind uses', () => {
    const result = validate(draft(OperationKind.Deposit, {
      sourceAccountId: 3,
      destinationAccountId: 1,
      destinationAmount: '99',
      notes: '  salary  ',
    }));

    expect(result).toEqual({
      ok: true,
      values: {
        amount: 10,
        destinationAmount: undefined,
        currentAccountValue: undefined,
        sourceAccountId: undefined,
        destinationAccountId: 1,
        date: '2026-03-15',
        notes: 'salary',
      },
    });
  });
});
