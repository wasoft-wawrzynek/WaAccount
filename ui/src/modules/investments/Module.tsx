import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { TabStrip } from '../../components/TabStrip';
import { AccountList } from './accounts/AccountList';
import { AccountForm } from './accounts/AccountForm';
import { AccountDetail } from './accounts/AccountDetail';
import { TransferForm } from './transfers/TransferForm';
import { PortfolioSummary } from './summary/PortfolioSummary';
import { DiversificationView } from './summary/DiversificationView';
import { ProfitabilityView } from './summary/ProfitabilityView';
import { LoanList } from './loans/LoanList';
import { LoanDetail } from './loans/LoanDetail';
import { LoanForm } from './loans/LoanForm';
import type { AccountDto, SelfLoanDto } from '../../api/investments/models';

type Mode = 'analysis' | 'config';
type AnalysisView = 'accounts' | 'summary' | 'diversification' | 'profitability' | 'loans';

type AnalysisScreen =
  | { type: 'list'; view: AnalysisView }
  | { type: 'accountDetail'; account: AccountDto }
  | { type: 'loanDetail'; loan: SelfLoanDto }
  | { type: 'transfer' };

type ConfigSection = 'accounts' | 'loans';

type ConfigScreen =
  | { type: 'list'; section: ConfigSection }
  | { type: 'newAccount' }
  | { type: 'accountDetail'; account: AccountDto }
  | { type: 'newLoan' }
  | { type: 'loanDetail'; loan: SelfLoanDto };

