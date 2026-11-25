export const InvestmentOperationType = {
  ExternalFlow: 0,
  Transfer: 1,
  IncomeCredit: 2,
  MarketValuationAdjustment: 3,
  LoanInterestAccrual: 4,
} as const;

export type InvestmentOperationType = (typeof InvestmentOperationType)[keyof typeof InvestmentOperationType];

export const ExternalOperationType = {
  Deposit: 0,
  Withdrawal: 1,
  LoanDisbursement: 2,
  LoanRepayment: 3,
} as const;

export type ExternalOperationType = (typeof ExternalOperationType)[keyof typeof ExternalOperationType];

export const InvestmentAccountKind = {
  CapitalProtected: 0,
  MarketValued: 1,
  Loan: 2,
} as const;

export type InvestmentAccountKind = (typeof InvestmentAccountKind)[keyof typeof InvestmentAccountKind];

export const InvestmentAccountLiquidity = {
  Instant: 0,
  Delayed: 1,
  LockedUntilRetirement: 2,
} as const;

export type InvestmentAccountLiquidity = (typeof InvestmentAccountLiquidity)[keyof typeof InvestmentAccountLiquidity];

export const MarketInfluence = {
  InterestBased: 0,
  MarketIndexed: 1,
} as const;

export type MarketInfluence = (typeof MarketInfluence)[keyof typeof MarketInfluence];

export interface OperationAccount {
  id: number;
  name: string;
  currencyCode: string;
  kind: InvestmentAccountKind;
}

export interface InvestmentsSummary {
  mainBalance: number;
  mainBalanceWithEstimatedPln: number;
  totalDeposited: number;
  totalWithdrawn: number;
  totalLoanDisbursed: number;
  totalLoanRepaid: number;
  totalInLoans: number;
  activeLoans: number;
  totalLoans: number;
}

export interface ExternalFlowYearlyPoint {
  year: number;
  deposited: number;
  netFlow: number;
}

export interface ExternalFlowSummary {
  totalDeposited: number;
  totalNetFlow: number;
  totalInLoans: number;
  averageYearlyDeposited: number;
  averageYearlyNetFlow: number;
  yearsInAverage: number;
  yearlyPoints: ExternalFlowYearlyPoint[];
}

export interface ExternalFlowOperationItem {
  id: number;
  type: ExternalOperationType;
  amount: number;
  destinationAmount: number | null;
  date: string;
  sourceAccount: OperationAccount | null;
  destinationAccount: OperationAccount | null;
  notes: string | null;
}

export interface DiversificationAccountItem {
  id: number;
  name: string;
  currencyCode: string;
  balance: number;
  approximateBalancePln: number | null;
  valueForSharePln: number | null;
}

export interface DiversificationCategoryBreakdown {
  valuePln: number;
  share: number;
  accounts: DiversificationAccountItem[];
}

export interface DiversificationAvailabilityCategory {
  liquidity: InvestmentAccountLiquidity;
  breakdown: DiversificationCategoryBreakdown;
}

export interface DiversificationCurrencyCategory {
  currencyCode: string;
  breakdown: DiversificationCategoryBreakdown;
}

export interface DiversificationMarketInfluenceCategory {
  marketInfluence: MarketInfluence;
  breakdown: DiversificationCategoryBreakdown;
}

export interface DiversificationSummary {
  accountCount: number;
  valuedAccountCount: number;
  totalValuedPln: number;
  availabilityCategories: DiversificationAvailabilityCategory[];
  currencyCategories: DiversificationCurrencyCategory[];
  marketInfluenceCategories: DiversificationMarketInfluenceCategory[];
  unvaluedAccounts: DiversificationAccountItem[];
}

export interface InvestmentsPagedResult<T> {
  items: T[];
  totalCount: number;
  hasMore: boolean;
}

export interface OperationItem {
  id: number;
  type: InvestmentOperationType;
  amount: number;
  destinationAmount: number | null;
  date: string;
  sourceAccount: OperationAccount | null;
  destinationAccount: OperationAccount | null;
  notes: string | null;
  mainBalanceAfter: number;
  loanBalanceAfter: number | null;
  /** Balance of destinationAccount right after this operation, in that account's currency. */
  destinationAccountBalanceAfter: number | null;
  createdAt: string;
  updatedAt: string;
}

export interface CurrencyItem {
  code: string;
  name: string;
}

export interface LoanItem {
  id: number;
  accountId: number;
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
  approximateBalancePln: number | null;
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

export interface ExternalFlowOperationRequest {
  amount: number;
  destinationAmount?: number;
  date: string;
  sourceAccountId?: number;
  destinationAccountId?: number;
  notes?: string;
}

export interface TransferOperationRequest {
  amount: number;
  destinationAmount?: number;
  date: string;
  sourceAccountId: number;
  destinationAccountId: number;
  notes?: string;
}

export interface IncomeCreditOperationRequest {
  amount: number;
  date: string;
  destinationAccountId: number;
  notes?: string;
}

export interface MarketValuationAdjustmentOperationRequest {
  currentAccountValue: number;
  date: string;
  destinationAccountId: number;
  notes?: string;
}

export interface LoanInterestAccrualOperationRequest {
  amount: number;
  date: string;
  destinationAccountId: number;
  notes?: string;
}
