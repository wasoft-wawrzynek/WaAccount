import type { AccountItem, InvestmentAccountKind, OperationItem } from '../../../api/investments/models';
import { MAIN_CURRENCY_CODE, haveSameCurrencyCodes, normalizeCurrencyCode } from '../shared/currency';
import { getLocalDateInputValue } from '../shared/helpers';
import { OPERATION_KINDS, OperationKind, getAccountSides, getOperationKind } from './operationKinds';

export type AccountSide = 'source' | 'destination';

/** Operation being created or edited. Numbers are kept as typed so the inputs stay controlled. */
export interface OperationDraft {
  kind: OperationKind;
  /** Set when editing an existing operation. */
  operationId: number | null;
  sourceAccountId: number | null;
  destinationAccountId: number | null;
  /** Side fixed to the account the operation was started from; its account select is hidden. */
  lockedSide: AccountSide | null;
  amount: string;
  /** Amount after currency conversion, when the money changes currency. */
  destinationAmount: string;
  /** Market valuations record the account value instead of an amount. */
  currentAccountValue: string;
  /** `YYYY-MM-DD` as used by date inputs. */
  date: string;
  notes: string;
}

/** The account or loan whose details view starts the operation. */
export interface ContextAccount {
  id: number;
  kind: InvestmentAccountKind;
}

export function createOperationDraft(
  kind: OperationKind,
  contextAccount: ContextAccount,
  today: string = getLocalDateInputValue()
): OperationDraft {
  const { sourceAccountKinds, datedToMonthStart } = OPERATION_KINDS[kind];
  // The viewed account is the source when it can be (e.g. a transfer *from* it), otherwise the destination.
  const side: AccountSide = sourceAccountKinds?.includes(contextAccount.kind) ? 'source' : 'destination';

  return {
    kind,
    operationId: null,
    sourceAccountId: side === 'source' ? contextAccount.id : null,
    destinationAccountId: side === 'destination' ? contextAccount.id : null,
    lockedSide: side,
    amount: '',
    destinationAmount: '',
    currentAccountValue: '',
    date: datedToMonthStart ? `${today.slice(0, 7)}-01` : today,
    notes: '',
  };
}

export function createDraftFromOperation(operation: OperationItem): OperationDraft {
  const kind = getOperationKind(operation);

  return {
    kind,
    operationId: operation.id,
    sourceAccountId: operation.sourceAccount?.id ?? null,
    destinationAccountId: operation.destinationAccount?.id ?? null,
    lockedSide: null,
    amount: String(operation.amount),
    destinationAmount: operation.destinationAmount ? String(operation.destinationAmount) : '',
    // A market valuation pins the account to a value; prefill it so editing only notes/date keeps it.
    currentAccountValue: kind === OperationKind.MarketValuationAdjustment && operation.destinationAccountBalanceAfter != null
      ? String(operation.destinationAccountBalanceAfter)
      : '',
    date: operation.date.slice(0, 10),
    notes: operation.notes ?? '',
  };
}

/** What the form shows and requires for the draft's kind and selected accounts. */
export interface OperationFormRules {
  usesSourceAccount: boolean;
  usesDestinationAccount: boolean;
  valueField: 'amount' | 'currentAccountValue';
  /** Currency of the amount / account value; unknown until the relevant account is selected. */
  amountCurrency: string | undefined;
  /** Set when the money changes currency, so the converted amount must be entered too. */
  convertedAmount: { currency: string; labelKey: string } | null;
}

export function getOperationFormRules(draft: OperationDraft, accounts: AccountItem[]): OperationFormRules {
  const { isExternalFlow } = OPERATION_KINDS[draft.kind];
  const sides = getAccountSides(draft.kind);
  const sourceCurrency = findAccountCurrency(accounts, draft.sourceAccountId);
  const destinationCurrency = findAccountCurrency(accounts, draft.destinationAccountId);

  let amountCurrency: string | undefined;
  let convertedCurrency: string | undefined;
  if (isExternalFlow) {
    // External flows are entered in the main currency; a foreign account also needs the amount in its currency.
    amountCurrency = MAIN_CURRENCY_CODE;
    convertedCurrency = sides === 'source' ? sourceCurrency : destinationCurrency;
  } else if (sides === 'both') {
    amountCurrency = sourceCurrency;
    convertedCurrency = destinationCurrency;
  } else {
    amountCurrency = sides === 'source' ? sourceCurrency : destinationCurrency;
  }

  const convertedAmount = amountCurrency !== undefined
    && convertedCurrency !== undefined
    && !haveSameCurrencyCodes(amountCurrency, convertedCurrency)
    ? {
      currency: convertedCurrency,
      // For a withdrawal the converted amount is what leaves the (foreign) account.
      labelKey: isExternalFlow && sides === 'source'
        ? 'investments.edit.withdrawnAmountLabel'
        : 'investments.edit.destinationAmountLabel',
    }
    : null;

  return {
    usesSourceAccount: sides !== 'destination',
    usesDestinationAccount: sides !== 'source',
    valueField: draft.kind === OperationKind.MarketValuationAdjustment ? 'currentAccountValue' : 'amount',
    amountCurrency,
    convertedAmount,
  };
}

