import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { TabStrip } from '../../../components/TabStrip';
import { AccountList as AnalysisAccountList } from './accounts/AccountList';
import { AccountDetail as AnalysisAccountDetail } from './accounts/AccountDetail';
import { PortfolioSummary } from './summary/PortfolioSummary';
import { DiversificationView } from './summary/DiversificationView';
import { ProfitabilityView } from './summary/ProfitabilityView';
import { LoanList as AnalysisLoanList } from './loans/LoanList';
import { LoanDetail as AnalysisLoanDetail } from './loans/LoanDetail';
import { OperationsView } from './operations/OperationsView';

import type { AccountDto, SelfLoanDto } from '../../../api/investments/models';

type AnalysisView = 'accounts' | 'summary' | 'diversification' | 'profitability' | 'loans' | 'operations';

export function AnalysisScreen() {
  const { t } = useTranslation();

  const [analysisView, setAnalysisView] = useState<AnalysisView>('accounts');
  const [selectedAccount, setSelectedAccount] = useState<AccountDto | null>(null);
  const [selectedLoan, setSelectedLoan] = useState<SelfLoanDto | null>(null);

  const [accountsRefreshKey, setAccountsRefreshKey] = useState(0);
  const [loansRefreshKey, setLoansRefreshKey] = useState(0);
  const refreshAccounts = () => setAccountsRefreshKey(k => k + 1);
  const refreshLoans = () => setLoansRefreshKey(k => k + 1);

  const analysisViews: { id: AnalysisView; label: string }[] = [
    { id: 'accounts', label: t('investments.nav.accounts') },
    { id: 'summary', label: t('investments.nav.summary') },
    { id: 'diversification', label: t('investments.nav.diversification') },
    { id: 'profitability', label: t('investments.nav.profitability') },
    { id: 'loans', label: t('investments.nav.loans') },
    { id: 'operations', label: t('investments.nav.operations') },
  ];

  return (
    <div className="mt-6">
      {!selectedAccount && !selectedLoan && (
        <TabStrip
          value={analysisView}
          onChange={(v) => setAnalysisView(v as AnalysisView)}
          options={analysisViews.map(v => ({ value: v.id, label: v.label }))}
        />
      )}

      <div className="mt-6">
          {!selectedAccount && !selectedLoan && analysisView === 'accounts' && (
          <AnalysisAccountList onSelectAccount={setSelectedAccount} refreshKey={accountsRefreshKey} />
        )}

        {!selectedAccount && !selectedLoan && analysisView === 'summary' && <PortfolioSummary />}
        {!selectedAccount && !selectedLoan && analysisView === 'diversification' && <DiversificationView />}
        {!selectedAccount && !selectedLoan && analysisView === 'profitability' && <ProfitabilityView />}
        {!selectedAccount && !selectedLoan && analysisView === 'loans' && (
          <AnalysisLoanList onSelectLoan={setSelectedLoan} refreshKey={loansRefreshKey} />
        )}
        {!selectedAccount && !selectedLoan && analysisView === 'operations' && (
          <OperationsView />
        )}

        {selectedAccount && (
          <AnalysisAccountDetail
            account={selectedAccount}
            onBack={() => setSelectedAccount(null)}
            onUpdated={refreshAccounts}
          />
        )}

        {selectedLoan && (
          <AnalysisLoanDetail
            loan={selectedLoan}
            onBack={() => setSelectedLoan(null)}
            onUpdated={refreshLoans}
          />
        )}
      </div>
    </div>
  );
}

export default AnalysisScreen;
