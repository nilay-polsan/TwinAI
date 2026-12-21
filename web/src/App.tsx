import { Route, Routes } from 'react-router-dom';
import { Layout } from './components/Layout';
import { AuthProvider } from './lib/auth';
import { BorrowingPage } from './pages/BorrowingPage';
import { ComparisonPage } from './pages/ComparisonPage';
import { LoginPage } from './pages/LoginPage';
import { SimulationPage } from './pages/SimulationPage';

export function App() {
  return (
    <AuthProvider>
      <Routes>
        <Route path="/login" element={<LoginPage />} />
        <Route element={<Layout />}>
          <Route index element={<SimulationPage />} />
          <Route path="borrowing" element={<BorrowingPage />} />
          <Route path="compare" element={<ComparisonPage />} />
        </Route>
        <Route path="*" element={<LoginPage />} />
      </Routes>
    </AuthProvider>
  );
}
