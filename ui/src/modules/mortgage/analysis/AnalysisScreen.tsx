import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { TabStrip } from '../../../components/TabStrip';
import { TimelineView } from './timeline/TimelineView';
import { OverpaymentProjectionView } from './projection/OverpaymentProjectionView';
import { ComparisonView } from './comparison/ComparisonView';
import { ScenariosView } from './scenarios/ScenariosView';

type AnalysisTab = 'timeline' | 'projection' | 'comparison';

interface Props {
  mortgageId: number;
}

export function AnalysisScreen({ mortgageId }: Props) {
  const { t } = useTranslation();
  const [activeTab, setActiveTab] = useState<AnalysisTab>('timeline');
  const [managingScenarios, setManagingScenarios] = useState(false);

  const tabs = [
    { value: 'timeline' as AnalysisTab, label: t('mortgage.workspace.sections.timeline') },
    { value: 'projection' as AnalysisTab, label: t('mortgage.workspace.sections.projection') },
    { value: 'comparison' as AnalysisTab, label: t('mortgage.workspace.sections.comparison') },
  ];

  const handleTabChange = (tab: AnalysisTab) => {
    setActiveTab(tab);
    setManagingScenarios(false);
  };

  return (
    <div className="space-y-6">
      <TabStrip value={activeTab} onChange={handleTabChange} options={tabs} />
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
