import { useState } from 'react';
import { Navigate, Route, Routes, useLocation, useNavigate, useParams } from 'react-router-dom';
import type { AccountItem, LoanItem } from '../../api/investments/models';
import { WorkspaceHeader, type InvestmentsMode } from './WorkspaceHeader';
import { AnalysisView } from './AnalysisView';
import { EditView } from './EditView';
import { AccountDetailsView } from './details/AccountDetailsView';
import { LoanDetailsView } from './details/LoanDetailsView';

function getModeFromPath(pathname: string): InvestmentsMode {
  return pathname.includes('/investments/edit') ? 'edit' : 'analysis';
}

function mapPathToMode(pathname: string, nextMode: InvestmentsMode): string {
  const relative = pathname.replace(/^\/investments\/?/, '');
  const segments = relative.split('/').filter(Boolean);

  if (segments.length === 0) {
    return `/investments/${nextMode}`;
  }

  if (segments[0] === 'analysis' || segments[0] === 'edit') {
    segments[0] = nextMode;
    return `/investments/${segments.join('/')}`;
  }

  return `/investments/${nextMode}`;
}

interface DetailRouteProps {
  mode: InvestmentsMode;
  onChanged: () => void;
}

function AccountDetailsRoute({ mode, onChanged }: DetailRouteProps) {
  const navigate = useNavigate();
  const { accountId } = useParams<{ accountId: string }>();
  const parsedAccountId = Number(accountId);

  if (!accountId || Number.isNaN(parsedAccountId)) {
    return <Navigate to={`/investments/${mode}`} replace />;
  }

  return (
    <AccountDetailsView
      mode={mode}
      accountId={parsedAccountId}
      onBack={() => navigate(`/investments/${mode}`)}
      onChanged={onChanged}
    />
  );
}

function LoanDetailsRoute({ mode, onChanged }: DetailRouteProps) {
  const navigate = useNavigate();
  const { loanId } = useParams<{ loanId: string }>();
  const parsedLoanId = Number(loanId);

  if (!loanId || Number.isNaN(parsedLoanId)) {
    return <Navigate to={`/investments/${mode}`} replace />;
  }

  return (
    <LoanDetailsView
      mode={mode}
      loanId={parsedLoanId}
      onBack={() => navigate(`/investments/${mode}`)}
      onChanged={onChanged}
    />
  );
}

export function Module() {
  const location = useLocation();
  const navigate = useNavigate();
  const mode = getModeFromPath(location.pathname);
  const [refreshToken, setRefreshToken] = useState(0);

  const triggerRefresh = () => {
    setRefreshToken((value) => value + 1);
  };

  const openAccountDetails = (nextMode: InvestmentsMode, account: AccountItem) => {
    navigate(`/investments/${nextMode}/accounts/${account.id}`);
  };

  const openLoanDetails = (nextMode: InvestmentsMode, loan: LoanItem) => {
    navigate(`/investments/${nextMode}/loans/${loan.id}`);
  };

  return (
    <div className="space-y-6">
      <WorkspaceHeader mode={mode} onModeChange={(nextMode) => navigate(mapPathToMode(location.pathname, nextMode))} />

      <Routes>
        <Route index element={<Navigate to="analysis" replace />} />

        <Route
          path="analysis"
          element={(
            <AnalysisView
              refreshToken={refreshToken}
              onOpenEdit={() => navigate('/investments/edit')}
              onOpenAccountDetails={(account) => openAccountDetails('analysis', account)}
              onOpenLoanDetails={(loan) => openLoanDetails('analysis', loan)}
            />
          )}
        />
        <Route
          path="analysis/accounts/:accountId"
          element={<AccountDetailsRoute mode="analysis" onChanged={triggerRefresh} />}
        />
        <Route
          path="analysis/loans/:loanId"
          element={<LoanDetailsRoute mode="analysis" onChanged={triggerRefresh} />}
        />

        <Route
          path="edit"
          element={(
            <EditView
              refreshToken={refreshToken}
              onChanged={triggerRefresh}
              onOpenAccountDetails={(account) => openAccountDetails('edit', account)}
              onOpenLoanDetails={(loan) => openLoanDetails('edit', loan)}
            />
          )}
        />
        <Route
          path="edit/accounts/:accountId"
          element={<AccountDetailsRoute mode="edit" onChanged={triggerRefresh} />}
        />
        <Route
          path="edit/loans/:loanId"
          element={<LoanDetailsRoute mode="edit" onChanged={triggerRefresh} />}
        />

        <Route path="*" element={<Navigate to="analysis" replace />} />
      </Routes>
    </div>
  );
}
