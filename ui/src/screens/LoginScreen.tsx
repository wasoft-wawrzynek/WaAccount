import { useTranslation } from '../../node_modules/react-i18next';
import { LanguageSwitcher } from '../components/LanguageSwitcher';
import { ThemeToggle } from '../components/ThemeToggle';
import { GithubLogo } from '../components/icons/GithubLogo';
import { GoogleLogo } from '../components/icons/GoogleLogo';

interface LoginScreenProps {
  onLogin: (provider: 'github' | 'google') => void;
  loading?: boolean;
}

export function LoginScreen({ onLogin, loading = false }: LoginScreenProps) {
  const { t } = useTranslation();

  return (
    <div className="min-h-screen bg-gradient-to-br from-light-50 via-light-100 to-white dark:from-black dark:via-dark-900 dark:to-dark-800 transition-colors duration-500 flex items-center justify-center">
      <div className="container mx-auto px-4 py-12 max-w-5xl">
        {/* Header Controls */}
        <div className="fixed top-0 right-0 m-4 flex gap-3 z-50">
          {/* Language Switcher */}
          <LanguageSwitcher />
          <ThemeToggle />
        </div>

        {/* Login Card */}
        <div className="flex items-center justify-center min-h-screen">
          <div className="w-full max-w-md">
            <div className="bg-gradient-to-br from-white/80 to-light-50/80 dark:from-dark-800/90 dark:to-dark-900/90 backdrop-blur-xl rounded-3xl shadow-2xl border border-primary-600/20 dark:border-primary-500/20 overflow-hidden transition-all duration-500 p-8 sm:p-12">
              {/* Logo and Title */}
              <div className="text-center mb-8">
                <div className="flex justify-center mb-6">
                  <div className="p-4 bg-gradient-to-br from-primary-500/20 to-primary-600/20 dark:from-primary-500/30 dark:to-primary-600/30 rounded-2xl">
                    <svg className="w-10 h-10 text-primary-600 dark:text-primary-400" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                      <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M13 10V3L4 14h7v7l9-11h-7z" />
                    </svg>
                  </div>
                </div>
                <h1 className="text-4xl sm:text-5xl font-black tracking-tight mb-3">
                  <span className="bg-gradient-to-r from-dark-700 via-dark-900 to-black dark:from-primary-400 dark:via-primary-500 dark:to-primary-600 bg-clip-text text-transparent drop-shadow-lg">
                    {t('title')}
                  </span>
                </h1>
                <p className="text-gray-600 dark:text-gray-400 font-medium">
                  {t('loginSubtitle')}
                </p>
              </div>

              {/* Divider */}
              <div className="relative mb-8">
                <div className="absolute inset-0 flex items-center">
                  <div className="w-full border-t-2 border-light-300 dark:border-dark-600"></div>
                </div>
              </div>

              {/* Sign In Buttons */}
              <div className="space-y-3">
                {/* GitHub Button */}
                <button
                  onClick={() => onLogin('github')}
                  disabled={loading}
                  className="w-full relative group overflow-hidden bg-gradient-to-r from-primary-500 via-primary-400 to-primary-500 hover:from-primary-400 hover:via-primary-500 hover:to-primary-400 text-black font-black py-5 px-8 rounded-xl shadow-2xl shadow-primary-500/30 hover:shadow-primary-500/50 transform hover:scale-[1.02] active:scale-[0.98] transition-all duration-300 disabled:opacity-50 disabled:cursor-not-allowed disabled:transform-none flex items-center justify-center gap-3 text-lg"
                >
                  <span className="absolute inset-0 bg-gradient-to-r from-transparent via-white/20 to-transparent translate-x-[-200%] group-hover:translate-x-[200%] transition-transform duration-1000"></span>
                  {loading ? (
                    <>
                      <svg className="animate-spin h-6 w-6" xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24">
                        <circle className="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" strokeWidth="4"></circle>
                        <path className="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4zm2 5.291A7.962 7.962 0 014 12H0c0 3.042 1.135 5.824 3 7.938l3-2.647z"></path>
                      </svg>
                      <span className="relative">{t('signingIn')}</span>
                    </>
                  ) : (
                    <>
                      <GithubLogo />
                      <span className="relative">{t('signInWithGithub')}</span>
                    </>
                  )}
                </button>

                {/* Google Button */}
                <button
                  onClick={() => onLogin('google')}
                  disabled={loading}
                  className="w-full relative group overflow-hidden bg-white dark:bg-gray-100 hover:bg-gray-50 dark:hover:bg-gray-200 text-black font-black py-5 px-8 rounded-xl shadow-2xl shadow-gray-300/30 dark:shadow-gray-700/30 hover:shadow-gray-300/50 dark:hover:shadow-gray-700/50 transform hover:scale-[1.02] active:scale-[0.98] transition-all duration-300 disabled:opacity-50 disabled:cursor-not-allowed disabled:transform-none flex items-center justify-center gap-3 text-lg border-2 border-gray-200 dark:border-gray-300"
                >
                  <span className="absolute inset-0 bg-gradient-to-r from-transparent via-white/20 to-transparent translate-x-[-200%] group-hover:translate-x-[200%] transition-transform duration-1000"></span>
                  {loading ? (
                    <>
                      <svg className="animate-spin h-6 w-6" xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24">
                        <circle className="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" strokeWidth="4"></circle>
                        <path className="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4zm2 5.291A7.962 7.962 0 014 12H0c0 3.042 1.135 5.824 3 7.938l3-2.647z"></path>
                      </svg>
                      <span className="relative">{t('signingIn')}</span>
                    </>
                  ) : (
                    <>
                      <GoogleLogo />
                      <span className="relative">{t('signInWithGoogle')}</span>
                    </>
                  )}
                </button>
              </div>

              {/* Footer Text */}
              <div className="mt-8 text-center">
                <p className="text-sm text-light-600 dark:text-gray-500">
                  {t('loginFooter')}
                </p>
              </div>
            </div>

            {/* Bottom Status */}
            <div className="mt-8 text-center">
              <p className="text-light-600 dark:text-gray-500 font-medium flex items-center justify-center gap-2">
                <span className="inline-block w-2 h-2 bg-primary-500 rounded-full animate-pulse"></span>
                {t('poweredBy')}
              </p>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}
