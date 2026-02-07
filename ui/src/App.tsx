import { useAuth } from './context/AuthContext';
import { LoginScreen } from './screens/LoginScreen';
import { MainScreen } from './screens/MainScreen';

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

  // Show login screen if not authenticated, otherwise show main screen
  return user ? <MainScreen /> : <LoginScreen onLogin={login} />;
}

export default App;
