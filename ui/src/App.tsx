import { useAuth } from './context/AuthContext';
import { LoginScreen } from './screens/LoginScreen';
import { MainScreen } from './screens/MainScreen';
import { NoAccessScreen } from './screens/NoAccessScreen';
import { Navigate, Route, Routes } from 'react-router-dom';
import type { AppModule } from './modules/helpers';

const ALL_MODULES: AppModule[] = ['degiro', 'invoices', 'mortgage'];

function App() {
  const { user, loading: authLoading, login, logout, hasRole } = useAuth();

  // Show loading while checking auth
  if (authLoading) {
    return (
      <div className="min-h-screen bg-gray-50 dark:bg-gray-900 flex items-center justify-center">
        <div className="text-gray-600 dark:text-gray-400">Loading...</div>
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
      <Route path="*" element={<Navigate to={`/${defaultModule}`} replace />} />
    </Routes>
  );
}

export default App;
