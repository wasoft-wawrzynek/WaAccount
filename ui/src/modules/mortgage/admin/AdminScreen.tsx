import { useNavigate, useLocation } from 'react-router-dom';
import { AdminPanelView } from './AdminPanelView';
import { AdminUserDetailView } from './AdminMortgageDetailView';
import type { AdminUserListItem } from '../../../api/mortgage/models';

export function AdminScreen() {
  const navigate = useNavigate();
  const location = useLocation();
  const user = location.state?.user as AdminUserListItem | undefined;

  const handleSelectUser = (u: AdminUserListItem) => {
    navigate(`/mortgage/admin/${encodeURIComponent(u.userId)}`, { state: { user: u } });
  };

  if (!user) {
    return (
      <AdminPanelView
        onSelectUser={handleSelectUser}
        onBack={() => navigate('/mortgage', { state: { skipAutoSelect: true } })}
      />
    );
  }

  return (
    <AdminUserDetailView
      user={user}
      onBack={() => navigate('/mortgage/admin')}
    />
  );
}
