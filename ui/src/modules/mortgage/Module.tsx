import { useState } from 'react';
import { MortgageListView } from './MortgageListView';
import { CreateMortgageView } from './CreateMortgageView';
import { MortgageTimelineView } from './MortgageTimelineView';
import { RateChangesView } from './RateChangesView';
import { OverpaymentsView } from './OverpaymentsView';
import { DisbursementsView } from './DisbursementsView';
import type { MortgageListItem } from '../../api/mortgage/models';

type View = 'list' | 'create' | 'schedule' | 'addRateChange' | 'addOverpayment' | 'recordDisbursement';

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
        <MortgageTimelineView
          mortgageId={selectedMortgageId}
          onBack={handleBackToList}
          onAddRateChange={handleAddRateChange}
          onAddOverpayment={handleAddOverpayment}
          onRecordDisbursement={handleRecordDisbursement}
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
    </div>
  );
}
