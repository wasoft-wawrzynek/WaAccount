import { useTranslation } from "react-i18next";
import type { PitCapitalGainsSummary } from "../../../../api";
import { formatCurrency } from "../../shared/helpers";

type Props = {
  capitalGains: PitCapitalGainsSummary;
};

export function CapitalGainsSectionCard({ capitalGains }: Props) {
  const { t } = useTranslation();

  return (
    <div className="rounded-2xl border border-primary-600/20 dark:border-primary-500/20 p-5 bg-white/70 dark:bg-dark-900/60 space-y-4">
      <div className="space-y-1">
        <p className="text-xs font-bold uppercase tracking-wide text-dark-900 dark:text-primary-400">
          {t("degiro.reports.sectionC.title")}
        </p>
        <p className="text-xs text-light-700 dark:text-gray-400">
          {t("degiro.reports.sectionC.hint")}
        </p>
      </div>

      <CapitalGainsBreakdown capitalGains={capitalGains} />
      <LossCarryforwardTable capitalGains={capitalGains} />

      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-3">
        <div className="p-4 rounded-xl bg-primary-500/10">
          <p className="text-xs font-bold uppercase tracking-wide text-dark-900 dark:text-primary-300">
            {t("degiro.reports.pitFields.revenueTitle")}
          </p>
          <p className="text-sm text-light-700 dark:text-gray-300 mt-1">
            {t("degiro.reports.pitFields.revenueField")}
          </p>
          <p className="text-lg font-black text-dark-900 dark:text-white mt-2">
            {formatCurrency(capitalGains.salesRevenuePln, "PLN")}
          </p>
        </div>
        <div className="p-4 rounded-xl bg-primary-500/10">
          <p className="text-xs font-bold uppercase tracking-wide text-dark-900 dark:text-primary-300">
            {t("degiro.reports.pitFields.costsTitle")}
          </p>
          <p className="text-sm text-light-700 dark:text-gray-300 mt-1">
            {t("degiro.reports.pitFields.costsField")}
          </p>
          <p className="text-lg font-black text-dark-900 dark:text-white mt-2">
            {formatCurrency(capitalGains.taxDeductibleCostsPln, "PLN")}
          </p>
        </div>
        <div className="p-4 rounded-xl bg-primary-500/10">
          <p className="text-xs font-bold uppercase tracking-wide text-dark-900 dark:text-primary-300">
            {t("degiro.reports.lossCarryforward.field28Title")}
          </p>
          <p className="text-sm text-light-700 dark:text-gray-300 mt-1">
            {t("degiro.reports.lossCarryforward.field28Field")}
          </p>
          <p className="text-lg font-black text-dark-900 dark:text-white mt-2">
            {formatCurrency(capitalGains.totalLossToDeductPln, "PLN")}
          </p>
        </div>
      </div>
    </div>
  );
}

function CapitalGainsBreakdown({
  capitalGains,
}: {
  capitalGains: PitCapitalGainsSummary;
}) {
  const { t } = useTranslation();
  const netResult =
    capitalGains.salesRevenuePln - capitalGains.taxDeductibleCostsPln;
  const netResultColor =
    netResult > 0
      ? "text-green-600 dark:text-green-400"
      : netResult < 0
        ? "text-red-600 dark:text-red-400"
        : "text-dark-900 dark:text-white";

  return (
    <dl className="divide-y divide-light-300 dark:divide-dark-700">
      <div className="py-2 flex items-center justify-between gap-3">
        <dt className="text-sm text-light-700 dark:text-gray-300">
          {t("degiro.reports.components.salesRevenue")}
        </dt>
        <dd className="text-sm font-bold text-dark-900 dark:text-white">
          {formatCurrency(capitalGains.salesRevenuePln, "PLN")}
        </dd>
      </div>
      <div className="py-2 flex items-center justify-between gap-3">
        <dt className="text-sm text-light-700 dark:text-gray-300">
          {t("degiro.reports.components.salesCost")}
        </dt>
        <dd className="text-sm font-bold text-dark-900 dark:text-white">
          {formatCurrency(capitalGains.salesCostPln, "PLN")}
        </dd>
      </div>
      <div className="py-2 flex items-center justify-between gap-3">
        <dt className="text-sm text-light-700 dark:text-gray-300">
          {t("degiro.reports.components.transactionFees")}
        </dt>
        <dd className="text-sm font-bold text-dark-900 dark:text-white">
          {formatCurrency(capitalGains.transactionFeesPln, "PLN")}
        </dd>
      </div>
      <div className="py-2 flex items-center justify-between gap-3">
        <dt className="text-sm font-semibold text-dark-900 dark:text-gray-200">
          {t("degiro.reports.components.netResult")}
        </dt>
        <dd className={`text-sm font-bold ${netResultColor}`}>
          {formatCurrency(netResult, "PLN")}
        </dd>
      </div>
    </dl>
  );
}

function LossCarryforwardTable({
  capitalGains,
}: {
  capitalGains: PitCapitalGainsSummary;
}) {
  const { t } = useTranslation();

  return (
    <div className="space-y-2 pt-1">
      <p className="text-xs font-bold uppercase tracking-wide text-dark-900 dark:text-primary-400">
        {t("degiro.reports.lossCarryforward.title")}
      </p>
      <p className="text-xs text-light-700 dark:text-gray-400">
        {t("degiro.reports.lossCarryforward.hint")}
      </p>
      {capitalGains.previousYearLosses.length === 0 ? (
        <p className="text-sm text-light-700 dark:text-gray-400">
          {t("degiro.reports.lossCarryforward.noLosses")}
        </p>
      ) : (
        <>
          <table className="w-full text-sm">
            <thead>
              <tr className="border-b border-light-300 dark:border-dark-700">
                <th className="py-1 text-left font-semibold text-dark-900 dark:text-gray-200">
                  {t("degiro.reports.lossCarryforward.year")}
                </th>
                <th className="py-1 text-right font-semibold text-dark-900 dark:text-gray-200">
                  {t("degiro.reports.lossCarryforward.lossAmount")}
                </th>
                <th className="py-1 text-right font-semibold text-dark-900 dark:text-gray-200">
                  {t("degiro.reports.lossCarryforward.alreadySettled")}
                </th>
                <th className="py-1 text-right font-semibold text-dark-900 dark:text-gray-200">
                  {t("degiro.reports.lossCarryforward.settledThisYear")}
                </th>
              </tr>
            </thead>
            <tbody className="divide-y divide-light-300 dark:divide-dark-700">
              {capitalGains.previousYearLosses.map((loss) => (
                <tr key={loss.year}>
                  <td className="py-1.5 text-light-700 dark:text-gray-300">
                    {loss.year}
                  </td>
                  <td className="py-1.5 text-right font-bold text-red-600 dark:text-red-400">
                    {formatCurrency(loss.lossAmountPln, "PLN")}
                  </td>
                  <td className="py-1.5 text-right text-light-700 dark:text-gray-400">
                    {formatCurrency(loss.alreadySettledPln, "PLN")}
                  </td>
                  <td className="py-1.5 text-right font-bold text-amber-600 dark:text-amber-400">
                    {formatCurrency(loss.settledThisYearPln, "PLN")}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </>
      )}
    </div>
  );
}
