import { useState } from 'react';
import { MortgageListView } from './list/MortgageListView';
import { CreateMortgageView } from './create/CreateMortgageView';
import { TimelineView } from './timeline/TimelineView';
import { RateChangesView } from './rateChanges/RateChangesView';
import { OverpaymentsView } from './overpayments/OverpaymentsView';
import { DisbursementsView } from './disbursements/DisbursementsView';
import { ComparisonView } from './comparison/ComparisonView';
import { ScenarioSettingsView } from './scenarios/ScenarioSettingsView';
import type { MortgageListItem } from '../../api/mortgage/models';

type View =
  | 'list'
  | 'create'
  | 'schedule'
  | 'addRateChange'
  | 'addOverpayment'
  | 'recordDisbursement'
  | 'compare'
  | 'scenarioSettings';

export function MortgageModule() {
  const [activeView, setActiveView] = useState<View>('list');
  const [selectedMortgageId, setSelectedMortgageId] = useState<number | null>(null);
  const [selectedMortgageName, setSelectedMortgageName] = useState<string>('');

  const handleSelectMortgage = (mortgage: MortgageListItem) => {
    setSelectedMortgageId(mortgage.id);
    setSelectedMortgageName(mortgage.name);
    setActiveView('schedule');
  };

  const handleMortgageCreated = (id: number) => {
    setSelectedMortgageId(id);
    setActiveView('schedule');
  };

  const handleAddRateChange = () => setActiveView('addRateChange');
  const handleAddOverpayment = () => setActiveView('addOverpayment');
  const handleRecordDisbursement = () => setActiveView('recordDisbursement');
  const handleCompare = () => setActiveView('compare');
  const handleManageScenarios = () => setActiveView('scenarioSettings');
  const handleBackToSchedule = () => setActiveView('schedule');
  const handleBackToCompare = () => setActiveView('compare');
  const handleBackToList = () => {
    setSelectedMortgageId(null);
    setSelectedMortgageName('');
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
          onCompare={handleCompare}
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
      {activeView === 'compare' && selectedMortgageId !== null && (
        <ComparisonView
          mortgageId={selectedMortgageId}
          mortgageName={selectedMortgageName}
          onBack={handleBackToSchedule}
          onManageScenarios={handleManageScenarios}
        />
      )}
      {activeView === 'scenarioSettings' && selectedMortgageId !== null && (
        <ScenarioSettingsView
          mortgageId={selectedMortgageId}
          onBack={handleBackToCompare}
        />
      )}
    </div>
  );
}
