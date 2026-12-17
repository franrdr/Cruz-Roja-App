import { Toaster } from "@/components/ui/toaster"
import { QueryClientProvider } from '@tanstack/react-query'
import { queryClientInstance } from '@/lib/query-client'
import { BrowserRouter as Router, Route, Routes } from 'react-router-dom';
import PageNotFound from './lib/PageNotFound';
import { AuthProvider, useAuth } from '@/lib/AuthContext';
import UserNotRegisteredError from '@/components/UserNotRegisteredError';
import ScrollToTop from './components/ScrollToTop';
import Dashboard from './pages/Dashboard';
import Almacen from './pages/Almacen';
import Vehiculos from './pages/Vehiculos';
import Botiquines from './pages/Botiquines';
import Usuarios from './pages/Usuarios';
import Base from './pages/Base';
import Configuracion from './pages/Configuracion';
import Comunicaciones from './pages/Comunicaciones';
import Servicios from './pages/Servicios';
import Productos from './pages/Productos';
import GestionPreventivo from './pages/GestionPreventivo';
import VistaUnidadPreventivo from './pages/VistaUnidadPreventivo';
import AccesoUnidades from './pages/AccesoUnidades';
import NuevaAtencion from './pages/NuevaAtencion';
import Layout from './Layout';
import LayoutPreventivos from './components/LayoutPreventivos';
import LayoutUnidadPreventivo from './components/LayoutUnidadPreventivo';
// Add page imports here

const AuthenticatedApp = () => {
  const { isLoadingAuth, isLoadingPublicSettings, authError, navigateToLogin } = useAuth();

  // Show loading spinner while checking app public settings or auth
  if (isLoadingPublicSettings || isLoadingAuth) {
    return (
      <div className="fixed inset-0 flex items-center justify-center">
        <div className="w-8 h-8 border-4 border-slate-200 border-t-slate-800 rounded-full animate-spin"></div>
      </div>
    );
  }

  // Handle authentication errors
  if (authError) {
    if (authError.type === 'user_not_registered') {
      return <UserNotRegisteredError />;
    } else if (authError.type === 'auth_required') {
      // Redirect to login automatically
      navigateToLogin();
      return null;
    }
  }

  // Render the main app
  return (
    <Routes>
      <Route element={<Layout />}>
        <Route path="/" element={<Dashboard />} />
        <Route path="/Dashboard" element={<Dashboard />} />
        <Route path="/Almacen" element={<Almacen />} />
        <Route path="/Vehiculos" element={<Vehiculos />} />
        <Route path="/Botiquines" element={<Botiquines />} />
        <Route path="/Usuarios" element={<Usuarios />} />
        <Route path="/Base" element={<Base />} />
        <Route path="/Configuracion" element={<Configuracion />} />
        <Route path="/Comunicaciones" element={<Comunicaciones />} />
        <Route path="/Servicios" element={<Servicios />} />
        <Route path="/Productos" element={<Productos />} />
        {/* Add your page Route elements here */}
        <Route path="*" element={<PageNotFound />} />
      </Route>
      <Route element={<LayoutPreventivos />}>
        <Route path="/GestionPreventivo" element={<GestionPreventivo />} />
      </Route>
      <Route element={<LayoutUnidadPreventivo />}>
        <Route path="/VistaUnidadPreventivo" element={<VistaUnidadPreventivo />} />
      </Route>
      <Route path="/AccesoUnidades" element={<AccesoUnidades />} />
      <Route path="/NuevaAtencion" element={<NuevaAtencion />} />
    </Routes>
  );
};


function App() {

  return (
    <AuthProvider>
      <QueryClientProvider client={queryClientInstance}>
        <Router>
          <ScrollToTop />
          <AuthenticatedApp />
        </Router>
        <Toaster />
      </QueryClientProvider>
    </AuthProvider>
  )
}

export default App
