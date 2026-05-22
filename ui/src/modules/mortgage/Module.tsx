import { useEffect, useState } from 'react';
import { useNavigate, useLocation, useNavigationType } from 'react-router-dom';
import { MortgageListView } from './list/MortgageListView';
import { CreateMortgageView } from './create/CreateMortgageView';
import { AnalysisScreen } from './analysis/AnalysisScreen';
import { SetupScreen } from './setup/SetupScreen';
import { AdminPanelView } from './admin/AdminPanelView';
import { AdminUserDetailView } from './admin/AdminMortgageDetailView';
import type { MortgageListItem, AdminUserListItem } from '../../api/mortgage/models';
import { getMortgages } from '../../api/mortgage/endpoints';
import { MortgageWorkspaceHeader, type MortgageMode } from './MortgageWorkspaceHeader';

type View = 'list' | 'create' | 'analysis' | 'setup' | 'admin' | 'adminDetail';

function parseMortgagePath(pathname: string): { view: View; mortgageId: number | null; adminUserId: string | null } {
  if (pathname === '/mortgage/new') return { view: 'create', mortgageId: null, adminUserId: null };
  if (pathname === '/mortgage/admin') return { view: 'admin', mortgageId: null, adminUserId: null };
  const adminDetailMatch = pathname.match(/^\/mortgage\/admin\/([^/]+)$/);
  if (adminDetailMatch) return { view: 'adminDetail', mortgageId: null, adminUserId: decodeURIComponent(adminDetailMatch[1]) };
  const match = pathname.match(/^\/mortgage\/(\d+)\/(analysis|setup)/);
  if (match) return { view: match[2] as 'analysis' | 'setup', mortgageId: parseInt(match[1]), adminUserId: null };
  return { view: 'list', mortgageId: null, adminUserId: null };
}

export function MortgageModule() {
  const navigate = useNavigate();
  const location = useLocation();
  const navigationType = useNavigationType();
  const { view, mortgageId, adminUserId } = parseMortgagePath(location.pathname);
  const [mortgageName, setMortgageName] = useState('');
  const [selectedAdminUser, setSelectedAdminUser] = useState<AdminUserListItem | null>(null);

  useEffect(() => {
    if (mortgageId === null) {
      setMortgageName('');
      return;
    }
    getMortgages()
      .then(list => {
        const found = list.find(m => m.id === mortgageId);
        if (found) setMortgageName(found.name);
        else navigate('/mortgage', { replace: true });
      })
      .catch(() => navigate('/mortgage', { replace: true }));
  }, [mortgageId, navigate]);

  const handleSelectMortgage = (mortgage: MortgageListItem) => {
    setMortgageName(mortgage.name);
    navigate(`/mortgage/${mortgage.id}/analysis/timeline`);
  };

  const handleMortgageCreated = (id: number, name: string) => {
    setMortgageName(name);
    navigate(`/mortgage/${id}/analysis/timeline`);
  };

  const handleBackToList = () => {
    navigate('/mortgage', { state: { skipAutoSelect: true } });
  };

  const handleSelectAdminUser = (user: AdminUserListItem) => {
    setSelectedAdminUser(user);
    navigate(`/mortgage/admin/${encodeURIComponent(user.userId)}`);
  };

  const activeMode: MortgageMode | null =
    view === 'analysis' || view === 'setup' ? view : null;
  
  const [isLoading, setIsLoading] = useState(false);

  useEffect(() => {
    if (mortgageId === null) {
      setIsLoading(false);
      return;
    }
    if (activeMode !== null && !mortgageName) {
      setIsLoading(true);
    } else {
      setIsLoading(false);
    }
  }, [mortgageId, activeMode, mortgageName]);

  return (
    <div className="space-y-8">
      {view === 'list' && (
        <MortgageListView
          onSelectMortgage={handleSelectMortgage}
          onCreateNew={() => navigate('/mortgage/new')}
          onOpenAdmin={() => navigate('/mortgage/admin')}
          autoSelect={location.state?.skipAutoSelect !== true && (navigationType !== 'POP' || location.key === 'default')}
        />
      )}
      {view === 'create' && (
        <CreateMortgageView
          onCreated={handleMortgageCreated}
          onBack={handleBackToList}
        />
      )}
      {view === 'admin' && (
        <AdminPanelView
          onSelectUser={handleSelectAdminUser}
          onBack={handleBackToList}
        />
      )}
      {view === 'adminDetail' && selectedAdminUser !== null && (
        <AdminUserDetailView
          user={selectedAdminUser}
          onBack={() => navigate('/mortgage/admin')}
        />
      )}
      {view === 'adminDetail' && selectedAdminUser === null && (
        // Fallback to admin list if state was lost (e.g. page refresh)
        <AdminPanelView
          onSelectUser={handleSelectAdminUser}
          onBack={handleBackToList}
        />
      )}
      {activeMode !== null && mortgageId !== null && (
        <div className="space-y-6">
          <MortgageWorkspaceHeader
            mortgageName={mortgageName || (isLoading ? 'Loading...' : '')}
            activeMode={activeMode}
            onModeChange={(mode) => navigate(`/mortgage/${mortgageId}/${mode}`)}
            onBackToList={handleBackToList}
          />
          {view === 'analysis' && <AnalysisScreen mortgageId={mortgageId} />}
          {view === 'setup' && <SetupScreen mortgageId={mortgageId} />}
        </div>
      )}
    </div>
  );
}

