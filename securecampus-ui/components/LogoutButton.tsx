"use client";

import { useRouter } from "next/navigation";
import { cerrarSesion } from "../services/api";

// Define el componente funcional para el cierre de sesion.
export default function LogoutButton() {
    // Inicializa el controlador de rutas.
    const router = useRouter();

    // Elimina los datos de sesion (usuario y token) y redirige a la ruta principal.
    const handleLogout = () => {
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