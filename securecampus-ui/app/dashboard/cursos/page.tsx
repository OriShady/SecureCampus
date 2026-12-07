"use client";

import CursosManager from "../../../components/CursosManager";
import SoloRoles from "../../../components/SoloRoles";

// Materias: el jefe de carrera las administra; el administrador solo consulta.
export default function CursosPage() {
    return (
        <SoloRoles roles={[2, 3]}>
            {(rol) => (
                <div className="mx-auto max-w-7xl space-y-6">
                    <div className="rounded-lg border border-gray-200 bg-white p-6 shadow-sm">
                        <h2 className="text-xl font-bold text-gray-800">Materias</h2>
                        <p className="mt-2 text-gray-600">
                            {rol === 3
                                ? "Crea las materias (grupos) de tu carrera y asigna al profesor que las imparte."
                                : "Consulta las materias de todas las carreras. Las administra el jefe de cada carrera."}
                        </p>
                    </div>
                    <CursosManager esJefe={rol === 3} />
                </div>
            )}
        </SoloRoles>
    );
}
