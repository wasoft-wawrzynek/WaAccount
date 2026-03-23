/**
 * Mortgage API Models
 */

export type WiborFrequency = 1 | 3 | 6;

export interface CreateMortgageDisbursement {
  amount: number;
}

export interface CreateMortgageRequest {
  name: string;
  totalInstallments: number;
  gracePeriodMonths: number;
  wiborFrequency: WiborFrequency;
  bankMargin: number;
  installmentDay: number;
  disbursements: CreateMortgageDisbursement[];
}

export interface MortgageListItem {
  id: number;
  name: string;
  totalInstallments: number;
  totalLoanAmount: number;
  createdAt: string;
}

export interface Disbursement {
  id: number;
  amount: number;
  disbursementDate: string | null;
}

export interface ScheduleEntry {
  installmentNumber: number;
  paymentDate: string;
  balanceBefore: number;
  installmentAmount: number;
  interestAmount: number;
  principalAmount: number;
  daysInPeriod: number;
  wiborRate: number;
  bankMargin: number;
  totalRate: number;
  isGracePeriod: boolean;
}

export interface InterestRateChange {
  id: number;
  newWiborRate: number;
  effectiveDate: string;
  createdAt: string;
}

export interface Overpayment {
  id: number;
  amount: number;
  paymentDate: string;
  accruedInterest: number;
  principalReduction: number;
  createdAt: string;
}

export interface MortgageSchedule {
  mortgageId: number;
  name: string;
  totalInstallments: number;
  disbursements: Disbursement[];
  entries: ScheduleEntry[];
  interestRateChanges: InterestRateChange[];
  overpayments: Overpayment[];
}

export interface SetInterestRatesRequest {
  firstRateDate?: string;
  rates: number[];
}

export interface AddOverpaymentRequest {
  amount: number;
  paymentDate: string;
}

export interface UpdateOverpaymentRequest {
  amount: number;
  paymentDate: string;
}

export interface SetDisbursementDateRequest {
  disbursementDate: string | null;
}
