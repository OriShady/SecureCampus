"use client";

import { useEffect, useState } from "react";
import { api } from "../services/api";

interface UsuarioResumen {
    id: number;
    numeroControl: string | null;
    nombre: string;
    apellidoPaterno: string;
    rol: number;
}

interface PerfilJefe {
    usuarioId: number;
    carreraId: number | null;
}

interface Carrera {
    id: number;
    nombre: string;
    clave: string;
}

// Asigna a cada jefe la carrera que coordina. El jefe de una carrera
// administra sus materias, profesores, alumnos y constancias.
export default function JefesCarreras() {
    const [jefes, setJefes] = useState<UsuarioResumen[]>([]);
    const [carreraPorJefe, setCarreraPorJefe] = useState<Record<number, number | null>>({});
    const [carreras, setCarreras] = useState<Carrera[]>([]);
    const [guardandoId, setGuardandoId] = useState<number | null>(null);
    const [error, setError] = useState("");
    const [mensaje, setMensaje] = useState("");

    useEffect(() => {
        Promise.all([api.get("/usuarios"), api.get("/perfilesjefes"), api.get("/carreras")])
            .then(([usuariosData, perfilesData, carrerasData]: [UsuarioResumen[], PerfilJefe[], Carrera[]]) => {
                setJefes(usuariosData.filter((u) => u.rol === 3));
                setCarreraPorJefe(Object.fromEntries(perfilesData.map((p) => [p.usuarioId, p.carreraId])));
                setCarreras(carrerasData);
            })
            .catch((err: unknown) => setError(err instanceof Error ? err.message : "No se pudieron cargar los jefes."));
    }, []);

    const asignar = async (jefe: UsuarioResumen, valor: string) => {
        const carreraId = valor === "" ? null : Number(valor);
        setGuardandoId(jefe.id);
        setError("");
        setMensaje("");
        try {
            await api.put(`/perfilesjefes/usuario/${jefe.id}/carrera`, carreraId);
            setCarreraPorJefe((actual) => ({ ...actual, [jefe.id]: carreraId }));
            setMensaje(`Carrera de ${jefe.nombre} ${jefe.apellidoPaterno} actualizada.`);
        } catch (err) {
            setError(err instanceof Error ? err.message : "No se pudo asignar la carrera.");
        } finally {
            setGuardandoId(null);
        }
    };

    return (
        <section className="rounded-lg border border-gray-200 bg-white p-6 shadow-sm">
            <h3 className="mb-2 text-lg font-bold text-blue-900">Carrera de cada jefe</h3>
            <p className="mb-4 text-sm text-gray-600">
                Cada jefe administra las materias, profesores, alumnos y constancias de su carrera. Una carrera tiene un solo jefe;
                un jefe sin carrera no puede operar.
            </p>

            {error && <p role="alert" className="mb-3 rounded border border-red-200 bg-red-50 p-3 text-sm text-red-700">{error}</p>}
            {mensaje && <p className="mb-3 rounded border border-green-200 bg-green-50 p-3 text-sm text-green-700">{mensaje}</p>}

            {jefes.length === 0 ? (
                <p className="text-sm text-gray-500">No hay jefes de carrera registrados.</p>
            ) : (
                <div className="overflow-x-auto">
                    <table className="w-full border-collapse text-left text-sm">
                        <thead>
                            <tr className="bg-slate-100 text-blue-900">
                                <th className="p-3">No. de control</th>
                                <th className="p-3">Jefe de carrera</th>
                                <th className="p-3">Carrera que coordina</th>
                            </tr>
                        </thead>
                        <tbody>
                            {jefes.map((jefe) => {
                                const actual = carreraPorJefe[jefe.id] ?? null;
                                return (
                                    <tr key={jefe.id} className="border-b border-gray-100">
                                        <td className="p-3 font-mono text-gray-600">{jefe.numeroControl ?? "—"}</td>
                                        <td className="p-3 font-medium text-gray-800">{jefe.nombre} {jefe.apellidoPaterno}</td>
                                        <td className="p-3">
                                            <select
                                                aria-label={`Carrera de ${jefe.nombre}`}
                                                className={`rounded border p-2 text-sm text-gray-800 ${actual === null ? "border-amber-400 bg-amber-50" : "border-gray-300 bg-slate-50"}`}
                                                value={actual ?? ""}
                                                onChange={(e) => asignar(jefe, e.target.value)}
                                                disabled={guardandoId === jefe.id}
                                            >
                                                <option value="">Sin carrera</option>
                                                {carreras.map((carrera) => {
                                                    const ocupada = Object.entries(carreraPorJefe).some(
                                                        ([usuarioId, carreraId]) => carreraId === carrera.id && Number(usuarioId) !== jefe.id);
                                                    return (
                                                        <option key={carrera.id} value={carrera.id} disabled={ocupada}>
                                                            {carrera.clave} — {carrera.nombre}{ocupada ? " (ya tiene jefe)" : ""}
                                                        </option>
                                                    );
                                                })}
                                            </select>
                                        </td>
                                    </tr>
                                );
                            })}
                        </tbody>
                    </table>
                </div>
            )}
        </section>
    );
}
