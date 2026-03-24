/**
 * Mortgage API Models
 */

export type WiborFrequency = 1 | 3 | 6;

export interface InstallmentTimelineEvent {
  type: 'installment';
  date: string;
  installmentNumber: number;
  balanceBefore: number;
  installmentAmount: number;
  interestAmount: number;
  principalAmount: number;
  totalRate: number;
  isGracePeriod: boolean;
}

export interface OverpaymentTimelineEvent {
  type: 'overpayment';
  date: string;
  amount: number;
  accruedInterest: number;
  principalReduction: number;
}

export interface DisbursementTimelineEvent {
  type: 'disbursement';
  date: string;
  amount: number;
}

export interface RateChangeTimelineEvent {
  type: 'rateChange';
  date: string;
  newWiborRate: number | null;
  bankMargin: number | null;
  newTotalRate: number | null;
}

export type MortgageTimelineEvent =
  | InstallmentTimelineEvent
  | OverpaymentTimelineEvent
  | DisbursementTimelineEvent
  | RateChangeTimelineEvent;

export interface MortgageStatsAsOfToday {
  totalCost: number;
  currentBalance: number;
  totalInterestPaid: number;
}

export interface MortgageStatsForecast {
  totalPredictedCost: number;
  totalInstallmentsCost: number;
  totalOverpaymentsCost: number;
  totalInterest: number;
}

export interface MortgageStatsProgress {
  installmentsPaidCount: number;
  installmentsTotalCount: number;
  installmentsPaidPercentage: number;
  principalPaid: number;
  totalPlannedPrincipal: number;
  principalPaidPercentage: number;
}

export interface MortgageStatsOverpayments {
  totalAmount: number;
  interestPart: number;
  principalPart: number;
}

export interface MortgageStats {
  asOfToday: MortgageStatsAsOfToday;
  forecast: MortgageStatsForecast;
  progress: MortgageStatsProgress;
  overpayments: MortgageStatsOverpayments;
}

export interface MortgageTimeline {
  mortgageId: number;
  name: string;
  totalInstallments: number;
  events: MortgageTimelineEvent[];
  pendingDisbursements: Disbursement[];
}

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

export interface RateChangesResult {
  bankMargin: number;
  rateChanges: InterestRateChange[];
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

export interface MortgageScenario {
  id: number;
  name: string;
  trancheIds: number[];
  overpaymentIds: number[];
}

export interface CreateScenarioRequest {
  name: string;
  trancheIds: number[];
  overpaymentIds: number[];
}

export interface UpdateScenarioRequest {
  name: string;
  trancheIds: number[];
  overpaymentIds: number[];
}

export interface ComparisonInstallmentEvent {
  type: 'installment';
  date: string;
  installmentNumber: number;
  mainInstallmentAmount: number;
  mainTotalPaid: number;
  mainRemainingPrincipal: number;
  mainTotalCost: number;
  scenarioInstallmentAmount: number;
  scenarioTotalPaid: number;
  scenarioRemainingPrincipal: number;
  scenarioTotalCost: number;
  costDifference: number;
}

export interface ComparisonOverpaymentEvent {
  type: 'overpayment';
  date: string;
  amount: number;
  isInMain: boolean;
  isInScenario: boolean;
}

export interface ComparisonDisbursementEvent {
  type: 'disbursement';
  date: string;
  amount: number;
  isInMain: boolean;
  isInScenario: boolean;
}

export type ComparisonTimelineEvent =
  | ComparisonInstallmentEvent
  | ComparisonOverpaymentEvent
  | ComparisonDisbursementEvent;

export interface ComparisonTimeline {
  mortgageId: number;
  mortgageName: string;
  scenarioId: number;
  scenarioName: string;
  events: ComparisonTimelineEvent[];
}