/**
 * Accounts selectable on one side: active accounts of an allowed kind, without the account chosen on the
 * other side. The currently selected account is always kept, so editing works for archived accounts too.
 */
export function getAccountOptions(draft: OperationDraft, side: AccountSide, accounts: AccountItem[]): AccountItem[] {
  const config = OPERATION_KINDS[draft.kind];
  const allowedKinds = (side === 'source' ? config.sourceAccountKinds : config.destinationAccountKinds) ?? [];
  const selectedId = side === 'source' ? draft.sourceAccountId : draft.destinationAccountId;
  const otherSideId = side === 'source' ? draft.destinationAccountId : draft.sourceAccountId;

  return accounts.filter((account) => account.id === selectedId
    || (!account.isArchived && allowedKinds.includes(account.kind) && account.id !== otherSideId));
}

/** Validated values, ready to be sent; only the fields used by the draft's kind are set. */
export interface OperationValues {
  amount: number;
  destinationAmount?: number;
  currentAccountValue?: number;
  sourceAccountId?: number;
  destinationAccountId?: number;
  /** `YYYY-MM-DD` */
  date: string;
  notes?: string;
}

export type OperationValidationResult =
  | { ok: true; values: OperationValues }
  | { ok: false; errorKey: string };

export function validateOperationDraft(draft: OperationDraft, rules: OperationFormRules): OperationValidationResult {
  if (rules.usesSourceAccount && draft.sourceAccountId === null) {
    return { ok: false, errorKey: 'investments.edit.sourceAccountRequired' };
  }

  if (rules.usesDestinationAccount && draft.destinationAccountId === null) {
    return { ok: false, errorKey: 'investments.edit.destinationAccountRequired' };
  }

  if (rules.usesSourceAccount && rules.usesDestinationAccount && draft.sourceAccountId === draft.destinationAccountId) {
    return { ok: false, errorKey: 'investments.edit.accountsMustDiffer' };
  }

  let amount = 0;
  let currentAccountValue: number | undefined;
  if (rules.valueField === 'amount') {
    amount = parseNumber(draft.amount);
    if (!(amount > 0)) {
      return { ok: false, errorKey: 'investments.edit.amountPositive' };
    }
  } else {
    currentAccountValue = parseNumber(draft.currentAccountValue);
    if (!(currentAccountValue >= 0)) {
      return { ok: false, errorKey: 'investments.edit.currentAccountValueInvalid' };
    }
  }

  let destinationAmount: number | undefined;
  if (rules.convertedAmount) {
    destinationAmount = parseNumber(draft.destinationAmount);
    if (!(destinationAmount > 0)) {
      return { ok: false, errorKey: 'investments.edit.destinationAmountPositive' };
    }
  }

  return {
    ok: true,
    values: {
      amount,
      destinationAmount,
      currentAccountValue,
      sourceAccountId: rules.usesSourceAccount ? draft.sourceAccountId ?? undefined : undefined,
      destinationAccountId: rules.usesDestinationAccount ? draft.destinationAccountId ?? undefined : undefined,
      date: draft.date,
      notes: draft.notes.trim() || undefined,
    },
  };
}

function findAccountCurrency(accounts: AccountItem[], accountId: number | null): string | undefined {
  const account = accountId === null ? undefined : accounts.find((item) => item.id === accountId);
  return account ? normalizeCurrencyCode(account.currencyCode) : undefined;
}

/** `Number('')` is 0, so blank input is treated as not a number. NaN fails every comparison above. */
function parseNumber(text: string): number {
  return text.trim() === '' ? Number.NaN : Number(text);
}
