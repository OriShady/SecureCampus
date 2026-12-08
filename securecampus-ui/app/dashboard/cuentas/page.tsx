"use client";

import SoloRoles from "../../../components/SoloRoles";
import CuentasAdmin from "../../../components/CuentasAdmin";

// Recuperacion de acceso y estado de las cuentas (solo administrador).
export default function CuentasPage() {
    return (
        <SoloRoles roles={[2]}>
            {() => (
                <div className="max-w-7xl mx-auto space-y-6">
                    <div className="bg-white p-6 rounded-lg shadow-sm border border-gray-200">
                        <h2 className="text-xl font-bold text-gray-800">Cuentas y Recuperacion de Acceso</h2>
                        <p className="text-gray-600 mt-2">
                            Atiende las solicitudes de recuperacion y administra el estado de cada cuenta.
                        </p>
                    </div>
                    <CuentasAdmin />
                </div>
            )}
        </SoloRoles>
    );
}
