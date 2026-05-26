import { Routes, Route, useNavigate, useLocation, useNavigationType } from 'react-router-dom';
import { MortgageListView } from './list/MortgageListView';
import { CreateMortgageView } from './create/CreateMortgageView';
import { AdminPanelView } from './admin/AdminPanelView';
import { AdminScreen } from './admin/AdminScreen';
import { MortgageDetailLayout } from './detail/MortgageDetailLayout';

export function MortgageModule() {
  const navigate = useNavigate();
  const location = useLocation();
  const navigationType = useNavigationType();
  const autoSelect = location.state?.skipAutoSelect !== true &&
    (navigationType !== 'POP' || location.key === 'default');

  return (
    <div className="space-y-8">
      <Routes>
        <Route path="/" element={
          <MortgageListView
            onSelectMortgage={(m) => navigate(`/mortgage/${m.id}/analysis/timeline`)}
            onCreateNew={() => navigate('/mortgage/new')}
            onOpenAdmin={() => navigate('/mortgage/admin')}
            autoSelect={autoSelect}
          />
        } />
        <Route path="new" element={
          <CreateMortgageView
            onCreated={(id) => navigate(`/mortgage/${id}/analysis/timeline`)}
            onBack={() => navigate('/mortgage', { state: { skipAutoSelect: true } })}
          />
        } />
        <Route path="admin" element={
          <AdminPanelView
            onSelectUser={(u) => navigate(`/mortgage/admin/${encodeURIComponent(u.userId)}`, { state: { user: u } })}
            onBack={() => navigate('/mortgage', { state: { skipAutoSelect: true } })}
          />
        } />
        <Route path="admin/:userId" element={<AdminScreen />} />
        <Route path=":mortgageId/*" element={<MortgageDetailLayout />} />
      </Routes>
    </div>
  );
}
