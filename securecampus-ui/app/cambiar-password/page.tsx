"use client";

import { useEffect, useState } from "react";
import { useRouter } from "next/navigation";
import CambiarPasswordForm from "../../components/CambiarPasswordForm";
import { api, cerrarSesion } from "../../services/api";

// Cambio obligatorio de la contraseña temporal que genero el administrador.
// Mientras no se cambie, la API solo permite esta accion y cerrar sesion.
export default function CambiarPasswordPage() {
    const router = useRouter();
    const [nombre, setNombre] = useState<string | null>(null);

    useEffect(() => {
        const data = localStorage.getItem("usuario");
        const token = sessionStorage.getItem("token");
        if (!data || !token) {
            cerrarSesion();
            router.push("/");
            return;
        }

        const usuario = JSON.parse(data);
        if (!usuario.debeCambiarPassword) {
            router.push("/dashboard");
            return;
        }

        // eslint-disable-next-line react-hooks/set-state-in-effect
        setNombre(usuario.nombre);
    }, [router]);

    const salir = async () => {
        try {
            await api.post("/auth/logout", {});
        } catch (error) {
            console.error(error);
        }
        cerrarSesion();
        router.push("/");
    };

    return (
        <main className="flex min-h-screen items-center justify-center bg-gradient-to-br from-blue-950 to-blue-900 px-4">
            {nombre === null ? (
                <div className="h-12 w-12 animate-spin rounded-full border-4 border-white border-t-orange-500"></div>
            ) : (
                <div className="w-full max-w-md rounded-2xl bg-white p-8 shadow-2xl">
                    <h2 className="text-2xl font-bold text-blue-900">Cambia tu contrasena</h2>
                    <p className="mb-6 mt-1 text-sm text-gray-600">Hola, {nombre}.</p>
                    <CambiarPasswordForm obligatorio onListo={() => router.push("/dashboard")} />
                    <button
                        onClick={salir}
                        className="mt-4 w-full text-center text-sm font-semibold text-gray-500 hover:text-gray-700"
                    >
                        Cerrar sesion
                    </button>
                </div>
            )}
        </main>
    );
}
