import { useState } from 'react';
import { Navigate, Route, Routes, useLocation, useNavigate, useParams } from 'react-router-dom';
import type { AccountItem, LoanItem } from '../../api/investments/models';
import { WorkspaceHeader, type InvestmentsMode } from './WorkspaceHeader';
import { AnalysisView, type InvestmentsAnalysisTab } from './AnalysisView';
import { EditView } from './EditView';
import { AccountDetailsView } from './details/AccountDetailsView';
import { LoanDetailsView } from './details/LoanDetailsView';

const DEFAULT_ANALYSIS_TAB: InvestmentsAnalysisTab = 'overview';

function getModeFromPath(pathname: string): InvestmentsMode {
  return pathname.includes('/investments/edit') ? 'edit' : 'analysis';
}

function normalizeAnalysisTab(tab: string | undefined): InvestmentsAnalysisTab {
  if (tab === 'external-flows' || tab === 'diversification') {
    return tab;
  }

  return DEFAULT_ANALYSIS_TAB;
}

function mapPathToMode(pathname: string, nextMode: InvestmentsMode): string {
  const relative = pathname.replace(/^\/investments\/?/, '');
  const segments = relative.split('/').filter(Boolean);

  if (segments.length === 0) {
    return nextMode === 'analysis'
      ? `/investments/analysis/${DEFAULT_ANALYSIS_TAB}`
      : '/investments/edit';
  }

  if (nextMode === 'analysis') {
    if (segments[0] === 'analysis') {
      if (segments.length === 1) {
        return `/investments/analysis/${DEFAULT_ANALYSIS_TAB}`;
      }

      const activeTab = normalizeAnalysisTab(segments[1]);
      const rest = segments.slice(2);
      return rest.length > 0
        ? `/investments/analysis/${activeTab}/${rest.join('/')}`
        : `/investments/analysis/${activeTab}`;
    }

    const rest = segments[0] === 'edit' ? segments.slice(1) : [];
    return rest.length > 0
      ? `/investments/analysis/${DEFAULT_ANALYSIS_TAB}/${rest.join('/')}`
      : `/investments/analysis/${DEFAULT_ANALYSIS_TAB}`;
  }

  if (segments[0] === 'edit') {
    const rest = segments.slice(1);
    return rest.length > 0 ? `/investments/edit/${rest.join('/')}` : '/investments/edit';
  }

  if (segments[0] === 'analysis') {
    const rest = segments.length > 1 && normalizeAnalysisTab(segments[1]) === segments[1]
      ? segments.slice(2)
      : segments.slice(1);
    return rest.length > 0 ? `/investments/edit/${rest.join('/')}` : '/investments/edit';
  }

  return '/investments/edit';
}

interface DetailRouteProps {
  mode: InvestmentsMode;
  analysisTab?: InvestmentsAnalysisTab;
  onChanged: () => void;
}

function AccountDetailsRoute({ mode, analysisTab, onChanged }: DetailRouteProps) {
  const navigate = useNavigate();
  const { accountId } = useParams<{ accountId: string }>();
  const parsedAccountId = Number(accountId);
  const activeTab = normalizeAnalysisTab(analysisTab);
  const backPath = mode === 'analysis'
    ? `/investments/analysis/${activeTab}`
    : '/investments/edit';

  if (!accountId || Number.isNaN(parsedAccountId)) {
    return <Navigate to={backPath} replace />;
  }

  return (
    <AccountDetailsView
      mode={mode}
      accountId={parsedAccountId}
      onBack={() => navigate(backPath)}
      onChanged={onChanged}
    />
  );
}

function LoanDetailsRoute({ mode, analysisTab, onChanged }: DetailRouteProps) {
  const navigate = useNavigate();
  const { loanId } = useParams<{ loanId: string }>();
  const parsedLoanId = Number(loanId);
  const activeTab = normalizeAnalysisTab(analysisTab);
  const backPath = mode === 'analysis'
    ? `/investments/analysis/${activeTab}`
    : '/investments/edit';

  if (!loanId || Number.isNaN(parsedLoanId)) {
    return <Navigate to={backPath} replace />;
  }

  return (
    <LoanDetailsView
      mode={mode}
      loanId={parsedLoanId}
      onBack={() => navigate(backPath)}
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

  const openAccountDetails = (nextMode: InvestmentsMode, account: AccountItem, analysisTab: InvestmentsAnalysisTab = DEFAULT_ANALYSIS_TAB) => {
    if (nextMode === 'analysis') {
      navigate(`/investments/analysis/${analysisTab}/accounts/${account.id}`);
      return;
    }

    navigate(`/investments/edit/accounts/${account.id}`);
  };

  const openLoanDetails = (nextMode: InvestmentsMode, loan: LoanItem, analysisTab: InvestmentsAnalysisTab = DEFAULT_ANALYSIS_TAB) => {
    if (nextMode === 'analysis') {
      navigate(`/investments/analysis/${analysisTab}/loans/${loan.id}`);
      return;
    }

    navigate(`/investments/edit/loans/${loan.id}`);
  };

  return (
    <div className="space-y-6">
      <WorkspaceHeader mode={mode} onModeChange={(nextMode) => navigate(mapPathToMode(location.pathname, nextMode))} />

      <Routes>
        <Route index element={<Navigate to={`analysis/${DEFAULT_ANALYSIS_TAB}`} replace />} />

        <Route path="analysis" element={<Navigate to={DEFAULT_ANALYSIS_TAB} replace />} />

        <Route
          path="analysis/:analysisTab"
          element={(
            <AnalysisView
              refreshToken={refreshToken}
              onOpenEdit={() => navigate('/investments/edit')}
              onOpenAccountDetails={(account, analysisTab) => openAccountDetails('analysis', account, analysisTab)}
              onOpenLoanDetails={(loan, analysisTab) => openLoanDetails('analysis', loan, analysisTab)}
            />
          )}
        />
        <Route
          path="analysis/:analysisTab/accounts/:accountId"
          element={<AnalysisAccountDetailsRoute onChanged={triggerRefresh} />}
        />
        <Route
          path="analysis/:analysisTab/loans/:loanId"
          element={<AnalysisLoanDetailsRoute onChanged={triggerRefresh} />}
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

        <Route path="*" element={<Navigate to={`analysis/${DEFAULT_ANALYSIS_TAB}`} replace />} />
      </Routes>
    </div>
  );
}

function AnalysisAccountDetailsRoute({ onChanged }: { onChanged: () => void }) {
  const { analysisTab } = useParams<{ analysisTab?: string }>();

  return (
    <AccountDetailsRoute
      mode="analysis"
      analysisTab={normalizeAnalysisTab(analysisTab)}
      onChanged={onChanged}
    />
  );
}

function AnalysisLoanDetailsRoute({ onChanged }: { onChanged: () => void }) {
  const { analysisTab } = useParams<{ analysisTab?: string }>();

  return (
    <LoanDetailsRoute
      mode="analysis"
      analysisTab={normalizeAnalysisTab(analysisTab)}
      onChanged={onChanged}
    />
  );
}
