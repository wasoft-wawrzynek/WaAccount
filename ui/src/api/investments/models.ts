export type AccountType = 'InterestBearing' | 'MarketValue';
export type LiquidityType = 'Immediate' | 'Short' | 'Locked';
export type TransactionType =
  | 'ExternalDeposit'
  | 'ExternalWithdrawal'
  | 'InternalTransfer'
  | 'InterestCredit'
  | 'PortfolioValuationSnapshot';

/** Numeric values matching the C# AccountType enum */
export const AccountTypeEnum = {
  InterestBearing: 0,
  MarketValue: 1,
} as const;

/** Numeric values matching the C# LiquidityType enum */
export const LiquidityTypeEnum = {
  Immediate: 0,
  Short: 1,
  Locked: 2,
} as const;

export interface AccountDto {
  id: number;
  name: string;
  description: string | null;
  currency: string;
  accountType: AccountType;
  liquidityType: LiquidityType;
  isActive: boolean;
  sortOrder: number;
  currentValuePln: number;
  currentValueForeign: number | null;
  isReadOnly: boolean;
}

export interface TransactionDto {
  id: number;
  date: string;
  transactionType: TransactionType;
  accountId: number | null;
  accountName: string | null;
  targetAccountId: number | null;
  targetAccountName: string | null;
  amountPln: number;
  amountForeign: number | null;
  selfLoanId: number | null;
  selfLoanName: string | null;
  note: string | null;
}

export interface PortfolioSummaryDto {
  totalValuePln: number;
  accounts: AccountSummaryDto[];
}

export interface AccountSummaryDto {
  id: number;
  name: string;
  currency: string;
  accountType: AccountType;
  liquidityType: LiquidityType;
  currentValuePln: number;
  currentValueForeign: number | null;
}

export interface DiversificationDto {
  totalValuePln: number;
  plnValuePln: number;
  foreignValuePln: number;
  byCurrency: CurrencyBreakdownDto[];
  byLiquidity: LiquidityBreakdownDto[];
  byType: TypeBreakdownDto[];
}

export interface CurrencyBreakdownDto {
  currency: string;
  valuePln: number;
  percentage: number;
}

export interface LiquidityBreakdownDto {
  liquidityType: string;
  valuePln: number;
  percentage: number;
}

export interface TypeBreakdownDto {
  accountType: string;
  valuePln: number;
  percentage: number;
}

export interface ProfitabilityDto {
  accounts: AccountProfitabilityDto[];
}

export interface AccountProfitabilityDto {
  accountId: number;
  accountName: string;
  currency: string;
  yearlyResults: YearProfitabilityDto[];
}

export interface YearProfitabilityDto {
  year: number;
  startValuePln: number;
  endValuePln: number;
  netInvestedPln: number;
  gainLossPln: number;
  returnPercent: number | null;
}

export interface SelfLoanDto {
  id: number;
  name: string;
  interestRatePercent: number;
  currentBalance: number;
  isActive: boolean;
}

export interface SelfLoanTransactionDto {
  id: number;
  date: string;
  amount: number;
  note: string | null;
}

export interface SelfLoanDetailDto {
  loan: SelfLoanDto;
  transactions: SelfLoanTransactionDto[];
}

export interface ExternalTransactionDto {
  id: number;
  date: string;
  transactionType: TransactionType;
  accountId: number;
  accountName: string;
  amountPln: number;
  selfLoanId: number | null;
  selfLoanName: string | null;
  note: string | null;
}


export interface CreateAccountRequest {
  name: string;
  description: string | null;
  currency: string;
  accountType: number;
  liquidityType: number;
  sortOrder: number;
}

export interface UpdateAccountRequest {
  name: string;
  description: string | null;
  currency: string;
  accountType: number;
  liquidityType: number;
  isActive: boolean;
  sortOrder: number;
}

export interface RecordExternalDepositRequest {
  accountId: number;
  date: string;
  amountPln: number;
  note: string | null;
}

export interface RecordExternalWithdrawalRequest {
  accountId: number;
  date: string;
  amountPln: number;
  note: string | null;
}

export interface RecordInternalTransferRequest {
  date: string;
  sourceAccountId: number;
  targetAccountId: number;
  amountPln: number;
  targetAmountForeign: number | null;
  note: string | null;
}

export interface RecordInterestCreditRequest {
  date: string;
  amountPln: number;
  amountForeign: number | null;
  note: string | null;
}

export interface RecordPortfolioSnapshotRequest {
  date: string;
  valueForeign: number | null;
  note: string | null;
}

export interface CreateSelfLoanRequest {
  name: string;
  interestRatePercent: number | null;
}

export interface UpdateSelfLoanRequest {
  name: string;
  interestRatePercent: number;
  isActive: boolean;
}

export interface RecordLoanRepaymentRequest {
  accountId: number;
  loanId: number;
  date: string;
  amountPln: number;
  note: string | null;
}

export interface RecordLoanWithdrawalRequest {
  accountId: number;
  loanId: number;
  date: string;
  amountPln: number;
  note: string | null;
}

export interface AccountAccessDto {
  id: number;
  sharedWithUserId: string;
}

export interface GrantAccountAccessRequest {
  sharedWithUserId: string;
}

export interface ReorderAccountsRequest {
  orderedIds: number[];
}
