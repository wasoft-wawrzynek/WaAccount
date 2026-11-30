import { useState, useEffect } from 'react';
import { Routes, Route, Navigate, useNavigate, useParams, useMatch } from 'react-router-dom';
import { AnalysisScreen } from './analysis/AnalysisScreen';
import { SetupScreen } from './setup/SetupScreen';
import { getMortgages } from '../../../api/mortgage/endpoints';
import { MortgageDetailHeader, type MortgageMode } from './MortgageDetailHeader';

export function MortgageDetailLayout() {
  const { mortgageId } = useParams<{ mortgageId: string }>();
  const navigate = useNavigate();
  const id = Number(mortgageId);
  const isValidId = !!mortgageId && !Number.isNaN(id);
  const [mortgageName, setMortgageName] = useState('');
  const isSetup = useMatch('/mortgage/:mortgageId/setup/*');
  const activeMode: MortgageMode = isSetup ? 'setup' : 'analysis';

  useEffect(() => {
    if (!isValidId) return;
    getMortgages()
      .then(list => {
        const found = list.find(m => m.id === id);
        if (found) setMortgageName(found.name);
        else navigate('/mortgage', { replace: true });
      })
      .catch(() => navigate('/mortgage', { replace: true }));
  }, [id, isValidId, navigate]);

  if (!isValidId) {
    return <Navigate to="/mortgage" replace />;
  }

  return (
    <div className="space-y-6">
      <MortgageDetailHeader
        mortgageName={mortgageName || 'Loading...'}
        activeMode={activeMode}
        onModeChange={(mode) => navigate(`/mortgage/${id}/${mode}`)}
        onBackToList={() => navigate('/mortgage', { state: { skipAutoSelect: true } })}
      />
      <Routes>
        <Route path="analysis/*" element={<AnalysisScreen mortgageId={id} />} />
        <Route path="setup/*" element={<SetupScreen mortgageId={id} />} />
        <Route path="*" element={<Navigate to="analysis/overview" replace />} />
      </Routes>
    </div>
  );
}
