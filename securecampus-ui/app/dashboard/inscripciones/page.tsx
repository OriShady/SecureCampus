"use client";

import InscripcionesManager from "../../../components/InscripcionesManager";
import SoloRoles from "../../../components/SoloRoles";

// Inscripcion de alumnos a materias: el jefe de carrera inscribe; el administrador consulta.
export default function InscripcionesPage() {
    return (
        <SoloRoles roles={[2, 3]}>
            {(rol) => (
                <div className="mx-auto max-w-7xl space-y-6">
                    <div className="rounded-lg border border-gray-200 bg-white p-6 shadow-sm">
                        <h2 className="text-xl font-bold text-gray-800">Inscripciones</h2>
                        <p className="mt-2 text-gray-600">
                            {rol === 3
                                ? "Inscribe a los alumnos de tu carrera en tus materias usando su numero de control."
                                : "Consulta los alumnos inscritos en cada materia. Las inscripciones las realiza el jefe de cada carrera."}
                        </p>
                    </div>
                    <InscripcionesManager esJefe={rol === 3} />
                </div>
            )}
        </SoloRoles>
    );
}
