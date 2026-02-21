import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { ping } from '../api/index';
import { useAuth } from '../context/AuthContext';
import { LanguageSwitcher } from '../components/LanguageSwitcher';
import { ThemeToggle } from '../components/ThemeToggle';
import { WasoftLogo } from '../components/icons/WasoftLogo';
import { InvoicesModule } from '../components/modules/InvoicesModule';
import { DegiroModule } from '../components/modules/DegiroModule';

export function MainScreen() {
  const { t } = useTranslation();
  const { user, logout } = useAuth();
  const [activeModule, setActiveModule] = useState<'invoices' | 'degiro'>('invoices');
  const [pingLoading, setPingLoading] = useState<boolean>(false);
  const [pingStatus, setPingStatus] = useState<'idle' | 'alive' | 'dead'>('idle');

  const handlePing = async () => {
    setPingLoading(true);
    setPingStatus('idle');
    
    try {
      const response = await ping();
      if (response === 'Alive!') {
        setPingStatus('alive');
      } else {
        setPingStatus('dead');
      }
    } catch (err) {
      setPingStatus('dead');
    } finally {
      setPingLoading(false);
    }
  };

  return (
    <div className="min-h-screen bg-gradient-to-br from-light-50 via-light-100 to-white dark:from-black dark:via-dark-900 dark:to-dark-800 transition-colors duration-500">
      <div className="container mx-auto px-4 py-12 max-w-7xl">
        {/* Header */}
        <div className="mb-12">
          <div className="flex flex-col sm:flex-row justify-between items-start sm:items-center gap-6 mb-8">
            <div className="flex items-center gap-4">
              <div className="w-16 h-16 sm:w-20 sm:h-20 flex items-center justify-center">
                <WasoftLogo />
              </div>
              <h1 className="text-5xl sm:text-6xl font-black tracking-tight">
                <span className="bg-gradient-to-r from-dark-700 via-dark-900 to-black dark:from-primary-400 dark:via-primary-500 dark:to-primary-600 bg-clip-text text-transparent drop-shadow-lg">
                  WaAccount
                </span>
              </h1>
            </div>
            
            <div className="flex gap-3">
              {/* User Info */}
              <div className="flex items-center gap-3 px-4 py-2 rounded-xl bg-white/40 dark:bg-dark-800/50 backdrop-blur-sm shadow-lg border border-primary-600/30 dark:border-primary-500/20">
                <span className="text-sm text-gray-700 dark:text-gray-300">
                  {user?.userDetails}
                </span>
                <button
                  onClick={logout}
                  className="text-sm font-medium text-red-600 dark:text-red-400 hover:text-red-700 dark:hover:text-red-300"
                >
                  {t('logout')}
                </button>
              </div>

              {/* Language Switcher */}
              <LanguageSwitcher />
              <ThemeToggle />
            </div>
          </div>
          
          {/* Root Navigation + API Status */}
          <div className="flex flex-col lg:flex-row lg:items-center lg:justify-between gap-4">
            <div className="inline-flex p-1 rounded-xl bg-light-100/70 dark:bg-black/50 border border-primary-600/20 dark:border-primary-500/20 w-fit">
              <button
                type="button"
                onClick={() => setActiveModule('invoices')}
                className={`px-5 py-2.5 rounded-lg text-sm font-bold transition-all duration-200 ${
                  activeModule === 'invoices'
                    ? 'bg-primary-500 text-black shadow-lg shadow-primary-500/30'
                    : 'text-dark-700 dark:text-gray-300 hover:bg-light-200/70 dark:hover:bg-dark-700/60'
                }`}
              >
                {t('moduleInvoices')}
              </button>
              <button
                type="button"
                onClick={() => setActiveModule('degiro')}
                className={`px-5 py-2.5 rounded-lg text-sm font-bold transition-all duration-200 ${
                  activeModule === 'degiro'
                    ? 'bg-primary-500 text-black shadow-lg shadow-primary-500/30'
                    : 'text-dark-700 dark:text-gray-300 hover:bg-light-200/70 dark:hover:bg-dark-700/60'
                }`}
              >
                {t('moduleDegiro')}
              </button>
            </div>

            <div className="flex items-center gap-4">
              <button
                onClick={handlePing}
                disabled={pingLoading}
                className="px-6 py-2.5 rounded-xl bg-white/40 dark:bg-dark-800/50 backdrop-blur-sm shadow-lg border border-primary-600/30 dark:border-primary-500/20 hover:border-primary-600/60 dark:hover:border-primary-500/40 hover:bg-light-200/50 dark:hover:bg-dark-700/50 transition-all duration-300 font-bold text-sm text-light-700 dark:text-gray-300 disabled:opacity-50"
              >
                {pingLoading ? t('checking') : t('checkApiStatus')}
              </button>

              {pingStatus !== 'idle' && (
                <div className={`flex items-center gap-2 px-4 py-2 rounded-xl backdrop-blur-sm ${
                  pingStatus === 'alive'
                    ? 'bg-green-100/60 dark:bg-green-500/10 border-2 border-green-400/50 dark:border-green-500/50'
                    : 'bg-red-100/60 dark:bg-red-500/10 border-2 border-red-400/50 dark:border-red-500/50'
                }`}>
                  <span className={`inline-block w-2 h-2 rounded-full ${
                    pingStatus === 'alive' ? 'bg-green-500 animate-pulse' : 'bg-red-500'
                  }`}></span>
                  <span className={`text-sm font-bold ${
                    pingStatus === 'alive'
                      ? 'text-green-700 dark:text-green-400'
                      : 'text-red-700 dark:text-red-400'
                  }`}>
                    {pingStatus === 'alive' ? t('apiAlive') : t('apiDown')}
                  </span>
                </div>
              )}
            </div>
          </div>
        </div>

        {/* Main Card */}
        <div className="bg-gradient-to-br from-white/80 to-light-50/80 dark:from-dark-800/90 dark:to-dark-900/90 backdrop-blur-xl rounded-3xl shadow-2xl border border-primary-600/20 dark:border-primary-500/20 overflow-hidden transition-all duration-500 hover:border-primary-600/40 dark:hover:border-primary-500/40 hover:shadow-primary-600/10 dark:hover:shadow-primary-500/10">
          <div className="p-8 sm:p-12">
          {activeModule === 'invoices' ? <InvoicesModule /> : <DegiroModule />}
          </div>
        </div>

        {/* Footer */}
        <div className="mt-12 text-center">
          <p className="text-light-600 dark:text-gray-500 font-medium flex items-center justify-center gap-2">
            <span className="inline-block w-2 h-2 bg-primary-500 rounded-full animate-pulse"></span>
            {t('poweredBy')}
          </p>
        </div>
      </div>
    </div>
  );
}
