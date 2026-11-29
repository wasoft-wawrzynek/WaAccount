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

  // A user passed via navigation state is used directly; otherwise it is fetched by id.
  // The fetch result is tagged with its id, so loading/error are derived for the current id.
  const needsFetch = !stateUser && !!userId;
  const [fetched, setFetched] = useState<{ userId: string; user?: AdminUserListItem; error?: string } | null>(null);

  useEffect(() => {
    if (!needsFetch || !userId) return;

    let cancelled = false;
    getAdminUser(userId)
      .then(data => { if (!cancelled) setFetched({ userId, user: data }); })
      .catch(() => { if (!cancelled) setFetched({ userId, error: 'Failed to load user.' }); });

    return () => { cancelled = true; };
  }, [userId, needsFetch]);

  const fetchedForCurrent = needsFetch && fetched?.userId === userId ? fetched : null;
  const loading = needsFetch && !fetchedForCurrent;
  const error = fetchedForCurrent?.error ?? '';
  const user = stateUser ?? fetchedForCurrent?.user;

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
