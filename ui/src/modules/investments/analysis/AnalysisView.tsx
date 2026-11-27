import type { ComponentType } from 'react';
import { useTranslation } from 'react-i18next';
import { Navigate, useNavigate, useParams } from 'react-router-dom';
import { TabStrip } from '../../../components/TabStrip';
import { DiversificationTab } from './diversification/DiversificationTab';
import { ExternalFlowsTab } from './externalFlows/ExternalFlowsTab';
import { OverviewTab } from './overview/OverviewTab';
import { ANALYSIS_TABS, investmentsPaths, isAnalysisTab, type AnalysisTab } from '../routes';

const TAB_CONTENT: Record<AnalysisTab, { labelKey: string; Component: ComponentType }> = {
  overview: { labelKey: 'investments.analysis.tabs.overview', Component: OverviewTab },
  'external-flows': { labelKey: 'investments.analysis.tabs.externalFlows', Component: ExternalFlowsTab },
  diversification: { labelKey: 'investments.analysis.tabs.diversification', Component: DiversificationTab },
};

export function AnalysisView() {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const { analysisTab } = useParams<{ analysisTab: string }>();

  if (!isAnalysisTab(analysisTab)) {
    return <Navigate to={investmentsPaths.analysis()} replace />;
  }

  const { Component: ActiveTab } = TAB_CONTENT[analysisTab];

  return (
    <section className="space-y-6">
      <TabStrip
        value={analysisTab}
        onChange={(tab) => navigate(investmentsPaths.analysis(tab), { replace: true })}
        options={ANALYSIS_TABS.map((tab) => ({ value: tab, label: t(TAB_CONTENT[tab].labelKey) }))}
      />

      <ActiveTab />
    </section>
  );
}
