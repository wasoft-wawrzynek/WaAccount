export type InvestmentOperationType =
  | 'Deposit'
  | 'Withdrawal'
  | 'LoanDisbursement'
  | 'LoanRepayment'
  | 'LoanInterestAccrual'
  | 'IncomeCredit'
  | 'MarketValuationAdjustment'
  | 'Transfer';

export type InvestmentAccountKind = 'CapitalProtected' | 'MarketValued' | 'Loan';

export type InvestmentAccountLiquidity = 'Instant' | 'Delayed' | 'LockedUntilRetirement';

export interface InvestmentsSummary {
  mainBalance: number;
  totalDeposited: number;
  totalWithdrawn: number;
  totalLoanDisbursed: number;
  totalLoanRepaid: number;
  totalInLoans: number;
  activeLoans: number;
  totalLoans: number;
}

export interface OperationItem {
  id: number;
  type: InvestmentOperationType;
  amount: number;
  destinationAmount: number | null;
  date: string;
  sourceAccountId: number | null;
  sourceAccountName: string | null;
  sourceAccountCurrencyCode: string | null;
  destinationAccountId: number | null;
  destinationAccountName: string | null;
  destinationAccountCurrencyCode: string | null;
  interestYear: number | null;
  notes: string | null;
  mainBalanceAfter: number;
  loanBalanceAfter: number | null;
  createdAt: string;
  updatedAt: string;
}

export interface LoanItem {
  id: number;
  name: string;
  purpose: string;
  balance: number;
  createdAt: string;
  updatedAt: string;
}

export interface LoanDetails extends LoanItem {
  operations: OperationItem[];
}

export interface AccountDetails extends AccountItem {
  operations: OperationItem[];
}

export interface AccountItem {
  id: number;
  name: string;
  purpose: string;
  currencyCode: string;
  kind: InvestmentAccountKind;
  liquidity: InvestmentAccountLiquidity;
  isArchived: boolean;
  balance: number;
  createdAt: string;
  updatedAt: string;
}

export interface CreateAccountRequest {
  name: string;
  currencyCode: string;
  kind: InvestmentAccountKind;
  liquidity: InvestmentAccountLiquidity;
}

export interface UpdateAccountRequest {
  name: string;
  currencyCode: string;
  kind: InvestmentAccountKind;
  liquidity: InvestmentAccountLiquidity;
}

export interface CreateLoanRequest {
  name: string;
  purpose: string;
}

export interface UpdateLoanRequest {
  name: string;
  purpose: string;
}

export interface CreateOperationRequest {
  type: InvestmentOperationType;
  amount: number;
  destinationAmount?: number;
  date: string;
  currentAccountValue?: number;
  sourceAccountId?: number;
  destinationAccountId?: number;
  interestYear?: number;
  notes?: string;
}

export interface UpdateOperationRequest {
  type: InvestmentOperationType;
  amount: number;
  destinationAmount?: number;
  date: string;
  currentAccountValue?: number;
  sourceAccountId?: number;
  destinationAccountId?: number;
  interestYear?: number;
  notes?: string;
}
