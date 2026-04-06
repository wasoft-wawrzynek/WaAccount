import { useTranslation } from "react-i18next";
import type { ProjectedScheduleResult } from "../../../api/mortgage/models";
import { formatCurrency, formatDate } from "../shared/helpers";
import type { CurrentBaselineSummary } from "./types";

export function ProjectionSummaryCards({
  result,
  baseline,
}: {
  result: ProjectedScheduleResult;
  baseline: CurrentBaselineSummary | null;
}) {
  const { t } = useTranslation();
  const [nextMilestone] = result.balanceMilestones;

  return (
    <div className="grid grid-cols-2 sm:grid-cols-3 gap-3">
      <div className="bg-white/30 dark:bg-dark-800/40 border border-primary-600/20 dark:border-primary-500/15 rounded-2xl p-4">
        <p className="text-xs font-bold uppercase tracking-wider text-dark-500 dark:text-gray-400 mb-1">
          {t("mortgage.projection.summary.payoffDate")}
        </p>
        <p className="text-lg font-black text-primary-700 dark:text-primary-400">
          {result.estimatedPayoffDate
            ? formatDate(result.estimatedPayoffDate)
            : "—"}
        </p>
        {baseline && (
          <p className="mt-1 text-xs text-dark-500 dark:text-gray-500">
            ({t("mortgage.projection.summary.currentBaseline")}:{" "}
            {baseline.payoffDate ? formatDate(baseline.payoffDate) : "—"})
          </p>
        )}
      </div>

      <div className="bg-white/30 dark:bg-dark-800/40 border border-primary-600/20 dark:border-primary-500/15 rounded-2xl p-4">
        <p className="text-xs font-bold uppercase tracking-wider text-dark-500 dark:text-gray-400 mb-1">
          {t("mortgage.projection.summary.totalInterest")}
        </p>
        <p className="text-lg font-black text-dark-900 dark:text-gray-200">
          {formatCurrency(result.totalFutureInterest)}
        </p>
        {baseline && (
          <p className="mt-1 text-xs text-dark-500 dark:text-gray-500">
            ({t("mortgage.projection.summary.currentBaseline")}:{" "}
            {formatCurrency(baseline.futureInterest)})
          </p>
        )}
      </div>

      <div className="bg-white/30 dark:bg-dark-800/40 border border-primary-600/20 dark:border-primary-500/15 rounded-2xl p-4 col-span-2 sm:col-span-1">
        <p className="text-xs font-bold uppercase tracking-wider text-dark-500 dark:text-gray-400 mb-1">
          {t("mortgage.projection.summary.totalCost")}
        </p>
        <p className="text-lg font-black text-dark-900 dark:text-gray-200">
          {formatCurrency(
            result.totalFutureInstallmentCost +
              result.totalFutureOverpaymentCost,
          )}
        </p>
        {baseline && (
          <p className="mt-1 text-xs text-dark-500 dark:text-gray-500">
            ({t("mortgage.projection.summary.currentBaseline")}:{" "}
            {formatCurrency(baseline.futureCost)})
          </p>
        )}
      </div>

      {result.balanceMilestones.length > 0 && (
        <div className="col-span-2 sm:col-span-3 px-1 pt-1">
          <p className="text-xs font-bold uppercase tracking-wider text-dark-500 dark:text-gray-400">
            {t("mortgage.projection.summary.balanceMilestones")}
          </p>

          <div className="mt-3 overflow-hidden rounded-2xl bg-white/20 dark:bg-dark-900/20 divide-y divide-dark-200/60 dark:divide-dark-700/60">
            {result.balanceMilestones.map((milestone, index) => (
              <div
                key={`${milestone.thresholdAmount}-${milestone.crossedOn}`}
                className="flex items-center justify-between gap-4 px-4 py-3"
              >
                <div className="min-w-0">
                  <p
                    className={`text-sm ${index === 0 ? "font-black text-dark-900 dark:text-gray-100" : "font-semibold text-dark-700 dark:text-gray-300"}`}
                  >
                    {t("mortgage.projection.summary.balanceBelow", {
                      amount: formatCurrency(milestone.thresholdAmount),
                    })}
                  </p>
                </div>

                <div className="flex items-center gap-3 shrink-0">
                  {index === 0 && (
                    <span
                      className="inline-flex h-2.5 w-2.5 rounded-full bg-primary-600 dark:bg-primary-400"
                      aria-hidden="true"
                    />
                  )}
                  <p
                    className={`text-sm whitespace-nowrap ${index === 0 ? "font-semibold text-dark-800 dark:text-gray-200" : "text-dark-500 dark:text-gray-500"}`}
                  >
                    {formatDate(milestone.crossedOn)}
                  </p>
                </div>
              </div>
            ))}
          </div>
        </div>
      )}
    </div>
  );
}
