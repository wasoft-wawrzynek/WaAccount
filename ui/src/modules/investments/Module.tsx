import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { AccountList } from './accounts/AccountList';
import { AccountForm } from './accounts/AccountForm';
import { AccountDetail } from './accounts/AccountDetail';
import { TransferForm } from './transfers/TransferForm';
import { PortfolioSummary } from './summary/PortfolioSummary';
import { DiversificationView } from './summary/DiversificationView';
import { ProfitabilityView } from './summary/ProfitabilityView';
import { LoanList } from './loans/LoanList';
import { LoanDetail } from './loans/LoanDetail';
import type { AccountDto, SelfLoanDto } from '../../api/investments/models';

type MainView = 'accounts' | 'summary' | 'diversification' | 'profitability' | 'loans';

type Screen =
  | { type: 'list'; view: MainView }
  | { type: 'newAccount' }
  | { type: 'accountDetail'; account: AccountDto }
  | { type: 'transfer' }
  | { type: 'loanDetail'; loan: SelfLoanDto };

export function Module() {
  const { t } = useTranslation();
  const [screen, setScreen] = useState<Screen>({ type: 'list', view: 'accounts' });
  const [accountsRefreshKey, setAccountsRefreshKey] = useState(0);
  const [loansRefreshKey, setLoansRefreshKey] = useState(0);

  const views: { id: MainView; label: string }[] = [
    { id: 'accounts', label: t('investments.nav.accounts') },
    { id: 'summary', label: t('investments.nav.summary') },
    { id: 'diversification', label: t('investments.nav.diversification') },
    { id: 'profitability', label: t('investments.nav.profitability') },
    { id: 'loans', label: t('investments.nav.loans') },
  ];

  const activeView = screen.type === 'list' ? screen.view : null;

  const goToList = (view: MainView) => setScreen({ type: 'list', view });

  return (
    <div className="space-y-6">
      {/* Navigation tabs */}
      <div className="flex flex-wrap gap-2">
        {views.map(v => (
          <button
            key={v.id}
            type="button"
            onClick={() => goToList(v.id)}
            className={`rounded-xl px-4 py-2 text-sm font-bold transition-colors ${
              activeView === v.id
                ? 'bg-dark-900 text-white dark:bg-primary-500 dark:text-black'
                : 'border border-light-300 text-dark-700 hover:bg-light-100 dark:border-dark-600 dark:text-gray-300 dark:hover:bg-dark-800'
            }`}
          >
            {v.label}
          </button>
        ))}
      </div>

      {/* Screens */}
      {screen.type === 'list' && screen.view === 'accounts' && (
        <AccountList
          onSelectAccount={(account) => setScreen({ type: 'accountDetail', account })}
          onCreateNew={() => setScreen({ type: 'newAccount' })}
          onTransfer={() => setScreen({ type: 'transfer' })}
          refreshKey={accountsRefreshKey}
        />
      )}

      {screen.type === 'list' && screen.view === 'summary' && <PortfolioSummary />}
      {screen.type === 'list' && screen.view === 'diversification' && <DiversificationView />}
      {screen.type === 'list' && screen.view === 'profitability' && <ProfitabilityView />}

      {screen.type === 'list' && screen.view === 'loans' && (
        <LoanList
          onSelectLoan={(loan) => setScreen({ type: 'loanDetail', loan })}
          refreshKey={loansRefreshKey}
        />
      )}

      {screen.type === 'newAccount' && (
        <div className="max-w-md">
          <AccountForm
            onSaved={() => { setAccountsRefreshKey(k => k + 1); goToList('accounts'); }}
            onCancel={() => goToList('accounts')}
          />
        </div>
      )}

      {screen.type === 'accountDetail' && (
        <AccountDetail
          account={screen.account}
          onBack={() => goToList('accounts')}
          onUpdated={() => setAccountsRefreshKey(k => k + 1)}
        />
      )}

      {screen.type === 'transfer' && (
        <TransferForm
          onDone={() => { setAccountsRefreshKey(k => k + 1); goToList('accounts'); }}
          onCancel={() => goToList('accounts')}
        />
      )}

      {screen.type === 'loanDetail' && (
        <LoanDetail
          loan={screen.loan}
          onBack={() => goToList('loans')}
          onUpdated={() => setLoansRefreshKey(k => k + 1)}
        />
      )}
    </div>
  );
}
