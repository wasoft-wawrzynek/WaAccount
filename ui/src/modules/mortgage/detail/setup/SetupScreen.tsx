import { useNavigate, useLocation } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { TabStrip } from "../../../../components/TabStrip";
import { DisbursementsView } from "./disbursements/DisbursementsView";
import { RateChangesView } from "./rateChanges/RateChangesView";
import { OverpaymentsView } from "./overpayments/OverpaymentsView";
import { SettingsView } from "./settings/SettingsView";

type SetupTab = "disbursements" | "rateChanges" | "overpayments" | "settings";

const SETUP_TABS: SetupTab[] = ["settings", "overpayments", "rateChanges", "disbursements"];

interface Props {
  mortgageId: number;
}

export function SetupScreen({ mortgageId }: Props) {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const location = useLocation();

  const tabFromUrl = location.pathname.split("/")[4] as SetupTab | undefined;
  const activeTab =
    tabFromUrl && SETUP_TABS.includes(tabFromUrl)
      ? tabFromUrl
      : "settings";

  const tabs = [
    {
      value: "settings" as SetupTab,
      label: t("mortgage.workspace.sections.settings"),
    },
    {
      value: "overpayments" as SetupTab,
      label: t("mortgage.workspace.sections.overpayments"),
    },
    {
      value: "rateChanges" as SetupTab,
      label: t("mortgage.workspace.sections.rateChanges"),
    },
    {
      value: "disbursements" as SetupTab,
      label: t("mortgage.workspace.sections.disbursements"),
    },
  ];

  const handleSuccess = () => {
    navigate(`/mortgage/${mortgageId}/setup/${activeTab}`);
  };

  return (
    <div className="space-y-6">
      <TabStrip
        value={activeTab}
        onChange={(tab) => navigate(`/mortgage/${mortgageId}/setup/${tab}`)}
        options={tabs}
      />
      {activeTab === "disbursements" && (
        <DisbursementsView
          mortgageId={mortgageId}
          onBack={handleSuccess}
          onSuccess={handleSuccess}
          hideBackButton
        />
      )}
      {activeTab === "rateChanges" && (
        <RateChangesView
          mortgageId={mortgageId}
          onBack={handleSuccess}
          onSuccess={handleSuccess}
          hideBackButton
        />
      )}
      {activeTab === "overpayments" && (
        <OverpaymentsView
          mortgageId={mortgageId}
          onBack={handleSuccess}
          onSuccess={handleSuccess}
          hideBackButton
        />
      )}
      {activeTab === "settings" && (
        <SettingsView
          mortgageId={mortgageId}
          onBack={handleSuccess}
          onSuccess={handleSuccess}
          hideBackButton
        />
      )}
    </div>
  );
}
