import { useState } from 'react';
import { useNavigate, useLocation } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { TabStrip } from '../../../../components/TabStrip';
import { OverviewView } from './overview/OverviewView';
import { TimelineView } from './timeline/TimelineView';
import { OverpaymentProjectionView } from './projection/OverpaymentProjectionView';
import { ComparisonView } from './comparison/ComparisonView';
import { ScenariosView } from './comparison/scenarios/ScenariosView';

type AnalysisTab = 'overview' | 'timeline' | 'projection' | 'comparison';

const ANALYSIS_TABS: AnalysisTab[] = ['overview', 'timeline', 'projection', 'comparison'];

interface Props {
  mortgageId: number;
}

export function AnalysisScreen({ mortgageId }: Props) {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const location = useLocation();
  const [managingScenarios, setManagingScenarios] = useState(false);

  const tabFromUrl = location.pathname.split('/')[4] as AnalysisTab | undefined;
  const activeTab = tabFromUrl && ANALYSIS_TABS.includes(tabFromUrl) ? tabFromUrl : 'overview';

  const tabs = [
    { value: 'overview' as AnalysisTab, label: t('mortgage.workspace.sections.overview') },
    { value: 'timeline' as AnalysisTab, label: t('mortgage.workspace.sections.timeline') },
    { value: 'projection' as AnalysisTab, label: t('mortgage.workspace.sections.projection') },
    { value: 'comparison' as AnalysisTab, label: t('mortgage.workspace.sections.comparison') },
  ];

  const handleTabChange = (tab: AnalysisTab) => {
    setManagingScenarios(false);
    navigate(`/mortgage/${mortgageId}/analysis/${tab}`);
  };

  return (
    <div className="space-y-6">
      <TabStrip value={activeTab} onChange={handleTabChange} options={tabs} />
      {activeTab === 'overview' && <OverviewView mortgageId={mortgageId} />}
      {activeTab === 'timeline' && <TimelineView mortgageId={mortgageId} />}
      {activeTab === 'projection' && <OverpaymentProjectionView mortgageId={mortgageId} />}
      {activeTab === 'comparison' && !managingScenarios && (
        <ComparisonView mortgageId={mortgageId} onManageScenarios={() => setManagingScenarios(true)} />
      )}
      {activeTab === 'comparison' && managingScenarios && (
        <ScenariosView mortgageId={mortgageId} onBack={() => setManagingScenarios(false)} />
      )}
    </div>
  );
}
