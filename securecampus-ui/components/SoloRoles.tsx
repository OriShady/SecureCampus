"use client";

import { useEffect, useState } from "react";

// Muestra el contenido solo a los roles indicados.
// Es una ayuda visual: la API vuelve a validar el rol en cada peticion.
export default function SoloRoles({
    roles,
    children,
}: {
    roles: number[];
    children: (rol: number) => React.ReactNode;
}) {
    const [rol, setRol] = useState<number | null>(null);
    const [verificando, setVerificando] = useState(true);

    useEffect(() => {
        const data = localStorage.getItem("usuario");
        if (data) {
            // eslint-disable-next-line react-hooks/set-state-in-effect
            setRol(JSON.parse(data).rol);
        }
        setVerificando(false);
    }, []);

    if (verificando) return <div className="p-8 text-center">Verificando accesos...</div>;

    if (rol === null || !roles.includes(rol)) {
        return (
            <div className="mx-auto mt-10 max-w-2xl rounded-lg border border-red-200 bg-red-50 p-8 text-center">
                <h2 className="text-2xl font-bold text-red-800">Acceso Denegado</h2>
                <p className="text-red-600">No cuentas con los privilegios necesarios para este modulo.</p>
            </div>
        );
    }

    return <>{children(rol)}</>;
}
