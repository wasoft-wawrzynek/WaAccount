import { useState } from 'react';
import { MortgageListView } from './list/MortgageListView';
import { CreateMortgageView } from './create/CreateMortgageView';
import { TimelineView } from './timeline/TimelineView';
import { ComparisonView } from './comparison/ComparisonView';
import { ScenariosView } from './scenarios/ScenariosView';
import { OverpaymentProjectionView } from './projection/OverpaymentProjectionView';
import { DisbursementsView } from './details/disbursements/DisbursementsView';
import { RateChangesView } from './details/rateChanges/RateChangesView';
import { OverpaymentsView } from './details/overpayments/OverpaymentsView';
import type { MortgageListItem } from '../../api/mortgage/models';
import { MortgageWorkspaceHeader, type MortgageNavSection } from './shared/components/MortgageWorkspaceHeader';

type View = 'list' | 'create' | MortgageNavSection | 'manageScenarios';

export function MortgageModule() {
  const [activeView, setActiveView] = useState<View>('list');
  const [selectedMortgageId, setSelectedMortgageId] = useState<number | null>(null);
  const [selectedMortgageName, setSelectedMortgageName] = useState('');

  const handleSelectMortgage = (mortgage: MortgageListItem) => {
    setSelectedMortgageId(mortgage.id);
    setSelectedMortgageName(mortgage.name);
    setActiveView('timeline');
  };

  const handleMortgageCreated = (id: number, name: string) => {
    setSelectedMortgageId(id);
    setSelectedMortgageName(name);
    setActiveView('timeline');
  };

  const handleOpenSection = (section: MortgageNavSection) => setActiveView(section);
  const handleManageScenarios = () => setActiveView('manageScenarios');
  const handleBackToList = () => {
    setSelectedMortgageId(null);
    setSelectedMortgageName('');
    setActiveView('list');
  };

  const activeSection: MortgageNavSection | null =
    activeView === 'list' || activeView === 'create'
      ? null
      : activeView === 'manageScenarios'
        ? 'comparison'
        : activeView;

  const workspaceContent =
    selectedMortgageId !== null && activeView === 'timeline' ? (
      <TimelineView mortgageId={selectedMortgageId} />
    ) : selectedMortgageId !== null && activeView === 'disbursements' ? (
      <DisbursementsView mortgageId={selectedMortgageId} onBack={() => {}} onSuccess={() => {}} hideBackButton />
    ) : selectedMortgageId !== null && activeView === 'rateChanges' ? (
      <RateChangesView mortgageId={selectedMortgageId} onBack={() => {}} onSuccess={() => {}} hideBackButton />
    ) : selectedMortgageId !== null && activeView === 'overpayments' ? (
      <OverpaymentsView mortgageId={selectedMortgageId} onBack={() => {}} onSuccess={() => {}} hideBackButton />
    ) : selectedMortgageId !== null && activeView === 'projection' ? (
      <OverpaymentProjectionView mortgageId={selectedMortgageId} />
    ) : selectedMortgageId !== null && activeView === 'comparison' ? (
      <ComparisonView mortgageId={selectedMortgageId} onManageScenarios={handleManageScenarios} />
    ) : selectedMortgageId !== null && activeView === 'manageScenarios' ? (
      <ScenariosView mortgageId={selectedMortgageId} onBack={() => setActiveView('comparison')} />
    ) : null;

  return (
    <div className="space-y-8">
      {activeView === 'list' && (
        <MortgageListView
          onSelectMortgage={handleSelectMortgage}
          onCreateNew={() => setActiveView('create')}
        />
      )}
      {activeView === 'create' && (
        <CreateMortgageView
          onCreated={handleMortgageCreated}
          onBack={handleBackToList}
        />
      )}
      {activeSection !== null && selectedMortgageId !== null && selectedMortgageName && (
        <div className="space-y-6">
          <MortgageWorkspaceHeader
            mortgageName={selectedMortgageName}
            activeSection={activeSection}
            onSectionChange={handleOpenSection}
            onBackToList={handleBackToList}
          />
          {workspaceContent}
        </div>
      )}
    </div>
  );
}

