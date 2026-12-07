"use client";

import { useEffect, useState } from "react";
import { api } from "../services/api";

interface UsuarioResumen {
    id: number;
    numeroControl: string | null;
    nombre: string;
    apellidoPaterno: string;
}

interface PerfilJefe {
    id: number;
    usuarioId: number;
    carreraId: number | null;
}

interface Carrera {
    id: number;
    nombre: string;
    clave: string;
}

// Asigna a cada jefe la carrera que coordina.
// El jefe de una carrera es quien autoriza las constancias de sus alumnos.
export default function JefesCarreras() {
    const [jefes, setJefes] = useState<PerfilJefe[]>([]);
    const [usuarios, setUsuarios] = useState<UsuarioResumen[]>([]);
    const [carreras, setCarreras] = useState<Carrera[]>([]);
    const [guardandoId, setGuardandoId] = useState<number | null>(null);
    const [error, setError] = useState("");
    const [mensaje, setMensaje] = useState("");

    useEffect(() => {
        Promise.all([api.get("/perfilesjefes"), api.get("/usuarios"), api.get("/carreras")])
            .then(([jefesData, usuariosData, carrerasData]) => {
                setJefes(jefesData);
                setUsuarios(usuariosData);
                setCarreras(carrerasData);
            })
            .catch((err: unknown) => setError(err instanceof Error ? err.message : "No se pudieron cargar los jefes."));
    }, []);

    const asignar = async (perfil: PerfilJefe, valor: string) => {
        const carreraId = valor === "" ? null : Number(valor);
        setGuardandoId(perfil.id);
        setError("");
        setMensaje("");
        try {
            await api.put(`/perfilesjefes/${perfil.id}/carrera`, carreraId);
            setJefes((actuales) => actuales.map((j) => (j.id === perfil.id ? { ...j, carreraId } : j)));
            setMensaje("Carrera del jefe actualizada.");
        } catch (err) {
            setError(err instanceof Error ? err.message : "No se pudo asignar la carrera.");
        } finally {
            setGuardandoId(null);
        }
    };

    const usuarioDe = (perfil: PerfilJefe) => usuarios.find((u) => u.id === perfil.usuarioId);

    return (
        <section className="rounded-lg border border-gray-200 bg-white p-6 shadow-sm">
            <h3 className="mb-2 text-lg font-bold text-blue-900">Carrera de cada jefe</h3>
            <p className="mb-4 text-sm text-gray-600">
                El jefe de cada carrera autoriza las constancias de inscripcion de sus alumnos. Cada carrera tiene un solo jefe.
            </p>

            {error && <p role="alert" className="mb-3 rounded border border-red-200 bg-red-50 p-3 text-sm text-red-700">{error}</p>}
            {mensaje && <p className="mb-3 rounded border border-green-200 bg-green-50 p-3 text-sm text-green-700">{mensaje}</p>}

            {jefes.length === 0 ? (
                <p className="text-sm text-gray-500">No hay jefes con perfil departamental. Asignales un departamento primero.</p>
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
                            {jefes.map((perfil) => {
                                const usuario = usuarioDe(perfil);
                                return (
                                    <tr key={perfil.id} className="border-b border-gray-100">
                                        <td className="p-3 font-mono text-gray-600">{usuario?.numeroControl ?? "—"}</td>
                                        <td className="p-3 font-medium text-gray-800">
                                            {usuario ? `${usuario.nombre} ${usuario.apellidoPaterno}` : `Usuario ${perfil.usuarioId}`}
                                        </td>
                                        <td className="p-3">
                                            <select
                                                aria-label="Carrera que coordina"
                                                className="rounded border border-gray-300 bg-slate-50 p-2 text-sm text-gray-800"
                                                value={perfil.carreraId ?? ""}
                                                onChange={(e) => asignar(perfil, e.target.value)}
                                                disabled={guardandoId === perfil.id}
                                            >
                                                <option value="">Sin carrera</option>
                                                {carreras.map((carrera) => {
                                                    const ocupada = jefes.some((j) => j.carreraId === carrera.id && j.id !== perfil.id);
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
