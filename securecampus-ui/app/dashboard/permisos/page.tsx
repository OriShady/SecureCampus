"use client";

import SoloRoles from "../../../components/SoloRoles";
import MatrizPermisos from "../../../components/MatrizPermisos";

// Matriz de roles y permisos (solo consulta, administrador).
export default function PermisosPage() {
    return (
        <SoloRoles roles={[2]}>
            {() => (
                <div className="max-w-7xl mx-auto space-y-6">
                    <div className="bg-white p-6 rounded-lg shadow-sm border border-gray-200">
                        <h2 className="text-xl font-bold text-gray-800">Roles y Permisos</h2>
                        <p className="text-gray-600 mt-2">
                            Lo que puede hacer cada rol del sistema y con que alcance. Los roles son fijos y la API
                            valida cada permiso en cada peticion.
                        </p>
                    </div>
                    <MatrizPermisos />
                </div>
            )}
        </SoloRoles>
    );
}
