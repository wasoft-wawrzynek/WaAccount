import { useState } from 'react';
import { MortgageListView } from './list/MortgageListView';
import { CreateMortgageView } from './create/CreateMortgageView';
import { TimelineView } from './timeline/TimelineView';
import { RateChangesView } from './rateChanges/RateChangesView';
import { OverpaymentsView } from './overpayments/OverpaymentsView';
import { DisbursementsView } from './disbursements/DisbursementsView';
import { ComparisonView } from './comparison/ComparisonView';
import { ScenariosView } from './scenarios/ScenariosView';
import { OverpaymentProjectionView } from './projection/OverpaymentProjectionView';
import type { MortgageListItem } from '../../api/mortgage/models';

type View = 'list' | 'create' | 'schedule' | 'addRateChange' | 'addOverpayment' | 'recordDisbursement' | 'comparison' | 'manageScenarios' | 'overpaymentProjection';

export function MortgageModule() {
  const [activeView, setActiveView] = useState<View>('list');
  const [selectedMortgageId, setSelectedMortgageId] = useState<number | null>(null);

  const handleSelectMortgage = (mortgage: MortgageListItem) => {
    setSelectedMortgageId(mortgage.id);
    setActiveView('schedule');
  };

  const handleMortgageCreated = (id: number) => {
    setSelectedMortgageId(id);
    setActiveView('schedule');
  };

  const handleAddRateChange = () => setActiveView('addRateChange');
  const handleAddOverpayment = () => setActiveView('addOverpayment');
  const handleRecordDisbursement = () => setActiveView('recordDisbursement');
  const handleBackToSchedule = () => setActiveView('schedule');
  const handleOpenComparison = () => setActiveView('comparison');
  const handleManageScenarios = () => setActiveView('manageScenarios');
  const handleOpenProjection = () => setActiveView('overpaymentProjection');
  const handleBackToList = () => {
    setSelectedMortgageId(null);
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
          onAddRateChange={handleAddRateChange}
          onAddOverpayment={handleAddOverpayment}
          onRecordDisbursement={handleRecordDisbursement}
          onOpenComparison={handleOpenComparison}
          onOpenProjection={handleOpenProjection}
        />
      )}
      {activeView === 'addRateChange' && selectedMortgageId !== null && (
        <RateChangesView
          mortgageId={selectedMortgageId}
          onBack={handleBackToSchedule}
          onSuccess={handleBackToSchedule}
        />
      )}
      {activeView === 'addOverpayment' && selectedMortgageId !== null && (
        <OverpaymentsView
          mortgageId={selectedMortgageId}
          onBack={handleBackToSchedule}
          onSuccess={handleBackToSchedule}
        />
      )}
      {activeView === 'recordDisbursement' && selectedMortgageId !== null && (
        <DisbursementsView
          mortgageId={selectedMortgageId}
          onBack={handleBackToSchedule}
          onSuccess={handleBackToSchedule}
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
