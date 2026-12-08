"use client";

import { Fragment, useEffect, useState } from "react";
import { api } from "../services/api";

// Permiso tal como lo devuelve GET /permisos: el alcance de cada rol (null = sin acceso).
interface Permiso {
    modulo: string;
    accion: string;
    estudiante: string | null;
    profesor: string | null;
    jefeCarrera: string | null;
    administrador: string | null;
    condicionada: boolean;
}

const COLUMNAS: { clave: keyof Pick<Permiso, "estudiante" | "profesor" | "jefeCarrera" | "administrador">; titulo: string }[] = [
    { clave: "estudiante", titulo: "Estudiante" },
    { clave: "profesor", titulo: "Profesor" },
    { clave: "jefeCarrera", titulo: "Jefe de Carrera" },
    { clave: "administrador", titulo: "Administrador" },
];

// Matriz de solo consulta con lo que puede hacer cada rol.
// Los roles son fijos; la API valida cada permiso en cada peticion.
export default function MatrizPermisos() {
    const [permisos, setPermisos] = useState<Permiso[]>([]);
    const [cargando, setCargando] = useState(true);
    const [error, setError] = useState("");

    useEffect(() => {
        const cargar = async () => {
            try {
                setPermisos(await api.get("/permisos"));
            } catch (err) {
                setError(err instanceof Error ? err.message : "No se pudo cargar la matriz de permisos.");
            } finally {
                setCargando(false);
            }
        };
        cargar();
    }, []);

    if (cargando) {
        return (
            <div className="flex min-h-[300px] items-center justify-center">
                <div className="h-12 w-12 animate-spin rounded-full border-4 border-blue-900 border-t-orange-500"></div>
            </div>
        );
    }

    if (error) {
        return <div className="rounded border-l-4 border-red-500 bg-red-50 p-4 text-sm text-red-700">{error}</div>;
    }

    const modulos = [...new Set(permisos.map((p) => p.modulo))];

    return (
        <div className="space-y-4 rounded-lg border border-gray-200 bg-white p-6 shadow-sm">
            <div className="flex flex-wrap items-center gap-4 text-xs text-gray-600">
                <span className="flex items-center gap-1">
                    <span className="rounded-full bg-green-100 px-2 py-0.5 font-bold text-green-800">Alcance</span>
                    permitido, con su alcance
                </span>
                <span className="flex items-center gap-1">
                    <span className="font-bold text-gray-300">—</span>
                    sin acceso
                </span>
                <span className="flex items-center gap-1">
                    <span className="rounded bg-orange-100 px-2 py-0.5 font-bold text-orange-800">Condicionada</span>
                    exige contrasena del administrador y motivo
                </span>
            </div>

            <div className="overflow-x-auto">
                <table className="w-full border-collapse text-left text-sm">
                    <thead>
                        <tr className="bg-blue-900 text-white">
                            <th className="p-3 font-semibold">Accion</th>
                            {COLUMNAS.map((c) => (
                                <th key={c.clave} className="p-3 text-center font-semibold">{c.titulo}</th>
                            ))}
                        </tr>
                    </thead>
                    <tbody>
                        {modulos.map((modulo) => (
                            <Fragment key={modulo}>
                                <tr className="bg-slate-100">
                                    <td colSpan={COLUMNAS.length + 1} className="p-2 text-xs font-bold uppercase tracking-widest text-blue-900">
                                        {modulo}
                                    </td>
                                </tr>
                                {permisos.filter((p) => p.modulo === modulo).map((p) => (
                                    <tr key={`${modulo}-${p.accion}`} className="border-b border-gray-200">
                                        <td className="p-3 text-gray-800">
                                            {p.accion}
                                            {p.condicionada && (
                                                <span className="ml-2 rounded bg-orange-100 px-2 py-0.5 text-xs font-bold text-orange-800">
                                                    Condicionada
                                                </span>
                                            )}
                                        </td>
                                        {COLUMNAS.map((c) => (
                                            <td key={c.clave} className="p-3 text-center">
                                                {p[c.clave] ? (
                                                    <span className="whitespace-nowrap rounded-full bg-green-100 px-2 py-0.5 text-xs font-bold text-green-800">
                                                        {p[c.clave]}
                                                    </span>
                                                ) : (
                                                    <span className="font-bold text-gray-300" aria-label="Sin acceso">—</span>
                                                )}
                                            </td>
                                        ))}
                                    </tr>
                                ))}
                            </Fragment>
                        ))}
                    </tbody>
                </table>
            </div>
        </div>
    );
}
