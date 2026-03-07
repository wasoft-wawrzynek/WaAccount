import { useTranslation } from 'react-i18next';
import { useLocation } from 'react-router-dom';
import { InvoicesModule } from '../modules/invoices/InvoicesModule';
import { DegiroModule } from '../modules/degiro';
import { MortgageModule } from '../modules/mortgage';
import { MainTopBar } from '../components/MainTopBar';

export function MainScreen() {
  const { t } = useTranslation();
  const location = useLocation();

  const activeModule: 'invoices' | 'degiro' | 'mortgage' = location.pathname.startsWith('/invoices')
    ? 'invoices'
    : location.pathname.startsWith('/mortgage')
      ? 'mortgage'
      : 'degiro';

  return (
    <div className="min-h-screen bg-gradient-to-br from-light-50 via-light-100 to-white dark:from-black dark:via-dark-900 dark:to-dark-800 transition-colors duration-500">
      <div className="container mx-auto px-4 py-12 max-w-7xl">
        <MainTopBar />

        {/* Main Card */}
        <div className="bg-gradient-to-br from-white/80 to-light-50/80 dark:from-dark-800/90 dark:to-dark-900/90 backdrop-blur-xl rounded-3xl shadow-2xl border border-primary-600/20 dark:border-primary-500/20 overflow-hidden transition-all duration-500 hover:border-primary-600/40 dark:hover:border-primary-500/40 hover:shadow-primary-600/10 dark:hover:shadow-primary-500/10">
          <div className="p-8 sm:p-12">
          {activeModule === 'invoices' ? <InvoicesModule /> : activeModule === 'mortgage' ? <MortgageModule /> : <DegiroModule />}
          </div>
        </div>

        {/* Footer */}
        <div className="mt-12 text-center">
          <p className="text-light-600 dark:text-gray-500 font-medium flex items-center justify-center gap-2">
            <span className="inline-block w-2 h-2 bg-primary-500 rounded-full animate-pulse"></span>
            {t('app.poweredBy')}
          </p>
        </div>
      </div>
    </div>
  );
}
