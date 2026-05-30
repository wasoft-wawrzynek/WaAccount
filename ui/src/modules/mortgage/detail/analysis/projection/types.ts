import type {
  InstallmentTimelineEvent,
  MortgageTimeline,
  MortgageTimelineEvent,
  OverpaymentStats,
  ProjectedScheduleResult,
} from '../../../../../api/mortgage/models';

export const SUGGESTION_KEYS = ['lastSixMonths', 'lastYear', 'allTime'] as const;
export type SuggestionKey = (typeof SUGGESTION_KEYS)[number];

export type TimelineItem =
  | {
    kind: 'installment';
    date: string;
    number: number;
    balance: number;
    installmentAmount: number;
    interestAmount: number;
    principalAmount: number;
  }
  | {
    kind: 'overpayment';
    date: string;
    amount: number;
    principalReduction: number;
  };

export type CurrentBaselineSummary = {
  payoffDate: string | null;
  futureInterest: number;
  futureCost: number;
};

const isInstallmentTimelineEvent = (
  event: MortgageTimelineEvent,
): event is InstallmentTimelineEvent => event.type === 'installment';

export const buildCurrentBaselineSummary = (timeline: MortgageTimeline): CurrentBaselineSummary => {
  const today = new Date();
  today.setHours(0, 0, 0, 0);
  const todayIso = today.toISOString();

  const futureInstallments = timeline.events
    .filter(isInstallmentTimelineEvent)
    .filter((event) => event.date > todayIso)
    .sort((left, right) => left.date.localeCompare(right.date));

  return {
    payoffDate: futureInstallments.at(-1)?.date ?? null,
    futureInterest: futureInstallments.reduce((sum, event) => sum + event.interestAmount, 0),
    futureCost: futureInstallments.reduce((sum, event) => sum + event.installmentAmount, 0),
  };
};

export const buildProjectionTimeline = (result: ProjectedScheduleResult | null): TimelineItem[] => {
  if (!result) {
    return [];
  }

  return [
    ...result.futureInstallments.map((installment): TimelineItem => ({
      kind: 'installment',
      date: installment.paymentDate,
      number: installment.installmentNumber,
      balance: installment.balanceBefore,
      installmentAmount: installment.installmentAmount,
      interestAmount: installment.interestAmount,
      principalAmount: installment.principalAmount,
    })),
    ...result.futureOverpayments.map((overpayment): TimelineItem => ({
      kind: 'overpayment',
      date: overpayment.paymentDate,
      amount: overpayment.amount,
      principalReduction: overpayment.principalReduction,
    })),
  ].sort((left, right) => left.date.localeCompare(right.date));
};

export type ProjectionStats = OverpaymentStats;
