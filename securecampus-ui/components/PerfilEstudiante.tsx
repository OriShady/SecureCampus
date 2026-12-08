"use client";

import { useEffect, useState } from "react";
import { CircleCheck } from "lucide-react";
import { api } from "../services/api";

interface MateriaHistorial {
    cursoId: number;
    clave: string | null;
    materia: string;
    profesor: string;
    creditos: number | null;
    calificacionFinal: number | null;
    // Semestre en que la curso (el actual si esta en curso).
    semestre: number;
    estado: number;
}

interface PerfilAcademico {
    nombre: string;
    numeroControl: string | null;
    correo: string;
    carrera: string;
    semestre: number;
    estadoAcademico: number;
    promedioGeneral: number | null;
    creditosAcumulados: number;
    creditosPlan: number | null;
    materiasAprobadas: number;
    historial: MateriaHistorial[];
}

const MINIMA_APROBATORIA = 70;

// EstadoMateria del backend: 0 en curso, 1 aprobada, 2 no aprobada.
const ESTADOS = [
    { texto: "En curso", estilo: "bg-orange-100 text-orange-800" },
    { texto: "Aprobada", estilo: "bg-green-100 text-green-800" },
    { texto: "No aprobada", estilo: "bg-red-100 text-red-700" },
];

// EstadoAcademico: 0 activo, 1 baja, 2 egresado.
const ESTADOS_ACADEMICOS = ["Activo", "Baja", "Egresado"];

const iniciales = (nombre: string) =>
    nombre.split(" ").filter(Boolean).slice(0, 2).map((p) => p[0]).join("").toUpperCase();

