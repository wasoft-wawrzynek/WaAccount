import { useEffect, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { useLocation, useNavigate } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';
import { LanguageSwitcher } from './LanguageSwitcher';
import { ThemeToggle } from './ThemeToggle';
import { WasoftLogo } from './icons/WasoftLogo';

export function MainTopBar() {
  const { t } = useTranslation();
  const { user, logout } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const [moduleMenuOpen, setModuleMenuOpen] = useState(false);
  const moduleMenuRef = useRef<HTMLDivElement | null>(null);

  const activeModule: 'invoices' | 'degiro' | 'mortgage' = location.pathname.startsWith('/invoices')
    ? 'invoices'
    : location.pathname.startsWith('/mortgage')
      ? 'mortgage'
      : 'degiro';

  useEffect(() => {
    const onDocumentClick = (event: MouseEvent) => {
      if (!moduleMenuRef.current) {
        return;
      }

      if (!moduleMenuRef.current.contains(event.target as Node)) {
        setModuleMenuOpen(false);
      }
    };

    document.addEventListener('mousedown', onDocumentClick);

    return () => {
      document.removeEventListener('mousedown', onDocumentClick);
    };
  }, []);

  useEffect(() => {
    setModuleMenuOpen(false);
  }, [location.pathname]);

  const moduleLabel = activeModule === 'invoices'
    ? t('app.modules.invoices')
    : activeModule === 'mortgage'
      ? t('app.modules.mortgage')
      : t('app.modules.degiro');

  const handleModuleChange = (module: 'invoices' | 'degiro' | 'mortgage') => {
    if (module === 'invoices') {
      navigate('/invoices');
      return;
    }

    if (module === 'mortgage') {
      navigate('/mortgage');
      return;
    }

    navigate('/degiro');
  };

  return (
    <div className="mb-12">
      <div className="flex flex-col sm:flex-row justify-between items-start sm:items-center gap-6 mb-8">
        <div className="flex items-center gap-4">
          <div className="w-16 h-16 sm:w-20 sm:h-20 flex items-center justify-center">
            <WasoftLogo />
          </div>
          <h1 className="text-3xl sm:text-4xl lg:text-5xl font-black tracking-tight flex items-center gap-2 sm:gap-3 flex-wrap">
            <span className="bg-gradient-to-r from-dark-700 via-dark-900 to-black dark:from-primary-400 dark:via-primary-500 dark:to-primary-600 bg-clip-text text-transparent drop-shadow-lg">
              WaAccount
            </span>
            <span className="text-dark-700 dark:text-primary-400">.</span>
            <div className="relative" ref={moduleMenuRef}>
              <button
                type="button"
                onClick={() => setModuleMenuOpen((currentValue) => !currentValue)}
                className="inline-flex items-center gap-2 text-dark-700 dark:text-primary-400 hover:text-dark-900 dark:hover:text-primary-300 transition-colors"
              >
                <span>{moduleLabel}</span>
                <svg
                  className={`w-5 h-5 transition-transform ${moduleMenuOpen ? 'rotate-180' : ''}`}
                  fill="none"
                  viewBox="0 0 24 24"
                  stroke="currentColor"
                >
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M19 9l-7 7-7-7" />
                </svg>
              </button>

              {moduleMenuOpen && (
                <div className="absolute left-0 top-full mt-2 min-w-52 p-1.5 rounded-xl bg-white/95 dark:bg-dark-800/95 border border-primary-600/30 dark:border-primary-500/30 shadow-xl backdrop-blur-sm z-20">
                  <button
                    type="button"
                    onClick={() => handleModuleChange('invoices')}
                    className={`w-full text-left px-3 py-2.5 rounded-lg text-sm font-bold transition-colors ${
                      activeModule === 'invoices'
                        ? 'bg-primary-500 text-black'
                        : 'text-dark-700 dark:text-gray-300 hover:bg-light-200/70 dark:hover:bg-dark-700/70'
                    }`}
                  >
                    {t('app.modules.invoices')}
                  </button>
                  <button
                    type="button"
                    onClick={() => handleModuleChange('degiro')}
                    className={`w-full text-left px-3 py-2.5 rounded-lg text-sm font-bold transition-colors ${
                      activeModule === 'degiro'
                        ? 'bg-primary-500 text-black'
                        : 'text-dark-700 dark:text-gray-300 hover:bg-light-200/70 dark:hover:bg-dark-700/70'
                    }`}
                  >
                    {t('app.modules.degiro')}
                  </button>
                  <button
                    type="button"
                    onClick={() => handleModuleChange('mortgage')}
                    className={`w-full text-left px-3 py-2.5 rounded-lg text-sm font-bold transition-colors ${
                      activeModule === 'mortgage'
                        ? 'bg-primary-500 text-black'
                        : 'text-dark-700 dark:text-gray-300 hover:bg-light-200/70 dark:hover:bg-dark-700/70'
                    }`}
                  >
                    {t('app.modules.mortgage')}
                  </button>
                </div>
              )}
            </div>
          </h1>
        </div>

        <div className="flex gap-3">
          <div className="flex items-center gap-3 px-4 py-2 rounded-xl bg-white/40 dark:bg-dark-800/50 backdrop-blur-sm shadow-lg border border-primary-600/30 dark:border-primary-500/20">
            <span className="text-sm text-gray-700 dark:text-gray-300">
              {user?.userDetails}
            </span>
            <button
              onClick={logout}
              className="text-sm font-medium text-red-600 dark:text-red-400 hover:text-red-700 dark:hover:text-red-300"
            >
              {t('common.logout')}
            </button>
          </div>

          <LanguageSwitcher />
          <ThemeToggle />
        </div>
      </div>
    </div>
  );
}