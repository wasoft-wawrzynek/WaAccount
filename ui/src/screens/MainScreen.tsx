import { useTranslation } from 'react-i18next';
import { useLocation } from 'react-router-dom';
import { InvoicesModule } from '../modules/invoices';
import { DegiroModule } from '../modules/degiro';
import { MortgageModule } from '../modules/mortgage';
import { InvestmentsModule } from '../modules/investments';
import { MainTopBar } from '../components/MainTopBar';
import { getActiveModule } from '../modules/helpers';

function ActiveModuleView({ module }: { module: ReturnType<typeof getActiveModule> }) {
  if (module === 'invoices') {
    return <InvoicesModule />;
  }

  if (module === 'mortgage') {
    return <MortgageModule />;
  }

  if (module === 'investments') {
    return <InvestmentsModule />;
  }

  return <DegiroModule />;
}

export function MainScreen() {
  const { t } = useTranslation();
  const location = useLocation();
  const activeModule = getActiveModule(location.pathname);

  return (
    <div className="min-h-screen flex flex-col bg-gradient-to-br from-light-50 via-light-100 to-white dark:from-black dark:via-dark-900 dark:to-dark-800 transition-colors duration-500">
      <div className="flex flex-col flex-1 container mx-auto px-3 sm:px-4 md:px-6 py-4 md:py-6 max-w-screen-2xl">
        <MainTopBar />

        {/* Main Content Area */}
        <div className="flex-1 py-6 md:py-8">
          <ActiveModuleView module={activeModule} />
        </div>

        {/* Footer */}
        <div className="mt-6 text-center">
          <p className="text-light-600 dark:text-gray-500 font-medium flex items-center justify-center gap-2">
            <span className="inline-block w-2 h-2 bg-primary-500 rounded-full animate-pulse"></span>
            {t('app.poweredBy')}
          </p>
        </div>
      </div>
    </div>
  );
}