// Perfil del estudiante: datos generales, indicadores e historial academico.
export default function PerfilEstudiante() {
    const [perfil, setPerfil] = useState<PerfilAcademico | null>(null);
    const [error, setError] = useState("");

    useEffect(() => {
        const cargar = async () => {
            try {
                setPerfil(await api.get("/perfilesestudiantes/mio/academico"));
            } catch (err) {
                setError(err instanceof Error ? err.message : "No se pudo cargar tu perfil.");
            }
        };
        cargar();
    }, []);

    if (error) {
        return <div role="alert" className="rounded border-l-4 border-red-500 bg-red-50 p-4 text-sm text-red-700">{error}</div>;
    }

    if (!perfil) {
        return (
            <div className="flex min-h-[300px] items-center justify-center">
                <div className="h-12 w-12 animate-spin rounded-full border-4 border-blue-900 border-t-orange-500"></div>
            </div>
        );
    }

    const avance = perfil.creditosPlan
        ? Math.min(100, Math.round((perfil.creditosAcumulados / perfil.creditosPlan) * 100))
        : null;

    return (
        <div className="space-y-6">
            {/* Datos generales */}
            <section className="flex items-center gap-5 rounded-xl border border-gray-200 bg-white p-6 shadow-sm">
                <div className="flex h-16 w-16 shrink-0 items-center justify-center rounded-full bg-blue-900 text-xl font-bold text-white ring-4 ring-orange-100">
                    {iniciales(perfil.nombre)}
                </div>
                <div className="min-w-0">
                    <div className="flex flex-wrap items-center gap-2">
                        <h2 className="text-2xl font-bold text-gray-900">{perfil.nombre}</h2>
                        {perfil.estadoAcademico !== 0 && (
                            <span className="rounded-full bg-gray-200 px-2.5 py-0.5 text-xs font-bold text-gray-700">
                                {ESTADOS_ACADEMICOS[perfil.estadoAcademico]}
                            </span>
                        )}
                    </div>
                    <p className="mt-1 text-sm text-gray-600">
                        {perfil.carrera || "Sin carrera"} · {perfil.semestre}.º Semestre
                    </p>
                    <p className="mt-1 flex flex-wrap gap-x-4 text-xs text-gray-600">
                        <span className="font-mono">No. de control: {perfil.numeroControl ?? "—"}</span>
                        <span>{perfil.correo}</span>
                    </p>
                </div>
            </section>

            {/* Indicadores */}
            <section className="grid grid-cols-1 gap-4 md:grid-cols-3">
                <div className="rounded-xl border border-gray-200 bg-white p-5 shadow-sm">
                    <p className="text-sm font-semibold text-gray-700">Promedio general</p>
                    <p className="mt-2 text-3xl font-bold text-blue-950">
                        {perfil.promedioGeneral !== null ? perfil.promedioGeneral : "—"}
                    </p>
                    <p className="mt-1 text-xs text-gray-500">Materias con todos sus parciales</p>
                </div>

                <div className="rounded-xl border border-gray-200 bg-white p-5 shadow-sm">
                    <p className="text-sm font-semibold text-gray-700">Creditos acumulados</p>
                    <p className="mt-2 text-3xl font-bold text-blue-950">
                        {perfil.creditosAcumulados}
                        {perfil.creditosPlan && <span> / {perfil.creditosPlan}</span>}
                    </p>
                    {avance !== null ? (
                        <>
                            <div className="mt-2 h-1.5 w-full overflow-hidden rounded-full bg-orange-100">
                                <div className="h-full rounded-full bg-orange-500" style={{ width: `${avance}%` }}></div>
                            </div>
                            <p className="mt-1 text-xs text-gray-500">{avance} % de avance curricular</p>
                        </>
                    ) : (
                        <p className="mt-1 text-xs text-gray-500">Tu carrera aun no tiene registrado el total de creditos del plan.</p>
                    )}
                </div>

                <div className="rounded-xl border border-gray-200 bg-white p-5 shadow-sm">
                    <div className="flex items-start justify-between">
                        <p className="text-sm font-semibold text-gray-700">Materias aprobadas</p>
                        <CircleCheck size={18} className="text-green-700" />
                    </div>
                    <p className="mt-2 text-3xl font-bold text-blue-950">{perfil.materiasAprobadas}</p>
                    <p className="mt-1 text-xs text-gray-500">de {perfil.historial.length} cursadas</p>
                </div>
            </section>

            {/* Historial academico */}
            <section className="space-y-3">
                <div>
                    <h3 className="text-lg font-bold text-gray-900">Historial academico</h3>
                    <p className="text-xs text-gray-600">Registro de materias cursadas, calificacion final y profesor titular</p>
                </div>

                <div className="overflow-x-auto rounded-xl border border-gray-200 bg-white shadow-sm">
                    <table className="w-full border-collapse text-sm">
                        <thead>
                            <tr className="border-b border-gray-200 bg-slate-50 text-left text-xs font-semibold text-gray-600">
                                <th className="px-5 py-3">Materia</th>
                                <th className="px-3 py-3">Profesor</th>
                                <th className="px-3 py-3 text-right">Calificacion</th>
                                <th className="px-5 py-3">Estado</th>
                            </tr>
                        </thead>
                        <tbody>
                            {perfil.historial.map((m) => (
                                <tr key={m.cursoId} className="border-b border-gray-100 last:border-0">
                                    <td className="px-5 py-3.5">
                                        <span className="block text-gray-900">{m.materia}</span>
                                        <span className="block text-xs text-gray-500">
                                            {m.clave && <span className="font-mono">{m.clave} · </span>}
                                            {m.semestre > 0 ? `${m.semestre}.º semestre` : "Semestre sin registrar"}
                                        </span>
                                    </td>
                                    <td className="px-3 py-3.5 text-gray-700">{m.profesor}</td>
                                    <td className={`px-3 py-3.5 text-right font-mono text-base font-semibold ${
                                        m.calificacionFinal === null ? "text-gray-400"
                                            : m.calificacionFinal < MINIMA_APROBATORIA ? "text-red-600" : "text-green-700"
                                    }`}>
                                        {m.calificacionFinal ?? "—"}
                                    </td>
                                    <td className="px-5 py-3.5">
                                        <span className={`whitespace-nowrap rounded-full px-3 py-1 text-xs font-bold ${ESTADOS[m.estado].estilo}`}>
                                            {ESTADOS[m.estado].texto}
                                        </span>
                                    </td>
                                </tr>
                            ))}
                        </tbody>
                    </table>
                    {perfil.historial.length === 0 && (
                        <p className="p-8 text-center text-sm text-gray-500">Aun no tienes materias registradas.</p>
                    )}
                </div>
                <p className="text-xs text-gray-500">
                    La calificacion final aparece cuando el profesor captura todos los parciales. Minima aprobatoria: {MINIMA_APROBATORIA}.
                </p>
            </section>
        </div>
    );
}
