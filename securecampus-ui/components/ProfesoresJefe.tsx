"use client";

import { useCallback, useEffect, useState } from "react";
import { api } from "../services/api";
import AltaUsuario from "./AltaUsuario";

interface Profesor {
    id: number;
    numeroControl: string | null;
    nombre: string;
    correo: string;
    activo: boolean;
    departamento: string | null;
    materiasTotal: number;
    materiasEnMiCarrera: number;
}

interface Departamento {
    id: number;
    nombre: string;
}

// Alta y baja de profesores por el jefe de carrera.
export default function ProfesoresJefe() {
    const [profesores, setProfesores] = useState<Profesor[]>([]);
    const [departamentos, setDepartamentos] = useState<Departamento[]>([]);
    const [busqueda, setBusqueda] = useState("");
    const [cargando, setCargando] = useState(true);
    const [procesandoId, setProcesandoId] = useState<number | null>(null);
    const [error, setError] = useState("");
    const [mensaje, setMensaje] = useState("");

    const cargar = useCallback(async () => {
        try {
            setProfesores(await api.get("/profesores"));
        } catch (err) {
            setError(err instanceof Error ? err.message : "No se pudieron cargar los profesores.");
        } finally {
            setCargando(false);
        }
    }, []);

    useEffect(() => {
        // eslint-disable-next-line react-hooks/set-state-in-effect
        cargar();
        api.get("/departamentos").then(setDepartamentos).catch(() => setDepartamentos([]));
    }, [cargar]);

    const cambiarEstado = async (profesor: Profesor) => {
        const accion = profesor.activo ? "baja" : "reactivar";
        if (profesor.activo && !window.confirm(`¿Dar de baja a ${profesor.nombre}? Ya no podra iniciar sesion.`)) return;

        setProcesandoId(profesor.id);
        setError("");
        setMensaje("");
        try {
            await api.put(`/profesores/${profesor.id}/${accion}`, {});
            setMensaje(profesor.activo ? `${profesor.nombre} fue dado de baja.` : `${profesor.nombre} fue reactivado.`);
            await cargar();
        } catch (err) {
            setError(err instanceof Error ? err.message : "No se pudo actualizar al profesor.");
        } finally {
            setProcesandoId(null);
        }
    };

    const termino = busqueda.trim().toLocaleLowerCase("es");
    const filtrados = profesores.filter((p) =>
        `${p.numeroControl ?? ""} ${p.nombre} ${p.departamento ?? ""}`.toLocaleLowerCase("es").includes(termino)
    );

    return (
        <section className="mx-auto w-full max-w-7xl space-y-6">
            <header className="rounded-lg border border-gray-200 bg-white p-6 shadow-sm">
                <h2 className="text-xl font-bold text-gray-800">Profesores</h2>
                <p className="mt-2 text-gray-600">
                    Da de alta profesores y asignalos a las materias de tu carrera. Para dar de baja a un profesor,
                    primero reasigna sus materias a otro profesor.
                </p>
            </header>

            <div className="grid grid-cols-1 gap-6 lg:grid-cols-12">
                <div className="lg:col-span-4">
                    <AltaUsuario tipo="profesor" departamentos={departamentos} onRegistrado={cargar} />
                </div>

                <div className="space-y-4 rounded-lg border border-gray-200 bg-white p-6 shadow-sm lg:col-span-8">
                    <input
                        type="search"
                        aria-label="Buscar profesor"
                        placeholder="Buscar por numero de control (ej. PRF2834), nombre o departamento..."
                        className="w-full rounded border border-gray-300 bg-slate-50 p-2 text-sm text-gray-800 focus:border-orange-500 focus:outline-none"
                        value={busqueda}
                        onChange={(e) => setBusqueda(e.target.value)}
                    />

                    {error && <p role="alert" className="rounded border border-red-200 bg-red-50 p-3 text-sm text-red-700">{error}</p>}
                    {mensaje && <p className="rounded border border-green-200 bg-green-50 p-3 text-sm text-green-700">{mensaje}</p>}

                    {cargando ? (
                        <p className="py-6 text-center text-sm text-gray-500">Cargando...</p>
                    ) : (
                        <div className="overflow-x-auto">
                            <table className="w-full border-collapse text-left text-sm">
                                <thead>
                                    <tr className="bg-blue-900 text-white">
                                        <th className="p-3">No. de control</th>
                                        <th className="p-3">Profesor</th>
                                        <th className="p-3">Departamento</th>
                                        <th className="p-3 text-center">Materias</th>
                                        <th className="p-3">Estado</th>
                                        <th className="p-3 text-right">Accion</th>
                                    </tr>
                                </thead>
                                <tbody>
                                    {filtrados.map((p, index) => (
                                        <tr key={p.id} className={index % 2 === 0 ? "bg-slate-50" : "bg-white"}>
                                            <td className="border-b border-gray-200 p-3 font-mono text-gray-700">{p.numeroControl ?? "—"}</td>
                                            <td className="border-b border-gray-200 p-3">
                                                <span className="font-medium text-gray-800">{p.nombre.trim()}</span>
                                                <span className="block text-xs text-gray-500">{p.correo}</span>
                                            </td>
                                            <td className="border-b border-gray-200 p-3 text-gray-600">{p.departamento ?? "Sin departamento"}</td>
                                            <td className="border-b border-gray-200 p-3 text-center text-gray-700" title="En tu carrera / en total">
                                                {p.materiasEnMiCarrera} / {p.materiasTotal}
                                            </td>
                                            <td className="border-b border-gray-200 p-3">
                                                <span className={`rounded-full px-3 py-1 text-xs font-bold ${p.activo ? "bg-green-100 text-green-800" : "bg-red-100 text-red-700"}`}>
                                                    {p.activo ? "Activo" : "Baja"}
                                                </span>
                                            </td>
                                            <td className="border-b border-gray-200 p-3 text-right">
                                                <button
                                                    type="button"
                                                    onClick={() => cambiarEstado(p)}
                                                    disabled={procesandoId === p.id || (p.activo && p.materiasTotal > 0)}
                                                    title={p.activo && p.materiasTotal > 0 ? "Reasigna sus materias antes de darlo de baja" : undefined}
                                                    className={`rounded px-3 py-1.5 text-xs font-semibold disabled:cursor-not-allowed disabled:opacity-40 ${p.activo
                                                        ? "border border-red-300 text-red-600 hover:bg-red-50"
                                                        : "bg-green-600 text-white hover:bg-green-700"}`}
                                                >
                                                    {p.activo ? "Dar de baja" : "Reactivar"}
                                                </button>
                                            </td>
                                        </tr>
                                    ))}
                                </tbody>
                            </table>
                            {filtrados.length === 0 && (
                                <p className="p-6 text-center text-sm text-gray-500">No hay profesores que coincidan.</p>
                            )}
                            <p className="mt-2 text-xs text-gray-500">Materias: en tu carrera / en total.</p>
                        </div>
                    )}
                </div>
            </div>
        </section>
    );
}
