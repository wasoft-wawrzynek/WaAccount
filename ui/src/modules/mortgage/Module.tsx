import { useState } from 'react';
import { MortgageListView } from './list/MortgageListView';
import { CreateMortgageView } from './create/CreateMortgageView';
import { AnalysisScreen } from './analysis/AnalysisScreen';
import { SetupScreen } from './setup/SetupScreen';
import type { MortgageListItem } from '../../api/mortgage/models';
import { MortgageWorkspaceHeader, type MortgageMode } from './MortgageWorkspaceHeader';

type View = 'list' | 'create' | 'analysis' | 'setup';

export function MortgageModule() {
  const [activeView, setActiveView] = useState<View>('list');
  const [selectedMortgageId, setSelectedMortgageId] = useState<number | null>(null);
  const [selectedMortgageName, setSelectedMortgageName] = useState('');
  const [autoSelect, setAutoSelect] = useState(true);

  const handleSelectMortgage = (mortgage: MortgageListItem) => {
    setSelectedMortgageId(mortgage.id);
    setSelectedMortgageName(mortgage.name);
    setActiveView('analysis');
  };

  const handleMortgageCreated = (id: number, name: string) => {
    setSelectedMortgageId(id);
    setSelectedMortgageName(name);
    setActiveView('analysis');
  };

  const handleBackToList = () => {
    setSelectedMortgageId(null);
    setSelectedMortgageName('');
    setAutoSelect(false);
    setActiveView('list');
  };

  const activeMode: MortgageMode | null =
    activeView === 'analysis' || activeView === 'setup' ? activeView : null;

  return (
    <div className="space-y-8">
      {activeView === 'list' && (
        <MortgageListView
          onSelectMortgage={handleSelectMortgage}
          onCreateNew={() => setActiveView('create')}
          autoSelect={autoSelect}
        />
      )}
      {activeView === 'create' && (
        <CreateMortgageView
          onCreated={handleMortgageCreated}
          onBack={handleBackToList}
        />
      )}
      {activeMode !== null && selectedMortgageId !== null && selectedMortgageName && (
        <div className="space-y-6">
          <MortgageWorkspaceHeader
            mortgageName={selectedMortgageName}
            activeMode={activeMode}
            onModeChange={setActiveView}
            onBackToList={handleBackToList}
          />
          {activeView === 'analysis' && <AnalysisScreen mortgageId={selectedMortgageId} />}
          {activeView === 'setup' && <SetupScreen mortgageId={selectedMortgageId} />}
        </div>
      )}
    </div>
  );
}


