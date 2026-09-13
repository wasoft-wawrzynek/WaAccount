import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { TabStrip } from '../../components/TabStrip';
import { AccountList } from './accounts/AccountList';
import { AccountForm } from './accounts/AccountForm';
import { AccountDetail } from './accounts/AccountDetail';
import { TransferDialog } from './transfers/TransferDialog';
import { PortfolioSummary } from './summary/PortfolioSummary';
import { DiversificationView } from './summary/DiversificationView';
import { ProfitabilityView } from './summary/ProfitabilityView';
import { LoanList } from './loans/LoanList';
import { LoanDetail } from './loans/LoanDetail';
import { LoanForm } from './loans/LoanForm';
import { OperationsView } from './operations/OperationsView';
import type { AccountDto, SelfLoanDto } from '../../api/investments/models';

type Mode = 'analysis' | 'config';
type AnalysisView = 'accounts' | 'summary' | 'diversification' | 'profitability' | 'loans' | 'operations';
type ConfigSection = 'accounts' | 'loans';

export function Module() {
  const { t } = useTranslation();
  const [mode, setMode] = useState<Mode>('analysis');

  // Analysis state
  const [analysisView, setAnalysisView] = useState<AnalysisView>('accounts');
  const [selectedAnalysisAccount, setSelectedAnalysisAccount] = useState<AccountDto | null>(null);
  const [selectedAnalysisLoan, setSelectedAnalysisLoan] = useState<SelfLoanDto | null>(null);
  const [showTransferDialog, setShowTransferDialog] = useState(false);

  // Config state
  const [configSection, setConfigSection] = useState<ConfigSection>('accounts');
  const [showNewAccountForm, setShowNewAccountForm] = useState(false);
  const [showNewLoanForm, setShowNewLoanForm] = useState(false);
  const [selectedConfigAccount, setSelectedConfigAccount] = useState<AccountDto | null>(null);
  const [selectedConfigLoan, setSelectedConfigLoan] = useState<SelfLoanDto | null>(null);

  const [accountsRefreshKey, setAccountsRefreshKey] = useState(0);
  const [loansRefreshKey, setLoansRefreshKey] = useState(0);

  const refreshAccounts = () => setAccountsRefreshKey(k => k + 1);
  const refreshLoans = () => setLoansRefreshKey(k => k + 1);

  const handleModeChange = (newMode: Mode) => {
    setMode(newMode);
    setSelectedAnalysisAccount(null);
    setSelectedAnalysisLoan(null);
    setSelectedConfigAccount(null);
    setSelectedConfigLoan(null);
    setShowNewAccountForm(false);
    setShowNewLoanForm(false);
  };

  const analysisViews: { id: AnalysisView; label: string }[] = [
    { id: 'accounts', label: t('investments.nav.accounts') },
    { id: 'summary', label: t('investments.nav.summary') },
    { id: 'diversification', label: t('investments.nav.diversification') },
    { id: 'profitability', label: t('investments.nav.profitability') },
    { id: 'loans', label: t('investments.nav.loans') },
    { id: 'operations', label: t('investments.nav.operations') },
  ];
  const configSections: { id: ConfigSection; label: string }[] = [
    { id: 'accounts', label: t('investments.nav.accounts') },
    { id: 'loans', label: t('investments.nav.loans') },
  ];

  const activeItemClass =
    'flex items-center gap-1.5 px-2.5 sm:px-3 py-1.5 rounded-lg bg-primary-500 text-black shadow-sm shadow-primary-500/30 text-xs sm:text-sm font-bold transition-all duration-200';
  const inactiveItemClass =
    'flex items-center gap-1.5 px-2.5 sm:px-3 py-1.5 rounded-lg text-dark-500 dark:text-gray-400 hover:text-dark-900 dark:hover:text-gray-200 text-xs sm:text-sm font-semibold transition-colors duration-150';

  const analysisIcon = (
    <svg className="w-4 h-4 flex-shrink-0" fill="none" viewBox="0 0 24 24" stroke="currentColor">
      <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M9 19v-6a2 2 0 00-2-2H5a2 2 0 00-2 2v6a2 2 0 002 2h2a2 2 0 002-2zm0 0V9a2 2 0 012-2h2a2 2 0 012 2v10m-6 0a2 2 0 002 2h2a2 2 0 002-2m0 0V5a2 2 0 012-2h2a2 2 0 012 2v14a2 2 0 01-2 2h-2a2 2 0 01-2-2z" />
    </svg>
  );
  const configIcon = (
    <svg className="w-4 h-4 flex-shrink-0" fill="none" viewBox="0 0 24 24" stroke="currentColor">
      <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M10.325 4.317c.426-1.756 2.924-1.756 3.35 0a1.724 1.724 0 002.573 1.066c1.543-.94 3.31.826 2.37 2.37a1.724 1.724 0 001.065 2.572c1.756.426 1.756 2.924 0 3.35a1.724 1.724 0 00-1.066 2.573c.94 1.543-.826 3.31-2.37 2.37a1.724 1.724 0 00-2.572 1.065c-.426 1.756-2.924 1.756-3.35 0a1.724 1.724 0 00-2.573-1.066c-1.543.94-3.31-.826-2.37-2.37a1.724 1.724 0 00-1.065-2.572c-1.756-.426-1.756-2.924 0-3.35a1.724 1.724 0 001.066-2.573c-.94-1.543.826-3.31 2.37-2.37.996.608 2.296.07 2.572-1.065z" />
      <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M15 12a3 3 0 11-6 0 3 3 0 016 0z" />
    </svg>
  );
  const transferIcon = (
    <svg className="w-4 h-4 flex-shrink-0" fill="none" viewBox="0 0 24 24" stroke="currentColor">
      <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M8 7h12m0 0l-4-4m4 4l-4 4m0 6H4m0 0l4 4m-4-4l4-4" />
    </svg>
  );

  // ── shared header row ──────────────────────────────────────────────────────
  const header = (
    <div className="flex items-center gap-3 mb-4">
      <h2 className="text-xl font-black text-dark-900 dark:text-primary-400 flex-1 truncate min-w-0">
        {t('investments.title')}
      </h2>
      <div className="flex items-center gap-2 flex-shrink-0">
        {mode === 'analysis' && (
          <button
            type="button"
            onClick={() => setShowTransferDialog(true)}
            title={t('investments.transfer.title')}
            className="flex items-center gap-1.5 px-2.5 sm:px-3 py-1.5 rounded-lg border border-light-300 text-dark-500 dark:border-dark-600 dark:text-gray-400 hover:text-dark-900 dark:hover:text-gray-200 text-xs sm:text-sm font-semibold transition-colors duration-150"
          >
            {transferIcon}
            <span className="hidden sm:inline">{t('investments.transfer.title')}</span>
          </button>
        )}
        <div className="flex p-1 rounded-xl bg-light-100/70 dark:bg-black/50 border border-primary-600/20 dark:border-primary-500/20">
          <button type="button" onClick={() => handleModeChange('analysis')} className={mode === 'analysis' ? activeItemClass : inactiveItemClass} title={t('investments.mode.analysis')}>
            {analysisIcon}
            <span className="hidden sm:inline">{t('investments.mode.analysis')}</span>
          </button>
          <button type="button" onClick={() => handleModeChange('config')} className={mode === 'config' ? activeItemClass : inactiveItemClass} title={t('investments.mode.config')}>
            {configIcon}
            <span className="hidden sm:inline">{t('investments.mode.config')}</span>
          </button>
        </div>
      </div>
    </div>
  );

  return (
    <div>
      {header}

      {/* Transfer dialog */}
      {showTransferDialog && (
        <TransferDialog
          onDone={() => { refreshAccounts(); setShowTransferDialog(false); }}
          onClose={() => setShowTransferDialog(false)}
        />
      )}

      {/* ── ANALYSIS MODE ─────────────────────────────────────────────── */}
      {mode === 'analysis' && !selectedAnalysisAccount && !selectedAnalysisLoan && (
        <TabStrip
          value={analysisView}
          onChange={(v) => setAnalysisView(v as AnalysisView)}
          options={analysisViews.map(v => ({ value: v.id, label: v.label }))}
        />
      )}
      {mode === 'analysis' && (
        <div className="mt-6">
          {!selectedAnalysisAccount && !selectedAnalysisLoan && analysisView === 'accounts' && (
            <AccountList
              onSelectAccount={setSelectedAnalysisAccount}
              refreshKey={accountsRefreshKey}
            />
          )}
          {!selectedAnalysisAccount && !selectedAnalysisLoan && analysisView === 'summary' && <PortfolioSummary />}
          {!selectedAnalysisAccount && !selectedAnalysisLoan && analysisView === 'diversification' && <DiversificationView />}
          {!selectedAnalysisAccount && !selectedAnalysisLoan && analysisView === 'profitability' && <ProfitabilityView />}
          {!selectedAnalysisAccount && !selectedAnalysisLoan && analysisView === 'loans' && (
            <LoanList onSelectLoan={setSelectedAnalysisLoan} refreshKey={loansRefreshKey} />
          )}
          {!selectedAnalysisAccount && !selectedAnalysisLoan && analysisView === 'operations' && (
            <OperationsView />
          )}
          {selectedAnalysisAccount && (
            <AccountDetail
              account={selectedAnalysisAccount}
              onBack={() => setSelectedAnalysisAccount(null)}
              onUpdated={refreshAccounts}
            />
          )}
          {selectedAnalysisLoan && (
            <LoanDetail
              loan={selectedAnalysisLoan}
              onBack={() => setSelectedAnalysisLoan(null)}
              onUpdated={refreshLoans}
            />
          )}
        </div>
      )}

      {/* ── CONFIG MODE ───────────────────────────────────────────────── */}
      {mode === 'config' && !selectedConfigAccount && !selectedConfigLoan && (
        <TabStrip
          value={configSection}
          onChange={(v) => {
            setConfigSection(v as ConfigSection);
            setShowNewAccountForm(false);
            setShowNewLoanForm(false);
          }}
          options={configSections.map(s => ({ value: s.id, label: s.label }))}
        />
      )}
      {mode === 'config' && (
        <div className="mt-6">
          {/* Accounts section */}
          {!selectedConfigAccount && !selectedConfigLoan && configSection === 'accounts' && !showNewAccountForm && (
            <AccountList
              isConfigMode
              onSelectAccount={setSelectedConfigAccount}
              onCreateNew={() => setShowNewAccountForm(true)}
              refreshKey={accountsRefreshKey}
            />
          )}
          {!selectedConfigAccount && configSection === 'accounts' && showNewAccountForm && (
            <AccountForm
              onSaved={() => { refreshAccounts(); setShowNewAccountForm(false); }}
              onCancel={() => setShowNewAccountForm(false)}
            />
          )}
          {selectedConfigAccount && (
            <AccountDetail
              isConfigMode
              account={selectedConfigAccount}
              onBack={() => setSelectedConfigAccount(null)}
              onUpdated={refreshAccounts}
            />
          )}

          {/* Loans section */}
          {!selectedConfigAccount && !selectedConfigLoan && configSection === 'loans' && !showNewLoanForm && (
            <LoanList
              isConfigMode
              onSelectLoan={setSelectedConfigLoan}
              onCreateNew={() => setShowNewLoanForm(true)}
              refreshKey={loansRefreshKey}
            />
          )}
          {!selectedConfigLoan && configSection === 'loans' && showNewLoanForm && (
            <LoanForm
              onSaved={() => { refreshLoans(); setShowNewLoanForm(false); }}
              onCancel={() => setShowNewLoanForm(false)}
            />
          )}
          {selectedConfigLoan && (
            <LoanDetail
              isConfigMode
              loan={selectedConfigLoan}
              onBack={() => setSelectedConfigLoan(null)}
              onUpdated={refreshLoans}
            />
          )}
        </div>
      )}
    </div>
  );
}
