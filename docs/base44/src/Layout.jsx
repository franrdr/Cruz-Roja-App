import React from "react";
import { Link, useLocation, Outlet } from "react-router-dom";
import { createPageUrl } from "@/utils";
import { Package, Truck, Briefcase, LayoutDashboard, Menu, User, Users, MapPin, Settings, ChevronDown, FolderKanban, Radio, ClipboardList, Search } from "lucide-react"; // Added MapPin, Settings
import {
  Sidebar,
  SidebarContent,
  SidebarGroup,
  SidebarGroupContent,
  SidebarGroupLabel,
  SidebarMenu,
  SidebarMenuButton,
  SidebarMenuItem,
  SidebarHeader,
  SidebarFooter,
  SidebarProvider,
  SidebarTrigger,
} from "@/components/ui/sidebar";
import { User as UserEntity } from "@/entities/User";
import { Badge } from "@/components/ui/badge";
import NotificacionPopup from "./components/notificaciones/NotificacionPopup";

const navigationItems = [
  { title: "Panel Principal", url: createPageUrl("Dashboard"), icon: LayoutDashboard },
  { title: "Almacén", url: createPageUrl("Almacen"), icon: Package },
  { title: "Vehículos", url: createPageUrl("Vehiculos"), icon: Truck },
  { title: "Botiquines", url: createPageUrl("Botiquines"), icon: Briefcase },
  { title: "Comunicaciones", url: createPageUrl("Comunicaciones"), icon: Radio },
  { title: "Servicios", url: createPageUrl("Servicios"), icon: ClipboardList },
  { title: "Productos", url: createPageUrl("Productos"), icon: Search },
];

const variosItems = [
  { title: "Base", url: createPageUrl("Base"), icon: MapPin },
  { title: "Usuarios", url: createPageUrl("Usuarios"), icon: Users },
  { title: "Configuración", url: createPageUrl("Configuracion"), icon: Settings },
];

const tipoUsuarioLabels = {
  medico: "Médico",
  enfermero: "Enfermero",
  farmaceutico: "Farmacéutico",
  tecnico: "Técnico",
  voluntario: "Voluntario"
};

const nivelPermisoColors = {
  gestor: "bg-red-100 text-red-800 border-red-300",
  autorizado: "bg-blue-100 text-blue-800 border-blue-300",
  basico: "bg-gray-100 text-gray-800 border-gray-300"
};

