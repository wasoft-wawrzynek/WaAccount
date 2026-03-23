import { useState } from 'react';
import { MortgageListView } from './MortgageListView';
import { CreateMortgageView } from './CreateMortgageView';
import { MortgageDetailView } from './MortgageDetailView';
import { RateChangesView } from './RateChangesView';
import { OverpaymentsView } from './OverpaymentsView';
import { DisbursementsView } from './DisbursementsView';
import type { MortgageListItem } from '../../api/mortgage/models';

type View = 'list' | 'create' | 'detail' | 'rateChanges' | 'overpayments' | 'disbursements';

export function MortgageModule() {
  const [activeView, setActiveView] = useState<View>('list');
  const [selectedMortgage, setSelectedMortgage] = useState<MortgageListItem | null>(null);

  const handleSelectMortgage = (mortgage: MortgageListItem) => {
    setSelectedMortgage(mortgage);
    setActiveView('detail');
  };

  const handleMortgageCreated = () => {
    setActiveView('list');
  };

  const handleBackToDetail = () => setActiveView('detail');
  const handleBackToList = () => {
    setSelectedMortgage(null);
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
      {activeView === 'detail' && selectedMortgage !== null && (
        <MortgageDetailView
          mortgage={selectedMortgage}
          onBack={handleBackToList}
          onRateChanges={() => setActiveView('rateChanges')}
          onOverpayments={() => setActiveView('overpayments')}
          onDisbursements={() => setActiveView('disbursements')}
        />
      )}
      {activeView === 'rateChanges' && selectedMortgage !== null && (
        <RateChangesView
          mortgageId={selectedMortgage.id}
          onBack={handleBackToDetail}
          onSuccess={handleBackToDetail}
        />
      )}
      {activeView === 'overpayments' && selectedMortgage !== null && (
        <OverpaymentsView
          mortgageId={selectedMortgage.id}
          onBack={handleBackToDetail}
          onSuccess={handleBackToDetail}
        />
      )}
      {activeView === 'disbursements' && selectedMortgage !== null && (
        <DisbursementsView
          mortgageId={selectedMortgage.id}
          onBack={handleBackToDetail}
          onSuccess={handleBackToDetail}
        />
      )}
    </div>
  );
}
