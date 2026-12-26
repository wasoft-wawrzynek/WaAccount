import { useTranslation } from 'react-i18next';
import { LanguageSwitcher } from '../components/LanguageSwitcher';
import { ThemeToggle } from '../components/ThemeToggle';
import { WasoftLogo } from '../components/icons/WasoftLogo';

interface NoAccessScreenProps {
  onLogout: () => void;
}

export function NoAccessScreen({ onLogout }: NoAccessScreenProps) {
  const { t } = useTranslation();

  return (
    <div className="min-h-screen bg-gradient-to-br from-light-50 via-light-100 to-white dark:from-black dark:via-dark-900 dark:to-dark-800 transition-colors duration-500 flex items-center justify-center">
      <div className="container mx-auto px-4 py-6 sm:py-12 max-w-5xl">
        {/* Header Controls */}
        <div className="fixed top-0 right-0 m-3 sm:m-4 flex gap-2 sm:gap-3 z-50">
          <LanguageSwitcher />
          <ThemeToggle />
        </div>

        {/* Card */}
        <div className="flex items-center justify-center min-h-screen">
          <div className="w-full max-w-md">
            <div className="bg-gradient-to-br from-white/80 to-light-50/80 dark:from-dark-800/90 dark:to-dark-900/90 backdrop-blur-xl rounded-3xl shadow-2xl border border-primary-600/20 dark:border-primary-500/20 overflow-hidden transition-all duration-500 p-6 sm:p-10 md:p-12">
              {/* Logo */}
              <div className="text-center mb-8">
                <div className="flex justify-center mb-6">
                  <div className="p-2 bg-gradient-to-br from-primary-500/10 to-primary-600/10 dark:from-primary-500/15 dark:to-primary-600/15 rounded-2xl">
                    <WasoftLogo />
                  </div>
                </div>
                <h1 className="text-4xl sm:text-5xl font-black tracking-tight mb-3">
                  <span className="bg-gradient-to-r from-dark-700 via-dark-900 to-black dark:from-primary-400 dark:via-primary-500 dark:to-primary-600 bg-clip-text text-transparent drop-shadow-lg">
                    WaAccount
                  </span>
                </h1>
              </div>

              {/* Warning Icon */}
              <div className="flex justify-center mb-6">
                <div className="w-16 h-16 rounded-full bg-amber-100 dark:bg-amber-900/30 flex items-center justify-center">
                  <svg className="w-8 h-8 text-amber-500 dark:text-amber-400" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}>
                    <path strokeLinecap="round" strokeLinejoin="round" d="M12 9v3.75m-9.303 3.376c-.866 1.5.217 3.374 1.948 3.374h14.71c1.73 0 2.813-1.874 1.948-3.374L13.949 3.378c-.866-1.5-3.032-1.5-3.898 0L2.697 16.126ZM12 15.75h.007v.008H12v-.008Z" />
                  </svg>
                </div>
              </div>

              {/* Message */}
              <div className="text-center mb-8 space-y-3">
                <h2 className="text-xl font-bold text-gray-800 dark:text-gray-100">
                  {t('auth.noAccess.title')}
                </h2>
                <p className="text-gray-600 dark:text-gray-400 text-sm leading-relaxed">
                  {t('auth.noAccess.description')}
                </p>
                <p className="text-gray-500 dark:text-gray-500 text-sm leading-relaxed">
                  {t('auth.noAccess.contactAdmin')}
                </p>
              </div>

              {/* Logout Button */}
              <button
                onClick={onLogout}
                className="w-full relative group overflow-hidden bg-gradient-to-r from-primary-500 via-primary-400 to-primary-500 hover:from-primary-400 hover:via-primary-500 hover:to-primary-400 text-black font-black py-5 px-8 rounded-xl shadow-2xl shadow-primary-500/30 hover:shadow-primary-500/50 transform hover:scale-[1.02] active:scale-[0.98] transition-all duration-300 flex items-center justify-center gap-3 text-lg"
              >
                <span className="absolute inset-0 bg-gradient-to-r from-transparent via-white/20 to-transparent translate-x-[-200%] group-hover:translate-x-[200%] transition-transform duration-1000"></span>
                <svg className="w-5 h-5 relative" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2.5}>
                  <path strokeLinecap="round" strokeLinejoin="round" d="M8.25 9V5.25A2.25 2.25 0 0 1 10.5 3h6a2.25 2.25 0 0 1 2.25 2.25v13.5A2.25 2.25 0 0 1 16.5 21h-6a2.25 2.25 0 0 1-2.25-2.25V15m-3 0-3-3m0 0 3-3m-3 3H15" />
                </svg>
                <span className="relative">{t('auth.noAccess.logout')}</span>
              </button>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}
