import { useTranslation } from 'react-i18next';
import { Navigate, useNavigate, useParams } from 'react-router-dom';
import type { AccountItem, LoanItem } from '../../api/investments/models';
import { TabStrip } from '../../components/TabStrip';
import { DiversificationTab } from './analysis/DiversificationTab';
import { ExternalFlowsTab } from './analysis/ExternalFlowsTab';
import { OverviewTab } from './analysis/OverviewTab';

export type InvestmentsAnalysisTab = 'overview' | 'external-flows' | 'diversification';

const INVESTMENTS_ANALYSIS_TABS: InvestmentsAnalysisTab[] = ['overview', 'external-flows', 'diversification'];

interface Props {
  refreshToken: number;
  onOpenEdit: () => void;
  onOpenAccountDetails: (account: AccountItem, tab: InvestmentsAnalysisTab) => void;
  onOpenLoanDetails: (loan: LoanItem, tab: InvestmentsAnalysisTab) => void;
}

export function AnalysisView({ refreshToken, onOpenEdit, onOpenAccountDetails, onOpenLoanDetails }: Props) {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const { analysisTab } = useParams<{ analysisTab?: string }>();
  const activeTab = INVESTMENTS_ANALYSIS_TABS.includes(analysisTab as InvestmentsAnalysisTab)
    ? (analysisTab as InvestmentsAnalysisTab)
    : 'overview';

  if (analysisTab !== activeTab) {
    return <Navigate to={`/investments/analysis/${activeTab}`} replace />;
  }

  const tabs = [
    { value: 'overview' as InvestmentsAnalysisTab, label: t('investments.analysis.tabs.overview') },
    { value: 'external-flows' as InvestmentsAnalysisTab, label: t('investments.analysis.tabs.externalFlows') },
    { value: 'diversification' as InvestmentsAnalysisTab, label: t('investments.analysis.tabs.diversification') },
  ];

  return (
    <section className="space-y-6">
      <TabStrip
        value={activeTab}
        onChange={(tab) => navigate(`/investments/analysis/${tab}`)}
        options={tabs}
      />

      {activeTab === 'overview' && (
        <OverviewTab
          refreshToken={refreshToken}
          onOpenEdit={onOpenEdit}
          onOpenAccountDetails={(account) => onOpenAccountDetails(account, activeTab)}
          onOpenLoanDetails={(loan) => onOpenLoanDetails(loan, activeTab)}
        />
      )}

      {activeTab === 'external-flows' && (
        <ExternalFlowsTab refreshToken={refreshToken} />
      )}

      {activeTab === 'diversification' && (
        <DiversificationTab refreshToken={refreshToken} />
      )}
    </section>
  );
}
