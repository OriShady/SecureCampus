"use client";

import { useRouter } from "next/navigation";
import { api, cerrarSesion } from "../services/api";

// Define el componente funcional para el cierre de sesion.
export default function LogoutButton() {
    // Inicializa el controlador de rutas.
    const router = useRouter();

    // Registra el cierre en la bitacora, elimina los datos de sesion
    // (usuario y token) y redirige a la ruta principal.
    const handleLogout = async () => {
        try {
            await api.post("/auth/logout", {});
        } catch (error) {
            // Si el backend no responde, la sesion se cierra de todos modos.
            console.error(error);
        }
        cerrarSesion();
        router.push("/");
    };

    return (
        <button 
            onClick={handleLogout}
            className="text-blue-100 font-bold hover:text-white transition-colors text-sm tracking-wide uppercase"
        >
            Cerrar Sesion
        </button>
    );
}