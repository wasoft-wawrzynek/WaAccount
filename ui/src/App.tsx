import { useAuth } from './context/AuthContext';
import { LoginScreen } from './screens/LoginScreen';
import { MainScreen } from './screens/MainScreen';
import { NoAccessScreen } from './screens/NoAccessScreen';
import { Navigate, Route, Routes } from 'react-router-dom';
import type { AppModule } from './modules/helpers';
import { useTranslation } from 'react-i18next';
import { WasoftLogo } from './components/icons/WasoftLogo';

const ALL_MODULES: AppModule[] = ['mortgage', 'investments', 'degiro', 'invoices'];

function App() {
  const { user, loading: authLoading, login, logout, hasRole } = useAuth();
  const { t } = useTranslation();

  if (authLoading) {
    return (
      <div className="min-h-screen bg-gradient-to-br from-light-50 via-light-100 to-white dark:from-black dark:via-dark-900 dark:to-dark-800 transition-colors duration-500 flex items-center justify-center">
        <div className="flex flex-col items-center gap-6">
          <div className="p-2 bg-gradient-to-br from-primary-500/10 to-primary-600/10 dark:from-primary-500/15 dark:to-primary-600/15 rounded-2xl animate-pulse">
            <WasoftLogo />
          </div>
          <span className="relative inline-flex w-10 h-10">
            <span className="absolute inset-0 rounded-full border-2 border-primary-500/30"></span>
            <span className="absolute inset-0 rounded-full border-2 border-transparent border-t-primary-500 border-r-primary-400 animate-spin"></span>
          </span>
          <p className="text-sm font-semibold text-dark-700 dark:text-gray-300 tracking-wide">{t('auth.loading')}</p>
        </div>
      </div>
    );
  }

  // Show login screen if not authenticated, otherwise show routed main screen
  if (!user) {
    return <LoginScreen onLogin={login} />;
  }

  const defaultModule = ALL_MODULES.find((m) => hasRole(m));

  if (!defaultModule) {
    return <NoAccessScreen onLogout={logout} />;
  }

  const guard = (module: AppModule) =>
    hasRole(module) ? <MainScreen /> : <Navigate to={`/${defaultModule}`} replace />;

  return (
    <Routes>
      <Route path="/" element={<Navigate to={`/${defaultModule}`} replace />} />
      <Route path="/invoices" element={guard('invoices')} />
      <Route path="/degiro" element={guard('degiro')} />
      <Route path="/degiro/*" element={<Navigate to="/degiro" replace />} />
      <Route path="/mortgage" element={guard('mortgage')} />
      <Route path="/mortgage/*" element={hasRole('mortgage') ? <MainScreen /> : <Navigate to={`/${defaultModule}`} replace />} />
      <Route path="/investments" element={guard('investments')} />
      <Route path="/investments/*" element={hasRole('investments') ? <MainScreen /> : <Navigate to={`/${defaultModule}`} replace />} />
      <Route path="*" element={<Navigate to={`/${defaultModule}`} replace />} />
    </Routes>
  );
}

export default App;