export default function Layout({ children }) {
  const location = useLocation();
  const [currentUser, setCurrentUser] = React.useState(null);
  const [variosOpen, setVariosOpen] = React.useState(
    variosItems.some(item => location.pathname === item.url)
  );

  React.useEffect(() => {
    loadUser();
  }, []);

  const loadUser = async () => {
    try {
      const user = await UserEntity.me();
      setCurrentUser(user);
    } catch (error) {
      console.error("Error loading user:", error);
    }
  };

  return (
    <SidebarProvider>
      <style>{`
        :root {
          --cruz-roja-red: #DC143C;
          --cruz-roja-dark: #A01028;
          --sidebar-background: #1a1a1a;
          --sidebar-foreground: #ffffff;
        }
      `}</style>
      <div className="min-h-screen flex w-full bg-gradient-to-br from-gray-50 to-gray-100">
        <Sidebar className="border-r border-gray-200 bg-[var(--sidebar-background)]">
          <SidebarHeader className="border-b border-gray-700 p-4">
            <div className="flex items-center gap-3">
              <div className="w-10 h-10 bg-[var(--cruz-roja-red)] rounded-lg flex items-center justify-center shadow-lg">
                <div className="w-6 h-1.5 bg-white"></div>
                <div className="w-1.5 h-6 bg-white absolute"></div>
              </div>
              <div>
                <h2 className="font-bold text-white text-lg">Cruz Roja Noia</h2>
                <p className="text-xs text-gray-400">Socorros y Emergencias</p>
              </div>
            </div>
          </SidebarHeader>
          
          <SidebarContent className="p-2">
            <SidebarGroup>
              <SidebarGroupLabel className="text-xs font-semibold text-gray-400 uppercase tracking-wider px-2 py-2">
                Navegación
              </SidebarGroupLabel>
              <SidebarGroupContent>
                <SidebarMenu>
                  {navigationItems.map((item) => (
                    <SidebarMenuItem key={item.title}>
                      <SidebarMenuButton 
                        asChild 
                        className={`hover:bg-[var(--cruz-roja-red)] hover:text-white transition-all duration-200 rounded-lg mb-1 ${
                          location.pathname === item.url 
                            ? 'bg-[var(--cruz-roja-red)] text-white shadow-lg' 
                            : 'text-gray-300'
                        }`}
                      >
                        <Link to={item.url} className="flex items-center gap-3 px-3 py-2.5">
                          <item.icon className="w-5 h-5" />
                          <span className="font-medium">{item.title}</span>
                        </Link>
                      </SidebarMenuButton>
                    </SidebarMenuItem>
                  ))}

                  {/* Grupo Varios - expandible */}
                  <SidebarMenuItem>
                    <button
                      onClick={() => setVariosOpen(!variosOpen)}
                      className={`w-full flex items-center gap-3 px-3 py-2.5 rounded-lg mb-1 transition-all duration-200 ${
                        variosOpen || variosItems.some(i => location.pathname === i.url)
                          ? 'bg-[var(--cruz-roja-dark)] text-white'
                          : 'text-gray-300 hover:bg-[var(--cruz-roja-red)] hover:text-white'
                      }`}
                    >
                      <FolderKanban className="w-5 h-5" />
                      <span className="font-medium">Varios</span>
                      <ChevronDown className={`w-4 h-4 ml-auto transition-transform ${variosOpen ? 'rotate-180' : ''}`} />
                    </button>
                  </SidebarMenuItem>
                  {variosOpen && (
                    <div className="ml-3 pl-3 border-l border-gray-700 space-y-1">
                      {variosItems.map((item) => (
                        <SidebarMenuItem key={item.title}>
                          <SidebarMenuButton 
                            asChild 
                            className={`hover:bg-[var(--cruz-roja-red)] hover:text-white transition-all duration-200 rounded-lg mb-1 ${
                              location.pathname === item.url 
                                ? 'bg-[var(--cruz-roja-red)] text-white shadow-lg' 
                                : 'text-gray-300'
                            }`}
                          >
                            <Link to={item.url} className="flex items-center gap-3 px-3 py-2.5">
                              <item.icon className="w-5 h-5" />
                              <span className="font-medium">{item.title}</span>
                            </Link>
                          </SidebarMenuButton>
                        </SidebarMenuItem>
                      ))}
                    </div>
                  )}
                </SidebarMenu>
              </SidebarGroupContent>
            </SidebarGroup>
          </SidebarContent>

          <SidebarFooter className="border-t border-gray-700 p-4">
            {currentUser && (
              <div className="space-y-3">
                <div className="flex items-center gap-3">
                  <div className="w-10 h-10 bg-gradient-to-br from-gray-600 to-gray-700 rounded-full flex items-center justify-center shadow-lg">
                    <User className="w-5 h-5 text-white" />
                  </div>
                  <div className="flex-1 min-w-0">
                    <p className="font-semibold text-white text-sm truncate">{currentUser.full_name}</p>
                    <p className="text-xs text-gray-400 truncate">{currentUser.email}</p>
                  </div>
                </div>
                <div className="flex flex-wrap gap-2">
                  {currentUser.tipo_usuario && (
                    <Badge variant="outline" className="text-xs border-gray-600 text-gray-300">
                      {tipoUsuarioLabels[currentUser.tipo_usuario]}
                    </Badge>
                  )}
                  {currentUser.nivel_permiso && (
                    <Badge className={`text-xs border ${nivelPermisoColors[currentUser.nivel_permiso]}`}>
                      {currentUser.nivel_permiso === 'gestor' ? 'Gestor' : 
                       currentUser.nivel_permiso === 'autorizado' ? 'Autorizado' : 'Básico'}
                    </Badge>
                  )}
                </div>
              </div>
            )}
          </SidebarFooter>
        </Sidebar>

        <main className="flex-1 flex flex-col">
          <header className="bg-white border-b border-gray-200 px-6 py-4 lg:hidden shadow-sm">
            <div className="flex items-center gap-4">
              <SidebarTrigger className="hover:bg-gray-100 p-2 rounded-lg transition-colors duration-200">
                <Menu className="w-5 h-5" />
              </SidebarTrigger>
              <div className="flex items-center gap-2">
                <div className="w-8 h-8 bg-[var(--cruz-roja-red)] rounded-lg flex items-center justify-center">
                  <div className="w-5 h-1 bg-white"></div>
                  <div className="w-1 h-5 bg-white absolute"></div>
                </div>
                <h1 className="text-lg font-bold text-gray-900">Cruz Roja Noia</h1>
              </div>
            </div>
          </header>

          <div className="flex-1 overflow-auto">
            <Outlet />
          </div>
        </main>
      </div>
      <NotificacionPopup />
    </SidebarProvider>
  );
}
