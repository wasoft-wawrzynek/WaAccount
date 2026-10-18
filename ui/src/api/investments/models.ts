export type InvestmentOperationType =
  | 'Deposit'
  | 'Withdrawal'
  | 'LoanDisbursement'
  | 'LoanRepayment'
  | 'LoanInterestAccrual';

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
  date: string;
  loanId: number | null;
  loanName: string | null;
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
  date: string;
  loanId?: number;
  interestYear?: number;
  notes?: string;
}

export interface UpdateOperationRequest {
  type: InvestmentOperationType;
  amount: number;
  date: string;
  loanId?: number;
  interestYear?: number;
  notes?: string;
}
