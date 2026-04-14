import { useTranslation } from "react-i18next";
import type { PitDividendsSummary } from "../../../../api";
import { formatCurrency } from "../../shared/helpers";

type Props = {
  dividends: PitDividendsSummary;
};

export function DividendsSectionCard({ dividends }: Props) {
  const { t } = useTranslation();

  return (
    <div className="rounded-2xl border border-primary-600/20 dark:border-primary-500/20 p-5 bg-white/70 dark:bg-dark-900/60 space-y-4">
      <div className="space-y-1">
        <p className="text-xs font-bold uppercase tracking-wide text-dark-900 dark:text-primary-400">
          {t("degiro.reports.sectionG.title")}
        </p>
        <p className="text-xs text-light-700 dark:text-gray-400">
          {t("degiro.reports.sectionG.hint")}
        </p>
      </div>

      <dl className="divide-y divide-light-300 dark:divide-dark-700">
        <div className="py-2 flex items-center justify-between gap-3">
          <dt className="text-sm text-light-700 dark:text-gray-300">
            {t("degiro.reports.components.dividendsTotal")}
          </dt>
          <dd className="text-sm font-bold text-dark-900 dark:text-white">
            {formatCurrency(dividends.dividendsTotalPln, "PLN")}
          </dd>
        </div>
      </dl>

      <p className="text-xs text-light-700 dark:text-gray-400">
        {t("degiro.reports.formulas.dividendTax", {
          dividends: formatCurrency(dividends.dividendsTotalPln, "PLN"),
          tax: formatCurrency(dividends.dividendTaxPln, "PLN"),
        })}
      </p>

      <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
        <div className="p-4 rounded-xl bg-primary-500/10">
          <p className="text-xs font-bold uppercase tracking-wide text-dark-900 dark:text-primary-300">
            {t("degiro.reports.pitFields.dividendTaxTitle")}
          </p>
          <p className="text-sm text-light-700 dark:text-gray-300 mt-1">
            {t("degiro.reports.pitFields.dividendTaxField")}
          </p>
          <p className="text-lg font-black text-dark-900 dark:text-white mt-2">
            {formatCurrency(dividends.dividendTaxPln, "PLN")}
          </p>
        </div>
      </div>
    </div>
  );
}
