import { useState } from 'react';
import { WorkspaceHeader, type InvestmentsMode } from './WorkspaceHeader';
import { AnalysisView } from './AnalysisView';
import { EditView } from './EditView';

export function Module() {
  const [mode, setMode] = useState<InvestmentsMode>('analysis');
  const [refreshToken, setRefreshToken] = useState(0);

  return (
    <div className="space-y-6">
      <WorkspaceHeader mode={mode} onModeChange={setMode} />
      {mode === 'analysis' ? (
        <AnalysisView refreshToken={refreshToken} onOpenEdit={() => setMode('edit')} />
      ) : (
        <EditView onChanged={() => setRefreshToken((value) => value + 1)} />
      )}
    </div>
  );
}
