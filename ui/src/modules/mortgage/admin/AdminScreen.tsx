import { useEffect, useState } from 'react';
import { useNavigate, useLocation, useParams } from 'react-router-dom';
import { AdminPanelView } from './AdminPanelView';
import { AdminUserDetailView } from './AdminMortgageDetailView';
import type { AdminUserListItem } from '../../../api/mortgage/models';
import { getAdminUser } from '../../../api/mortgage/endpoints';
import { LoadingSpinner, ErrorAlert } from '../shared/components/EditorCommon';

export function AdminScreen() {
  const navigate = useNavigate();
  const location = useLocation();
  const { userId } = useParams<{ userId: string }>();
  const stateUser = location.state?.user as AdminUserListItem | undefined;

  const [user, setUser] = useState<AdminUserListItem | undefined>(stateUser);
  const [loading, setLoading] = useState(!stateUser && !!userId);
  const [error, setError] = useState('');

  useEffect(() => {
    if (stateUser || !userId) return;

    let cancelled = false;
    setLoading(true);
    getAdminUser(userId)
      .then(data => { if (!cancelled) setUser(data); })
      .catch(() => { if (!cancelled) setError('Failed to load user.'); })
      .finally(() => { if (!cancelled) setLoading(false); });

    return () => { cancelled = true; };
  }, [userId, stateUser]);

  const handleSelectUser = (u: AdminUserListItem) => {
    navigate(`/mortgage/admin/${encodeURIComponent(u.userId)}`, { state: { user: u } });
  };

  if (loading) return <LoadingSpinner />;
  if (error) return <ErrorAlert message={error} />;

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