export function Module() {
  const { t } = useTranslation();
  const [mode, setMode] = useState<Mode>('analysis');
  const [analysisScreen, setAnalysisScreen] = useState<AnalysisScreen>({ type: 'list', view: 'accounts' });
  const [configScreen, setConfigScreen] = useState<ConfigScreen>({ type: 'list', section: 'accounts' });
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
  ];

  const configSections: { id: ConfigSection; label: string }[] = [
    { id: 'accounts', label: t('investments.nav.accounts') },
    { id: 'loans', label: t('investments.nav.loans') },
  ];

  const handleModeChange = (newMode: Mode) => {
    setMode(newMode);
    if (newMode === 'analysis') setAnalysisScreen({ type: 'list', view: 'accounts' });
    if (newMode === 'config') setConfigScreen({ type: 'list', section: 'accounts' });
  };

  const activeAnalysisView = analysisScreen.type === 'list' ? analysisScreen.view : null;
  const activeConfigSection = configScreen.type === 'list' ? configScreen.section : null;

  const activeItemClass =
    'flex items-center gap-1.5 rounded-lg bg-dark-900 px-3 py-1.5 text-sm font-bold text-white dark:bg-primary-500 dark:text-black';
  const inactiveItemClass =
    'flex items-center gap-1.5 rounded-lg px-3 py-1.5 text-sm font-bold text-dark-700 transition-colors hover:bg-light-200 dark:text-gray-400 dark:hover:bg-dark-700';

  return (
    <div className="space-y-6">
      {/* Mode toggle */}
      <div className="flex items-center justify-between">
        <div className="inline-flex items-center gap-1 rounded-xl bg-light-100 p-1 dark:bg-dark-800">
          <button
            type="button"
            onClick={() => handleModeChange('analysis')}
            className={mode === 'analysis' ? activeItemClass : inactiveItemClass}
          >
            <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M9 19v-6a2 2 0 00-2-2H5a2 2 0 00-2 2v6a2 2 0 002 2h2a2 2 0 002-2zm0 0V9a2 2 0 012-2h2a2 2 0 012 2v10m-6 0a2 2 0 002 2h2a2 2 0 002-2m0 0V5a2 2 0 012-2h2a2 2 0 012 2v14a2 2 0 01-2 2h-2a2 2 0 01-2-2z" />
            </svg>
            <span className="hidden sm:inline">{t('investments.mode.analysis')}</span>
          </button>
          <button
            type="button"
            onClick={() => handleModeChange('config')}
            className={mode === 'config' ? activeItemClass : inactiveItemClass}
          >
            <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M10.325 4.317c.426-1.756 2.924-1.756 3.35 0a1.724 1.724 0 002.573 1.066c1.543-.94 3.31.826 2.37 2.37a1.724 1.724 0 001.065 2.572c1.756.426 1.756 2.924 0 3.35a1.724 1.724 0 00-1.066 2.573c.94 1.543-.826 3.31-2.37 2.37a1.724 1.724 0 00-2.572 1.065c-.426 1.756-2.924 1.756-3.35 0a1.724 1.724 0 00-2.573-1.066c-1.543.94-3.31-.826-2.37-2.37a1.724 1.724 0 00-1.065-2.572c-1.756-.426-1.756-2.924 0-3.35a1.724 1.724 0 001.066-2.573c-.94-1.543.826-3.31 2.37-2.37.996.608 2.296.07 2.572-1.065z" />
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M15 12a3 3 0 11-6 0 3 3 0 016 0z" />
            </svg>
            <span className="hidden sm:inline">{t('investments.mode.config')}</span>
          </button>
        </div>
      </div>

      {/* ─── ANALYSIS MODE ─── */}
      {mode === 'analysis' && (
        <>
          {(analysisScreen.type === 'list' || analysisScreen.type === 'transfer') && (
            <TabStrip
              value={activeAnalysisView ?? 'accounts'}
              onChange={(v) => setAnalysisScreen({ type: 'list', view: v as AnalysisView })}
              options={analysisViews.map(v => ({ value: v.id, label: v.label }))}
            />
          )}

          {analysisScreen.type === 'list' && analysisScreen.view === 'accounts' && (
            <AccountList
              onSelectAccount={(account) => setAnalysisScreen({ type: 'accountDetail', account })}
              onTransfer={() => setAnalysisScreen({ type: 'transfer' })}
              refreshKey={accountsRefreshKey}
            />
          )}

          {analysisScreen.type === 'list' && analysisScreen.view === 'summary' && <PortfolioSummary />}
          {analysisScreen.type === 'list' && analysisScreen.view === 'diversification' && <DiversificationView />}
          {analysisScreen.type === 'list' && analysisScreen.view === 'profitability' && <ProfitabilityView />}

          {analysisScreen.type === 'list' && analysisScreen.view === 'loans' && (
            <LoanList
              onSelectLoan={(loan) => setAnalysisScreen({ type: 'loanDetail', loan })}
              refreshKey={loansRefreshKey}
            />
          )}

          {analysisScreen.type === 'accountDetail' && (
            <AccountDetail
              account={analysisScreen.account}
              onBack={() => setAnalysisScreen({ type: 'list', view: 'accounts' })}
              onUpdated={refreshAccounts}
            />
          )}

          {analysisScreen.type === 'transfer' && (
            <TransferForm
              onDone={() => { refreshAccounts(); setAnalysisScreen({ type: 'list', view: 'accounts' }); }}
              onCancel={() => setAnalysisScreen({ type: 'list', view: 'accounts' })}
            />
          )}

          {analysisScreen.type === 'loanDetail' && (
            <LoanDetail
              loan={analysisScreen.loan}
              onBack={() => setAnalysisScreen({ type: 'list', view: 'loans' })}
              onUpdated={refreshLoans}
            />
          )}
        </>
      )}

      {/* ─── CONFIG MODE ─── */}
      {mode === 'config' && (
        <>
          {configScreen.type === 'list' && (
            <TabStrip
              value={activeConfigSection ?? 'accounts'}
              onChange={(v) => setConfigScreen({ type: 'list', section: v as ConfigSection })}
              options={configSections.map(s => ({ value: s.id, label: s.label }))}
            />
          )}

          {configScreen.type === 'list' && configScreen.section === 'accounts' && (
            <AccountList
              isConfigMode
              onSelectAccount={(account) => setConfigScreen({ type: 'accountDetail', account })}
              onCreateNew={() => setConfigScreen({ type: 'newAccount' })}
              refreshKey={accountsRefreshKey}
            />
          )}

          {configScreen.type === 'list' && configScreen.section === 'loans' && (
            <LoanList
              isConfigMode
              onSelectLoan={(loan) => setConfigScreen({ type: 'loanDetail', loan })}
              onCreateNew={() => setConfigScreen({ type: 'newLoan' })}
              refreshKey={loansRefreshKey}
            />
          )}

          {configScreen.type === 'newAccount' && (
            <AccountForm
              onSaved={() => { refreshAccounts(); setConfigScreen({ type: 'list', section: 'accounts' }); }}
              onCancel={() => setConfigScreen({ type: 'list', section: 'accounts' })}
            />
          )}

          {configScreen.type === 'accountDetail' && (
            <AccountDetail
              isConfigMode
              account={configScreen.account}
              onBack={() => setConfigScreen({ type: 'list', section: 'accounts' })}
              onUpdated={refreshAccounts}
            />
          )}

          {configScreen.type === 'newLoan' && (
            <LoanForm
              onSaved={() => { refreshLoans(); setConfigScreen({ type: 'list', section: 'loans' }); }}
              onCancel={() => setConfigScreen({ type: 'list', section: 'loans' })}
            />
          )}

          {configScreen.type === 'loanDetail' && (
            <LoanDetail
              isConfigMode
              loan={configScreen.loan}
              onBack={() => setConfigScreen({ type: 'list', section: 'loans' })}
              onUpdated={refreshLoans}
            />
          )}
        </>
      )}
    </div>
  );
}
