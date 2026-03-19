import { useState } from 'react';
import { MortgageListView } from './MortgageListView';
import { CreateMortgageView } from './CreateMortgageView';
import { MortgageScheduleView } from './MortgageScheduleView';
import { AddRateChangeView } from './AddRateChangeView';
import { AddOverpaymentView } from './AddOverpaymentView';
import { RecordDisbursementView } from './RecordDisbursementView';
import type { MortgageSchedule } from '../../api/mortgage/models';

type View = 'list' | 'create' | 'schedule' | 'addRateChange' | 'addOverpayment' | 'recordDisbursement';

export function MortgageModule() {
  const [activeView, setActiveView] = useState<View>('list');
  const [selectedMortgageId, setSelectedMortgageId] = useState<number | null>(null);
  const [cachedSchedule, setCachedSchedule] = useState<MortgageSchedule | null>(null);

  const handleSelectMortgage = (id: number) => {
    setSelectedMortgageId(id);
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
    setCachedSchedule(null);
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
        <MortgageScheduleView
          mortgageId={selectedMortgageId}
          onBack={handleBackToList}
          onAddRateChange={handleAddRateChange}
          onAddOverpayment={handleAddOverpayment}
          onRecordDisbursement={handleRecordDisbursement}
          onScheduleLoaded={setCachedSchedule}
        />
      )}
      {activeView === 'addRateChange' && selectedMortgageId !== null && (
        <AddRateChangeView
          mortgageId={selectedMortgageId}
          schedule={cachedSchedule}
          onBack={handleBackToSchedule}
          onSuccess={handleBackToSchedule}
        />
      )}
      {activeView === 'addOverpayment' && selectedMortgageId !== null && (
        <AddOverpaymentView
          mortgageId={selectedMortgageId}
          schedule={cachedSchedule}
          onBack={handleBackToSchedule}
          onSuccess={handleBackToSchedule}
        />
      )}
      {activeView === 'recordDisbursement' && selectedMortgageId !== null && (
        <RecordDisbursementView
          mortgageId={selectedMortgageId}
          schedule={cachedSchedule}
          onBack={handleBackToSchedule}
          onSuccess={handleBackToSchedule}
        />
      )}
    </div>
  );
}
