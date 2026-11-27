import { Navigate, Route, Routes, useParams } from 'react-router-dom';
import type { WorkspaceMode } from '../../components/WorkspaceModeSwitch';
import { WorkspaceHeader } from './WorkspaceHeader';
import { AnalysisView } from './analysis/AnalysisView';
import { EditView } from './edit/EditView';
import { AccountDetailsView } from './details/AccountDetailsView';
import { LoanDetailsView } from './details/LoanDetailsView';
import { DEFAULT_ANALYSIS_TAB, investmentsPaths, useBackToList } from './routes';

const WORKSPACE_MODES: WorkspaceMode[] = ['analysis', 'edit'];

interface DetailsRouteProps {
  mode: WorkspaceMode;
  kind: 'account' | 'loan';
}

function DetailsRoute({ mode, kind }: DetailsRouteProps) {
  const { id } = useParams<{ id: string }>();
  const parsedId = Number(id);
  const listPath = investmentsPaths.list(mode);
  const onBack = useBackToList(listPath);

  if (!Number.isInteger(parsedId)) {
    return <Navigate to={listPath} replace />;
  }

  const canManage = mode === 'edit';

  return kind === 'account'
    ? <AccountDetailsView accountId={parsedId} canManage={canManage} onBack={onBack} />
    : <LoanDetailsView loanId={parsedId} canManage={canManage} onBack={onBack} />;
}

export function Module() {
  return (
    <div className="space-y-6">
      <WorkspaceHeader />

      <Routes>
        <Route index element={<Navigate to={investmentsPaths.analysis()} replace />} />
        <Route path="analysis" element={<Navigate to={DEFAULT_ANALYSIS_TAB} replace />} />
        <Route path="analysis/:analysisTab" element={<AnalysisView />} />
        <Route path="edit" element={<EditView />} />

        {WORKSPACE_MODES.flatMap((mode) => [
          <Route key={`${mode}-account`} path={`${mode}/accounts/:id`} element={<DetailsRoute mode={mode} kind="account" />} />,
          <Route key={`${mode}-loan`} path={`${mode}/loans/:id`} element={<DetailsRoute mode={mode} kind="loan" />} />,
        ])}

        <Route path="*" element={<Navigate to={investmentsPaths.analysis()} replace />} />
      </Routes>
    </div>
  );
}
