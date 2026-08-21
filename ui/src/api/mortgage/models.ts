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

export interface PaymentStats {
  principal: number;
  interest: number;
  total: number;
}

export interface MortgageStats {
  currentBalance: number;
  progress: MortgageProgressStats;
  nextInstallment: NextInstallmentStats;
  paymentsToDate: PaymentsToDateStats;
  estimates: MortgageEstimates | null;
}

export interface MortgageProgressStats {
  installments: ProgressMetric;
  principal: DecimalProgressMetric;
}

export interface ProgressMetric {
  paid: number;
  total: number;
  percentage: number;
}

export interface DecimalProgressMetric {
  paid: number;
  total: number;
  percentage: number;
}

export interface NextInstallmentStats {
  amount: number;
  suggestedOverpayment: number | null;
  date: string | null;
  daysLeft: number | null;
  overpaymentRegistered: boolean;
}

export interface PaymentsToDateStats {
  installments: PaymentStats;
  overpayments: PaymentStats;
}

export interface MortgageEstimates {
  finalPayoffDate: string | null;
  milestones: BalanceMilestone[];
}

export interface BalanceMilestone {
  thresholdAmount: number;
  crossedOn: string;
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

export interface Installment {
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

export interface ScenarioSummary {
  id: number;
  name: string;
  disbursementIds: number[];
  overpaymentIds: number[];
}

export interface CreateScenarioRequest {
  name: string;
  disbursementIds: number[];
  overpaymentIds: number[];
}

export interface UpdateScenarioRequest {
  name: string;
  disbursementIds: number[];
  overpaymentIds: number[];
}

export interface ComparisonRow {
  installmentNumber: number;
  date: string;
  mainInstallmentAmount: number | null;
  mainTotalPaid: number;
  mainRemainingPrincipal: number;
  mainTotalCost: number;
  altInstallmentAmount: number | null;
  altTotalPaid: number;
  altRemainingPrincipal: number;
  altTotalCost: number;
  costDifference: number;
}

export interface ComparisonEvent {
  type: 'overpayment' | 'disbursement';
  date: string;
  amount: number;
  scope: 'mainOnly' | 'altOnly' | 'both';
}

export interface ScenarioComparison {
  mortgageName: string;
  altScenarioName: string;
  rows: ComparisonRow[];
  events: ComparisonEvent[];
}

export interface OverpaymentPeriodStats {
  avgOverpayment: number;
  avgTotal: number;
}

export interface OverpaymentStats {
  lastSixMonths: OverpaymentPeriodStats;
  lastYear: OverpaymentPeriodStats;
  allTime: OverpaymentPeriodStats;
}

export interface ProjectedScheduleRequest {
  monthlyPayment: number;
}

export interface BalanceMilestone {
  thresholdAmount: number;
  crossedOn: string;
}

export interface ProjectedScheduleResult {
  futureInstallments: Installment[];
  futureOverpayments: Overpayment[];
  balanceMilestones: BalanceMilestone[];
  estimatedPayoffDate: string | null;
  totalFutureInstallmentCost: number;
  totalFutureOverpaymentCost: number;
  totalFutureInterest: number;
}

// Admin models

export interface AdminUserListItem {
  userId: string;
  displayName: string;
  identityProvider: string;
  mortgageCount: number;
}

export interface UserMortgageItem {
  mortgageId: number;
  name: string;
  ownerDisplayName: string;
  totalLoanAmount: number;
  totalInstallments: number;
  isAssigned: boolean;
  isOwner: boolean;
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  hasMore: boolean;
}

export interface MortgageSettings {
  targetMonthlyPayment: number | null;
}

export interface UpdateMortgageSettingsRequest {
  targetMonthlyPayment: number | null;
}

