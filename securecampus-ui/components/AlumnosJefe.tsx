"use client";

import { useCallback, useEffect, useState } from "react";
import { api } from "../services/api";
import AltaUsuario from "./AltaUsuario";

interface Alumno {
    id: number;
    numeroControl: string | null;
    nombre: string;
    correo: string;
    carrera: string;
    semestreActual: number;
    estadoAcademico: number;
    activo: boolean;
}

const ESTADOS = ["Activo", "Baja", "Egresado"];

// Alumnos de la carrera del jefe: alta y estado academico.
export default function AlumnosJefe() {
    const [alumnos, setAlumnos] = useState<Alumno[]>([]);
    const [busqueda, setBusqueda] = useState("");
    const [cargando, setCargando] = useState(true);
    const [guardandoId, setGuardandoId] = useState<number | null>(null);
    const [error, setError] = useState("");
    const [mensaje, setMensaje] = useState("");

    const cargar = useCallback(async () => {
        try {
            setAlumnos(await api.get("/alumnos"));
        } catch (err) {
            setError(err instanceof Error ? err.message : "No se pudieron cargar los alumnos.");
        } finally {
            setCargando(false);
        }
    }, []);

    useEffect(() => {
        // eslint-disable-next-line react-hooks/set-state-in-effect
        cargar();
    }, [cargar]);

    const cambiarEstado = async (alumno: Alumno, valor: string) => {
        const estado = Number(valor);
        setGuardandoId(alumno.id);
        setError("");
        setMensaje("");
        try {
            await api.put(`/alumnos/${alumno.id}/estado`, estado);
            setAlumnos((actuales) => actuales.map((a) => (a.id === alumno.id ? { ...a, estadoAcademico: estado } : a)));
            setMensaje(`${alumno.numeroControl ?? alumno.nombre}: estado academico ${ESTADOS[estado]}.`);
        } catch (err) {
            setError(err instanceof Error ? err.message : "No se pudo cambiar el estado.");
        } finally {
            setGuardandoId(null);
        }
    };

    const termino = busqueda.trim().toLocaleLowerCase("es");
    const filtrados = alumnos.filter((a) =>
        `${a.numeroControl ?? ""} ${a.nombre}`.toLocaleLowerCase("es").includes(termino)
    );

    return (
        <section className="mx-auto w-full max-w-7xl space-y-6">
            <header className="rounded-lg border border-gray-200 bg-white p-6 shadow-sm">
                <h2 className="text-xl font-bold text-gray-800">Alumnos {alumnos[0] ? `· ${alumnos[0].carrera}` : ""}</h2>
                <p className="mt-2 text-gray-600">
                    Registra alumnos de tu carrera y actualiza su estado academico. Solo los alumnos activos pueden
                    inscribirse en materias y solicitar constancias.
                </p>
            </header>

            <div className="grid grid-cols-1 gap-6 lg:grid-cols-12">
                <div className="lg:col-span-4">
                    <AltaUsuario tipo="alumno" onRegistrado={cargar} />
                </div>

                <div className="space-y-4 rounded-lg border border-gray-200 bg-white p-6 shadow-sm lg:col-span-8">
                    <input
                        type="search"
                        aria-label="Buscar alumno"
                        placeholder="Buscar por numero de control (ej. SIS2847) o nombre..."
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
                                        <th className="p-3">Alumno</th>
                                        <th className="p-3 text-center">Semestre</th>
                                        <th className="p-3">Estado academico</th>
                                    </tr>
                                </thead>
                                <tbody>
                                    {filtrados.map((a, index) => (
                                        <tr key={a.id} className={index % 2 === 0 ? "bg-slate-50" : "bg-white"}>
                                            <td className="border-b border-gray-200 p-3 font-mono text-gray-700">{a.numeroControl ?? "—"}</td>
                                            <td className="border-b border-gray-200 p-3">
                                                <span className="font-medium text-gray-800">{a.nombre.trim()}</span>
                                                <span className="block text-xs text-gray-500">{a.correo}{!a.activo && " · cuenta dada de baja"}</span>
                                            </td>
                                            <td className="border-b border-gray-200 p-3 text-center text-gray-700">{a.semestreActual}</td>
                                            <td className="border-b border-gray-200 p-3">
                                                <select
                                                    aria-label={`Estado academico de ${a.nombre}`}
                                                    className="rounded border border-gray-300 bg-white p-1.5 text-sm text-gray-800"
                                                    value={a.estadoAcademico}
                                                    disabled={guardandoId === a.id}
                                                    onChange={(e) => cambiarEstado(a, e.target.value)}
                                                >
                                                    {ESTADOS.map((nombre, i) => <option key={nombre} value={i}>{nombre}</option>)}
                                                </select>
                                            </td>
                                        </tr>
                                    ))}
                                </tbody>
                            </table>
                            {filtrados.length === 0 && (
                                <p className="p-6 text-center text-sm text-gray-500">No hay alumnos que coincidan.</p>
                            )}
                        </div>
                    )}
                </div>
            </div>
        </section>
    );
}
