"use client";

import { useEffect, useState } from "react";
import { api } from "../services/api";

interface Alumno {
    id: number;
    numeroControl: string | null;
    nombre: string;
    estadoAcademico: number;
    activo: boolean;
}

interface Curso {
    id: number;
    nombre: string;
    carreraClave: string | null;
    profesor: string;
}

interface Inscripcion {
    id: number;
    estudianteId: number;
    cursoId: number;
    estudiante?: {
        numeroControl: string | null;
        nombre: string;
        apellidoPaterno: string;
        apellidoMaterno?: string;
    } | null;
}

// Inscripcion de alumnos a materias.
// El jefe inscribe a alumnos de su carrera; el administrador solo consulta.
export default function InscripcionesManager({ esJefe }: { esJefe: boolean }) {
    const [cursos, setCursos] = useState<Curso[]>([]);
    const [alumnos, setAlumnos] = useState<Alumno[]>([]);
    const [inscripciones, setInscripciones] = useState<Inscripcion[]>([]);

    const [cursoSeleccionado, setCursoSeleccionado] = useState("");
    const [busqueda, setBusqueda] = useState("");
    const [alumnoEncontrado, setAlumnoEncontrado] = useState<Alumno | null>(null);
    const [mensaje, setMensaje] = useState({ texto: "", tipo: "" });

    const mostrarError = (error: unknown, porDefecto: string) =>
        setMensaje({ texto: error instanceof Error ? error.message : porDefecto, tipo: "error" });

    // Materias visibles para el rol y, para el jefe, los alumnos de su carrera.
    useEffect(() => {
        const cargarDatos = async () => {
            try {
                setCursos(await api.get("/cursos"));
                if (esJefe) {
                    setAlumnos(await api.get("/alumnos"));
                }
            } catch (error) {
                mostrarError(error, "No se pudieron cargar las materias.");
            }
        };
        cargarDatos();
    }, [esJefe]);

    // Lista del grupo seleccionado.
    useEffect(() => {
        const cargarInscripciones = async () => {
            if (!cursoSeleccionado) {
                setInscripciones([]);
                return;
            }
            try {
                setInscripciones(await api.get(`/inscripciones/curso/${cursoSeleccionado}`));
            } catch (error) {
                mostrarError(error, "No se pudo cargar la lista del grupo.");
            }
        };
        cargarInscripciones();
    }, [cursoSeleccionado]);

    // Busca al alumno por su numero de control dentro de la carrera.
    const buscarAlumno = (e: React.MouseEvent | React.KeyboardEvent) => {
        e.preventDefault();
        setMensaje({ texto: "", tipo: "" });

        const numeroBuscado = busqueda.trim().toUpperCase();
        if (!numeroBuscado) return;

        const resultado = alumnos.find((a) => a.numeroControl?.toUpperCase() === numeroBuscado);
        setAlumnoEncontrado(null);

        if (!resultado) {
            setMensaje({ texto: "No hay ningun alumno de tu carrera con ese numero de control.", tipo: "error" });
        } else if (!resultado.activo || resultado.estadoAcademico !== 0) {
            setMensaje({ texto: "El alumno no esta activo; no se puede inscribir.", tipo: "error" });
        } else if (inscripciones.some((i) => i.estudianteId === resultado.id)) {
            setMensaje({ texto: "El alumno ya se encuentra en la lista de esta materia.", tipo: "error" });
        } else {
            setAlumnoEncontrado(resultado);
        }
    };

    const inscribir = async (e: React.FormEvent) => {
        e.preventDefault();
        if (!alumnoEncontrado) return;

        try {
            const nueva: Inscripcion = await api.post("/inscripciones", {
                estudianteId: alumnoEncontrado.id,
                cursoId: Number(cursoSeleccionado),
            });
            const [nombre, ...apellidos] = alumnoEncontrado.nombre.trim().split(" ");
            setInscripciones((actuales) => [...actuales, {
                ...nueva,
                estudiante: { numeroControl: alumnoEncontrado.numeroControl, nombre, apellidoPaterno: apellidos.join(" ") },
            }]);
            setMensaje({ texto: `${alumnoEncontrado.numeroControl} inscrito correctamente.`, tipo: "exito" });
            setAlumnoEncontrado(null);
            setBusqueda("");
        } catch (error) {
            mostrarError(error, "No se pudo inscribir al alumno.");
        }
    };

    const darDeBaja = async (inscripcion: Inscripcion) => {
        if (!window.confirm("¿Dar de baja a este alumno de la materia?")) return;

        try {
            await api.delete(`/inscripciones/${inscripcion.id}`);
            setInscripciones((actuales) => actuales.filter((i) => i.id !== inscripcion.id));
            setMensaje({ texto: "Alumno dado de baja de la materia.", tipo: "exito" });
        } catch (error) {
            mostrarError(error, "No se pudo dar de baja al alumno.");
        }
    };

    const cursoActual = cursos.find((c) => c.id.toString() === cursoSeleccionado);
    const etiquetaCurso = (c: Curso) => (esJefe || !c.carreraClave ? c.nombre : `[${c.carreraClave}] ${c.nombre}`);

    const selectorCurso = (
        <select
            aria-label="Materia"
            className="w-full rounded border border-blue-300/30 bg-blue-900 p-2 text-sm text-white focus:border-orange-500 focus:outline-none"
            value={cursoSeleccionado}
            onChange={(e) => {
                setCursoSeleccionado(e.target.value);
                setAlumnoEncontrado(null);
                setBusqueda("");
                setMensaje({ texto: "", tipo: "" });
            }}
            required
        >
            <option value="">Elige una materia...</option>
            {cursos.map((curso) => <option key={curso.id} value={curso.id}>{etiquetaCurso(curso)}</option>)}
        </select>
    );

    return (
        <div className="grid grid-cols-1 gap-8 lg:grid-cols-12">
            <div className="lg:col-span-5">
                <div className="rounded-xl border border-gray-200 bg-blue-950 p-6 shadow-md">
                    <h3 className="mb-4 border-b border-blue-800 pb-2 text-lg font-bold text-white">
                        {esJefe ? "Inscribir alumno" : "Consultar grupo"}
                    </h3>

                    {mensaje.texto && (
                        <div role="alert" className={`mb-4 rounded p-3 text-sm font-semibold ${mensaje.tipo === "exito" ? "bg-green-100 text-green-700" : "bg-red-100 text-red-700"}`}>
                            <p>{mensaje.texto}</p>
                        </div>
                    )}

                    {esJefe ? (
                        <form onSubmit={inscribir} className="space-y-4">
                            <div>
                                <label className="mb-1 block text-xs font-semibold text-blue-100">Materia</label>
                                {selectorCurso}
                            </div>

                            {cursoSeleccionado && (
                                <div className="rounded-lg border border-blue-800 bg-blue-900/50 p-4">
                                    <label htmlFor="buscar-numero" className="mb-2 block text-xs font-semibold text-blue-100">Numero de control del alumno</label>
                                    <div className="mb-2 flex gap-2">
                                        <input
                                            id="buscar-numero"
                                            type="text"
                                            autoComplete="off"
                                            placeholder="Ej. SIS2847"
                                            className="w-full rounded border border-blue-300/30 bg-white/10 p-2 text-sm text-white focus:border-orange-500 focus:outline-none"
                                            value={busqueda}
                                            onChange={(e) => setBusqueda(e.target.value)}
                                            onKeyDown={(e) => { if (e.key === "Enter") buscarAlumno(e); }}
                                        />
                                        <button onClick={buscarAlumno} type="button"
                                            className="rounded bg-blue-700 px-4 py-2 text-sm font-semibold text-white transition-colors hover:bg-blue-600">
                                            Buscar
                                        </button>
                                    </div>

                                    {alumnoEncontrado && (
                                        <div className="mt-4 rounded border border-green-700 bg-green-900/40 p-3 text-sm text-green-100">
                                            <p className="mb-1 border-b border-green-800/50 pb-1 font-semibold">Alumno listo para inscribir:</p>
                                            <p>{alumnoEncontrado.numeroControl} — {alumnoEncontrado.nombre}</p>
                                        </div>
                                    )}
                                </div>
                            )}

                            <button type="submit" disabled={!cursoSeleccionado || !alumnoEncontrado}
                                className="mt-2 w-full rounded bg-orange-500 px-4 py-2 text-sm font-bold uppercase text-white transition-colors hover:bg-orange-600 disabled:cursor-not-allowed disabled:opacity-50">
                                Confirmar inscripcion
                            </button>
                        </form>
                    ) : (
                        <div>
                            <label className="mb-1 block text-xs font-semibold text-blue-100">Materia</label>
                            {selectorCurso}
                        </div>
                    )}
                </div>
            </div>

            <div className="rounded-xl border border-gray-200 bg-white p-6 shadow-sm lg:col-span-7">
                <div className="mb-4 border-b pb-2">
                    <h3 className="text-lg font-bold text-blue-900">
                        {cursoActual ? `Lista de clase: ${cursoActual.nombre}` : "Lista de clase"}
                    </h3>
                    {cursoActual && (
                        <p className="mt-1 text-sm text-gray-500">
                            Profesor: {cursoActual.profesor} · Alumnos inscritos: {inscripciones.length}
                        </p>
                    )}
                </div>

                {!cursoSeleccionado ? (
                    <div className="flex h-32 items-center justify-center rounded border border-dashed border-gray-300 bg-slate-50">
                        <p className="text-sm text-gray-500">Selecciona una materia para ver su lista.</p>
                    </div>
                ) : (
                    <div className="overflow-x-auto">
                        <table className="w-full border-collapse text-left">
                            <thead>
                                <tr className="bg-slate-100 text-blue-900">
                                    <th className="w-28 p-3 text-sm font-semibold">No. de control</th>
                                    <th className="p-3 text-sm font-semibold">Alumno</th>
                                    {esJefe && <th className="p-3 text-center text-sm font-semibold">Acciones</th>}
                                </tr>
                            </thead>
                            <tbody>
                                {inscripciones.map((inscripcion) => (
                                    <tr key={inscripcion.id} className="border-b border-gray-100 hover:bg-slate-50">
                                        <td className="p-3 font-mono text-sm text-gray-600">{inscripcion.estudiante?.numeroControl ?? inscripcion.estudianteId}</td>
                                        <td className="p-3 text-sm font-bold text-gray-800">
                                            {inscripcion.estudiante
                                                ? [inscripcion.estudiante.nombre, inscripcion.estudiante.apellidoPaterno, inscripcion.estudiante.apellidoMaterno].filter(Boolean).join(" ")
                                                : "Registro incompleto"}
                                        </td>
                                        {esJefe && (
                                            <td className="p-3 text-center text-sm">
                                                <button onClick={() => darDeBaja(inscripcion)}
                                                    className="text-xs font-semibold uppercase tracking-wider text-red-500 transition-colors hover:text-red-700">
                                                    Dar de baja
                                                </button>
                                            </td>
                                        )}
                                    </tr>
                                ))}
                            </tbody>
                        </table>
                        {inscripciones.length === 0 && (
                            <p className="mt-2 rounded bg-slate-50 p-8 text-center text-sm text-gray-500">El grupo no tiene alumnos inscritos.</p>
                        )}
                    </div>
                )}
            </div>
        </div>
    );
}
