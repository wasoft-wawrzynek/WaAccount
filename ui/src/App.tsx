import { useState } from 'react';
import { useTranslation } from '../node_modules/react-i18next';
import { processInvoice, ping } from './api/index';
import type { ProcessInvoiceResponse, ApiError } from './api/index';
import { useTheme } from './context/ThemeContext';
import { useAuth } from './context/AuthContext';

function App() {
  const { t, i18n } = useTranslation();
  const { isDark, toggleTheme } = useTheme();
  const { user, loading: authLoading, login, logout } = useAuth();
  const [month, setMonth] = useState<string>('');
  const [year, setYear] = useState<string>('');
  const [loading, setLoading] = useState<boolean>(false);
  const [result, setResult] = useState<ProcessInvoiceResponse | null>(null);
  const [error, setError] = useState<string>('');
  const [pingLoading, setPingLoading] = useState<boolean>(false);
  const [pingStatus, setPingStatus] = useState<'idle' | 'alive' | 'dead'>('idle');

  // Show loading while checking auth
  if (authLoading) {
    return (
      <div className="min-h-screen bg-gray-50 dark:bg-gray-900 flex items-center justify-center">
        <div className="text-gray-600 dark:text-gray-400">Loading...</div>
      </div>
    );
  }

  // Show login page if not authenticated
  if (!user) {
    return (
      <div className="min-h-screen bg-gray-50 dark:bg-gray-900 flex items-center justify-center">
        <div className="bg-white dark:bg-gray-800 p-8 rounded-lg shadow-md">
          <h1 className="text-2xl font-bold mb-4 text-gray-900 dark:text-white">
            WaAccount
          </h1>
          <p className="text-gray-600 dark:text-gray-400 mb-6">
            Please sign in to continue
          </p>
          <button
            onClick={login}
            className="w-full bg-blue-500 hover:bg-blue-600 text-white font-medium py-2 px-4 rounded"
          >
            Sign In with GitHub
          </button>
        </div>
      </div>
    );
  }

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setLoading(true);
    setError('');
    setResult(null);

    try {
      const data = await processInvoice({
        month: parseInt(month),
        year: parseInt(year),
      });

      setResult(data);
    } catch (err) {
      const apiError = err as ApiError;
      setError(apiError.message || t('error'));
    } finally {
      setLoading(false);
    }
  };

  const changeLanguage = (lng: string) => {
    i18n.changeLanguage(lng);
  };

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
      <div className="container mx-auto px-4 py-12 max-w-5xl">
        {/* Header */}
        <div className="mb-12">
          <div className="flex flex-col sm:flex-row justify-between items-start sm:items-center gap-6 mb-8">
            <h1 className="text-5xl sm:text-6xl font-black tracking-tight">
              <span className="bg-gradient-to-r from-dark-700 via-dark-900 to-black dark:from-primary-400 dark:via-primary-500 dark:to-primary-600 bg-clip-text text-transparent drop-shadow-lg">
                {t('title')}
              </span>
            </h1>
            
            <div className="flex gap-3">
              {/* User Info */}
              <div className="flex items-center gap-3 px-4 py-2 rounded-xl bg-white/40 dark:bg-dark-800/50 backdrop-blur-sm shadow-lg border border-primary-600/30 dark:border-primary-500/20">
                <span className="text-sm text-gray-700 dark:text-gray-300">
                  {user.userDetails}
                </span>
                <button
                  onClick={logout}
                  className="text-sm font-medium text-red-600 dark:text-red-400 hover:text-red-700 dark:hover:text-red-300"
                >
                  Logout
                </button>
              </div>

              {/* Language Switcher */}
              <div className="flex rounded-xl bg-white/40 dark:bg-dark-800/50 backdrop-blur-sm shadow-lg border border-primary-600/30 dark:border-primary-500/20 overflow-hidden">
                <button
                  onClick={() => changeLanguage('en')}
                  className={`px-5 py-2.5 text-sm font-bold transition-all duration-300 ${
                    i18n.language === 'en'
                      ? 'bg-primary-500 text-black shadow-lg shadow-primary-500/50'
                      : 'text-light-700 dark:text-gray-300 hover:bg-light-200/50 dark:hover:bg-dark-700/50'
                  }`}
                >
                  EN
                </button>
                <button
                  onClick={() => changeLanguage('pl')}
                  className={`px-5 py-2.5 text-sm font-bold transition-all duration-300 ${
                    i18n.language === 'pl'
                      ? 'bg-primary-500 text-black shadow-lg shadow-primary-500/50'
                      : 'text-light-700 dark:text-gray-300 hover:bg-light-200/50 dark:hover:bg-dark-700/50'
                  }`}
                >
                  PL
                </button>
              </div>

              {/* Theme Toggle */}
              <button
                onClick={toggleTheme}
                className="p-2.5 rounded-xl bg-white/40 dark:bg-dark-800/50 backdrop-blur-sm shadow-lg border border-primary-600/30 dark:border-primary-500/20 hover:border-primary-600/60 dark:hover:border-primary-500/40 hover:bg-light-200/50 dark:hover:bg-dark-700/50 transition-all duration-300 group"
                aria-label="Toggle theme"
              >
                {isDark ? (
                  <svg className="w-6 h-6 text-primary-500 group-hover:text-primary-400 transition-colors" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                    <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 3v1m0 16v1m9-9h-1M4 12H3m15.364 6.364l-.707-.707M6.343 6.343l-.707-.707m12.728 0l-.707.707M6.343 17.657l-.707.707M16 12a4 4 0 11-8 0 4 4 0 018 0z" />
                  </svg>
                ) : (
                  <svg className="w-6 h-6 text-dark-700 group-hover:text-dark-900 transition-colors" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                    <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M20.354 15.354A9 9 0 018.646 3.646 9.003 9.003 0 0012 21a9.003 9.003 0 008.354-5.646z" />
                  </svg>
                )}
              </button>
            </div>
          </div>
          
          {/* Ping Status */}
          <div className="flex items-center gap-4">
            <button
              onClick={handlePing}
              disabled={pingLoading}
              className="px-6 py-2.5 rounded-xl bg-white/40 dark:bg-dark-800/50 backdrop-blur-sm shadow-lg border border-primary-600/30 dark:border-primary-500/20 hover:border-primary-600/60 dark:hover:border-primary-500/40 hover:bg-light-200/50 dark:hover:bg-dark-700/50 transition-all duration-300 font-bold text-sm text-light-700 dark:text-gray-300 disabled:opacity-50"
            >
              {pingLoading ? 'Checking...' : 'Check API Status'}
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
                  {pingStatus === 'alive' ? 'API is Alive!' : 'API is Down'}
                </span>
              </div>
            )}
          </div>
        </div>

        {/* Main Card */}
        <div className="bg-gradient-to-br from-white/80 to-light-50/80 dark:from-dark-800/90 dark:to-dark-900/90 backdrop-blur-xl rounded-3xl shadow-2xl border border-primary-600/20 dark:border-primary-500/20 overflow-hidden transition-all duration-500 hover:border-primary-600/40 dark:hover:border-primary-500/40 hover:shadow-primary-600/10 dark:hover:shadow-primary-500/10">
          <div className="p-8 sm:p-12">
            <form onSubmit={handleSubmit} className="space-y-8">
              <div className="grid grid-cols-1 sm:grid-cols-2 gap-6">
                {/* Month Input */}
                <div className="space-y-2">
                  <label htmlFor="month" className="block text-sm font-bold text-dark-900 dark:text-primary-500 uppercase tracking-wide">
                    {t('monthLabel')}
                  </label>
                  <input
                    id="month"
                    type="number"
                    min="1"
                    max="12"
                    value={month}
                    onChange={(e) => setMonth(e.target.value)}
                    placeholder={t('monthPlaceholder')}
                    required
                    className="w-full px-6 py-4 bg-light-100/50 dark:bg-black/40 border-2 border-light-300 dark:border-dark-600 rounded-xl focus:ring-4 focus:ring-primary-600/30 dark:focus:ring-primary-500/50 focus:border-primary-600 dark:focus:border-primary-500 text-dark-900 dark:text-white placeholder-light-500 dark:placeholder-gray-500 transition-all duration-300 font-medium text-lg hover:border-light-400 dark:hover:border-dark-500"
                  />
                </div>

                {/* Year Input */}
                <div className="space-y-2">
                  <label htmlFor="year" className="block text-sm font-bold text-dark-900 dark:text-primary-500 uppercase tracking-wide">
                    {t('yearLabel')}
                  </label>
                  <input
                    id="year"
                    type="number"
                    min="2000"
                    max="2100"
                    value={year}
                    onChange={(e) => setYear(e.target.value)}
                    placeholder={t('yearPlaceholder')}
                    required
                    className="w-full px-6 py-4 bg-light-100/50 dark:bg-black/40 border-2 border-light-300 dark:border-dark-600 rounded-xl focus:ring-4 focus:ring-primary-600/30 dark:focus:ring-primary-500/50 focus:border-primary-600 dark:focus:border-primary-500 text-dark-900 dark:text-white placeholder-light-500 dark:placeholder-gray-500 transition-all duration-300 font-medium text-lg hover:border-light-400 dark:hover:border-dark-500"
                  />
                </div>
              </div>

              {/* Submit Button */}
              <button
                type="submit"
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
                    <span className="relative">{t('processing')}</span>
                  </>
                ) : (
                  <>
                    <svg className="w-6 h-6 relative group-hover:rotate-12 transition-transform" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                      <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M13 10V3L4 14h7v7l9-11h-7z" />
                    </svg>
                    <span className="relative">{t('processButton')}</span>
                  </>
                )}
              </button>
            </form>

            {/* Error Message */}
            {error && (
              <div className="mt-8 p-6 bg-red-100/60 dark:bg-red-500/10 border-2 border-red-400/50 dark:border-red-500/50 backdrop-blur-sm rounded-2xl animate-in fade-in slide-in-from-top-4 duration-500">
                <div className="flex items-start gap-4">
                  <svg className="w-6 h-6 text-red-600 dark:text-red-400 flex-shrink-0 mt-0.5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                    <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 8v4m0 4h.01M21 12a9 9 0 11-18 0 9 9 0 0118 0z" />
                  </svg>
                  <p className="text-red-700 dark:text-red-300 font-semibold">{error}</p>
                </div>
              </div>
            )}

            {/* Result */}
            {result && (
              <div className="mt-8 space-y-4 animate-in fade-in slide-in-from-bottom-4 duration-500">
                <div className="flex items-center gap-3">
                  <div className="p-2 bg-primary-600/20 dark:bg-primary-500/20 rounded-lg">
                    <svg className="w-6 h-6 text-primary-600 dark:text-primary-400" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                      <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M9 12l2 2 4-4m6 2a9 9 0 11-18 0 9 9 0 0118 0z" />
                    </svg>
                  </div>
                  <h2 className="text-2xl font-black text-dark-900 dark:text-primary-400">{t('resultTitle')}</h2>
                </div>
                <div className="bg-light-100/50 dark:bg-black/60 border-2 border-primary-600/30 dark:border-primary-500/30 backdrop-blur-sm rounded-2xl p-6 overflow-x-auto">
                  <pre className="text-sm text-dark-700 dark:text-primary-300/90 font-mono leading-relaxed">
                    {JSON.stringify(result, null, 2)}
                  </pre>
                </div>
              </div>
            )}
          </div>
        </div>

        {/* Footer */}
        <div className="mt-12 text-center">
          <p className="text-light-600 dark:text-gray-500 font-medium flex items-center justify-center gap-2">
            <span className="inline-block w-2 h-2 bg-primary-500 rounded-full animate-pulse"></span>
            Powered by Azure Functions
          </p>
        </div>
      </div>
    </div>
  );
}

export default App;
