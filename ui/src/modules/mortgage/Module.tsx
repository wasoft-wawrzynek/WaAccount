import { useState } from 'react';
import { MortgageListView } from './list/MortgageListView';
import { CreateMortgageView } from './create/CreateMortgageView';
import { TimelineView } from './timeline/TimelineView';
import { MortgageDetailsView, type MortgageDetailsTab } from './details/MortgageDetailsView';
import { ComparisonView } from './comparison/ComparisonView';
import { ScenariosView } from './scenarios/ScenariosView';
import { OverpaymentProjectionView } from './projection/OverpaymentProjectionView';
import type { MortgageListItem } from '../../api/mortgage/models';

type View = 'list' | 'create' | 'schedule' | 'details' | 'comparison' | 'manageScenarios' | 'overpaymentProjection';

export function MortgageModule() {
  const [activeView, setActiveView] = useState<View>('list');
  const [selectedMortgageId, setSelectedMortgageId] = useState<number | null>(null);
  const [detailsTab, setDetailsTab] = useState<MortgageDetailsTab>('disbursements');

  const handleSelectMortgage = (mortgage: MortgageListItem) => {
    setSelectedMortgageId(mortgage.id);
    setActiveView('schedule');
  };

  const handleMortgageCreated = (id: number) => {
    setSelectedMortgageId(id);
    setActiveView('schedule');
  };

  const handleOpenDetails = (tab: MortgageDetailsTab = 'disbursements') => {
    setDetailsTab(tab);
    setActiveView('details');
  };
  const handleBackToSchedule = () => setActiveView('schedule');
  const handleOpenComparison = () => setActiveView('comparison');
  const handleManageScenarios = () => setActiveView('manageScenarios');
  const handleOpenProjection = () => setActiveView('overpaymentProjection');
  const handleBackToList = () => {
    setSelectedMortgageId(null);
    setDetailsTab('disbursements');
    setActiveView('list');
  };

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
      {activeView === 'schedule' && selectedMortgageId !== null && (
        <TimelineView
          mortgageId={selectedMortgageId}
          onBack={handleBackToList}
          onOpenDetails={handleOpenDetails}
          onOpenComparison={handleOpenComparison}
          onOpenProjection={handleOpenProjection}
        />
      )}
      {activeView === 'details' && selectedMortgageId !== null && (
        <MortgageDetailsView
          mortgageId={selectedMortgageId}
          initialTab={detailsTab}
          onBack={handleBackToSchedule}
          onTabChange={setDetailsTab}
        />
      )}
      {activeView === 'comparison' && selectedMortgageId !== null && (
        <ComparisonView
          mortgageId={selectedMortgageId}
          onBack={handleBackToSchedule}
          onManageScenarios={handleManageScenarios}
        />
      )}
      {activeView === 'manageScenarios' && selectedMortgageId !== null && (
        <ScenariosView
          mortgageId={selectedMortgageId}
          onBack={() => setActiveView('comparison')}
        />
      )}
      {activeView === 'overpaymentProjection' && selectedMortgageId !== null && (
        <OverpaymentProjectionView
          mortgageId={selectedMortgageId}
          onBack={handleBackToSchedule}
        />
      )}
    </div>
  );
}
