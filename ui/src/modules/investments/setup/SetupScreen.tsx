import { useState, useEffect } from 'react';
import { useTranslation } from 'react-i18next';
import { TabStrip } from '../../../components/TabStrip';

import { AccountList as SetupAccountList } from './accounts/AccountList';
import { AccountDialog } from './accounts/AccountDialog';
import { AccountDetail as SetupAccountDetail } from './accounts/AccountDetail';
import { LoanList as SetupLoanList } from './loans/LoanList';
import { LoanDialog } from './loans/LoanDialog';
import { LoanDetail as SetupLoanDetail } from './loans/LoanDetail';

import type { AccountDto, SelfLoanDto } from '../../../api/investments/models';

type ConfigSection = 'accounts' | 'loans';

interface Props {
  transferDoneMarker?: number;
}

export function SetupScreen({ transferDoneMarker }: Props) {
  const { t } = useTranslation();

  const [configSection, setConfigSection] = useState<ConfigSection>('accounts');
  const [showNewAccountForm, setShowNewAccountForm] = useState(false);
  const [showNewLoanForm, setShowNewLoanForm] = useState(false);
  const [showAccountDialog, setShowAccountDialog] = useState(false);
  const [showLoanDialog, setShowLoanDialog] = useState(false);
  const [selectedAccount, setSelectedAccount] = useState<AccountDto | null>(null);
  const [selectedLoan, setSelectedLoan] = useState<SelfLoanDto | null>(null);

  const [accountsRefreshKey, setAccountsRefreshKey] = useState(0);
  const [loansRefreshKey, setLoansRefreshKey] = useState(0);
  const refreshAccounts = () => setAccountsRefreshKey(k => k + 1);
  const refreshLoans = () => setLoansRefreshKey(k => k + 1);

  // refresh accounts when a transfer was just recorded in Module
  useEffect(() => {
    if (typeof transferDoneMarker === 'number') refreshAccounts();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [transferDoneMarker]);

  const configSections: { id: ConfigSection; label: string }[] = [
    { id: 'accounts', label: t('investments.nav.accounts') },
    { id: 'loans', label: t('investments.nav.loans') },
  ];

  return (
    <div className="mt-6">
      {!selectedAccount && !selectedLoan && (
        <TabStrip
          value={configSection}
          onChange={(v) => { setConfigSection(v as ConfigSection); setShowNewAccountForm(false); setShowNewLoanForm(false); }}
          options={configSections.map(s => ({ value: s.id, label: s.label }))}
        />
      )}

      <div className="mt-6">
        {/* Accounts */}
        {!selectedAccount && !selectedLoan && configSection === 'accounts' && !showNewAccountForm && (
          <SetupAccountList onSelectAccount={setSelectedAccount} onCreateNew={() => setShowAccountDialog(true)} refreshKey={accountsRefreshKey} />
        )}
        {/* Transfer dialog is hosted by Module header; SetupScreen does not show it */}
        {showAccountDialog && (
          <AccountDialog onDone={() => { refreshAccounts(); setShowAccountDialog(false); }} onClose={() => setShowAccountDialog(false)} />
        )}
        {selectedAccount && (
          <SetupAccountDetail account={selectedAccount} onBack={() => setSelectedAccount(null)} onUpdated={refreshAccounts} />
        )}

        {/* Loans */}
        {!selectedAccount && !selectedLoan && configSection === 'loans' && !showNewLoanForm && (
          <SetupLoanList onSelectLoan={setSelectedLoan} onCreateNew={() => setShowLoanDialog(true)} refreshKey={loansRefreshKey} />
        )}
        {showLoanDialog && (
          <LoanDialog onDone={() => { refreshLoans(); setShowLoanDialog(false); }} onClose={() => setShowLoanDialog(false)} />
        )}
        {selectedLoan && (
          <SetupLoanDetail loan={selectedLoan} onBack={() => setSelectedLoan(null)} onUpdated={refreshLoans} />
        )}
      </div>
      {/* Transfer dialog is hosted by Module header; SetupScreen does not render it */}
    </div>
  );
}

export default SetupScreen;
