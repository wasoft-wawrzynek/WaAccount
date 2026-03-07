import { useState } from 'react';
import { MortgageListView } from './MortgageListView';
import { CreateMortgageView } from './CreateMortgageView';
import { MortgageScheduleView } from './MortgageScheduleView';
import { AddRateChangeView } from './AddRateChangeView';
import { AddOverpaymentView } from './AddOverpaymentView';

type View = 'list' | 'create' | 'schedule' | 'addRateChange' | 'addOverpayment';

export function MortgageModule() {
  const [activeView, setActiveView] = useState<View>('list');
  const [selectedMortgageId, setSelectedMortgageId] = useState<number | null>(null);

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
        <MortgageScheduleView
          mortgageId={selectedMortgageId}
          onBack={handleBackToList}
          onAddRateChange={handleAddRateChange}
          onAddOverpayment={handleAddOverpayment}
        />
      )}
      {activeView === 'addRateChange' && selectedMortgageId !== null && (
        <AddRateChangeView
          mortgageId={selectedMortgageId}
          onBack={handleBackToSchedule}
          onSuccess={handleBackToSchedule}
        />
      )}
      {activeView === 'addOverpayment' && selectedMortgageId !== null && (
        <AddOverpaymentView
          mortgageId={selectedMortgageId}
          onBack={handleBackToSchedule}
          onSuccess={handleBackToSchedule}
        />
      )}
    </div>
  );
}
