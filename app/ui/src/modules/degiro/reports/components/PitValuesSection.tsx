import { useTranslation } from "react-i18next";
import type { PitYearSummary } from "../../../../api";
import { CapitalGainsSectionCard } from "./CapitalGainsSectionCard";
import { DividendsSectionCard } from "./DividendsSectionCard";

type PitValuesSectionProps = {
  loading: boolean;
  summary: PitYearSummary | null;
};

export function PitValuesSection({ loading, summary }: PitValuesSectionProps) {
  const { t } = useTranslation();

  if (loading) {
    return (
      <p className="text-sm font-semibold text-dark-900 dark:text-gray-200">
        {t("degiro.reports.loadingTaxValues")}
      </p>
    );
  }

  if (!summary) {
    return (
      <p className="text-sm font-semibold text-dark-800 dark:text-gray-300">
        {t("degiro.reports.noTaxData")}
      </p>
    );
  }

  return (
    <div className="space-y-4">
      <CapitalGainsSectionCard capitalGains={summary.capitalGains} />
      <DividendsSectionCard dividends={summary.dividends} />
    </div>
  );
}

