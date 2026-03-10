/**
 * Mortgage API Models
 */

export type WiborFrequency = 1 | 3 | 6;

export interface CreateMortgageTranche {
  amount: number;
}

export interface CreateMortgageRequest {
  name: string;
  totalInstallments: number;
  gracePeriodMonths: number;
  wiborFrequency: WiborFrequency;
  bankMargin: number;
  initialWiborRate: number;
  installmentDay: number;
  loanStartDate: string;
  tranches: CreateMortgageTranche[];
}

export interface MortgageListItem {
  id: number;
  name: string;
  totalInstallments: number;
  totalLoanAmount: number;
  createdAt: string;
}

export interface TrancheDto {
  id: number;
  amount: number;
  disbursementDate: string | null;
}

export interface ScheduleEntryDto {
  installmentNumber: number;
  paymentDate: string;
  outstandingPrincipal: number;
  installmentAmount: number;
  interestAmount: number;
  principalAmount: number;
  daysInPeriod: number;
  wiborRate: number;
  bankMargin: number;
  totalRate: number;
  isGracePeriod: boolean;
  trancheAmount: number;
}

export interface InterestRateChangeDto {
  id: number;
  newWiborRate: number;
  effectiveDate: string;
  createdAt: string;
}

export interface OverpaymentDto {
  id: number;
  amount: number;
  paymentDate: string;
  accruedInterest: number;
  principalReduction: number;
  targetInstallmentAmount: number | null;
  createdAt: string;
}

export interface MortgageScheduleDto {
  mortgageId: number;
  name: string;
  totalInstallments: number;
  totalLoanAmount: number;
  totalPaid: number;
  totalRemaining: number;
  outstandingPrincipal: number;
  tranches: TrancheDto[];
  entries: ScheduleEntryDto[];
  interestRateChanges: InterestRateChangeDto[];
  overpayments: OverpaymentDto[];
}

export interface AddInterestRateChangeRequest {
  newWiborRate: number;
}

export interface AddOverpaymentRequest {
  amount: number;
  paymentDate: string;
  targetInstallmentAmount?: number;
}

export interface RecordTrancheDisbursementRequest {
  trancheId: number;
  disbursementDate: string;
  targetInstallmentAmount?: number;
}
