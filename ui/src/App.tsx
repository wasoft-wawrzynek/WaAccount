import { useAuth } from './context/AuthContext';
import { LoginScreen } from './screens/LoginScreen';
import { MainScreen } from './screens/MainScreen';
import { Navigate, Route, Routes } from 'react-router-dom';

function App() {
  const { user, loading: authLoading, login } = useAuth();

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

  return (
    <Routes>
      <Route path="/" element={<Navigate to="/degiro" replace />} />
      <Route path="/invoices" element={<MainScreen />} />
      <Route path="/degiro" element={<MainScreen />} />
      <Route path="/degiro/*" element={<Navigate to="/degiro" replace />} />
      <Route path="/mortgage" element={<MainScreen />} />
      <Route path="/mortgage/*" element={<Navigate to="/mortgage" replace />} />
      <Route path="*" element={<Navigate to="/degiro" replace />} />
    </Routes>
  );
}

export default App;
