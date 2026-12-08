"use client";

import { useCallback, useEffect, useState } from "react";
import { api } from "../services/api";

interface Curso {
    id: number;
    nombre: string;
    clave: string | null;
    creditos: number | null;
    cantidadParciales: number;
    profesorId: number;
    profesorNumeroControl: string | null;
    profesor: string;
    carreraId: number;
    carrera: string;
    carreraClave: string | null;
    inscritos: number;
}

interface Profesor {
    id: number;
    numeroControl: string | null;
    nombre: string;
    activo: boolean;
    departamento: string | null;
}

interface Edicion {
    id: number;
    nombre: string;
    clave: string;
    creditos: string;
    profesorId: string;
    cantidadParciales: string;
}

const campo = "w-full rounded border border-gray-300 bg-white p-2 text-sm text-gray-800 focus:border-orange-500 focus:outline-none";

// Materias (grupos). El jefe crea, edita y elimina las de su carrera;
// el administrador solo consulta las de todas las carreras.
export default function CursosManager({ esJefe }: { esJefe: boolean }) {
    const [cursos, setCursos] = useState<Curso[]>([]);
    const [profesores, setProfesores] = useState<Profesor[]>([]);
    const [nombre, setNombre] = useState("");
    const [clave, setClave] = useState("");
    const [creditos, setCreditos] = useState("");
    const [profesorId, setProfesorId] = useState("");
    const [parciales, setParciales] = useState("3");
    const [edicion, setEdicion] = useState<Edicion | null>(null);
    const [busqueda, setBusqueda] = useState("");
    const [mensaje, setMensaje] = useState({ texto: "", tipo: "" });
    const [cargando, setCargando] = useState(true);
    const [guardando, setGuardando] = useState(false);

    const mostrarError = (error: unknown, porDefecto: string) =>
        setMensaje({ texto: error instanceof Error ? error.message : porDefecto, tipo: "error" });

    const cargar = useCallback(async () => {
        try {
            setCursos(await api.get("/cursos"));
            if (esJefe) {
                setProfesores(await api.get("/profesores"));
            }
        } catch (error) {
            mostrarError(error, "No se pudieron cargar las materias.");
        } finally {
            setCargando(false);
        }
    }, [esJefe]);

    useEffect(() => {
        // eslint-disable-next-line react-hooks/set-state-in-effect
        cargar();
    }, [cargar]);

    const profesoresActivos = profesores.filter((p) => p.activo);
    const etiquetaProfesor = (p: Profesor) =>
        `${p.numeroControl ?? ""} — ${p.nombre.trim()}${p.departamento ? ` (${p.departamento})` : ""}`;

    const crear = async (e: React.FormEvent) => {
        e.preventDefault();
        setGuardando(true);
        setMensaje({ texto: "", tipo: "" });
        try {
            const nuevo: Curso = await api.post("/cursos", {
                nombre,
                clave,
                creditos: Number(creditos),
                profesorId: Number(profesorId),
                cantidadParciales: Number(parciales),
            });
            setCursos((actuales) => [...actuales, nuevo].sort((a, b) => a.nombre.localeCompare(b.nombre)));
            setNombre("");
            setClave("");
            setCreditos("");
            setProfesorId("");
            setParciales("3");
            setMensaje({ texto: `Materia "${nuevo.nombre}" creada.`, tipo: "exito" });
        } catch (error) {
            mostrarError(error, "No se pudo crear la materia.");
        } finally {
            setGuardando(false);
        }
    };

    const guardarEdicion = async () => {
        if (!edicion) return;
        setGuardando(true);
        setMensaje({ texto: "", tipo: "" });
        try {
            const actualizado: Curso = await api.put(`/cursos/${edicion.id}`, {
                nombre: edicion.nombre,
                clave: edicion.clave,
                creditos: Number(edicion.creditos),
                profesorId: Number(edicion.profesorId),
                cantidadParciales: Number(edicion.cantidadParciales),
            });
            setCursos((actuales) => actuales.map((c) => (c.id === actualizado.id ? actualizado : c)));
            setEdicion(null);
            setMensaje({ texto: "Materia actualizada.", tipo: "exito" });
        } catch (error) {
            mostrarError(error, "No se pudo actualizar la materia.");
        } finally {
            setGuardando(false);
        }
    };

    const eliminar = async (curso: Curso) => {
        if (!window.confirm(`¿Eliminar la materia "${curso.nombre}"?`)) return;
        setMensaje({ texto: "", tipo: "" });
        try {
            await api.delete(`/cursos/${curso.id}`);
            setCursos((actuales) => actuales.filter((c) => c.id !== curso.id));
            setMensaje({ texto: "Materia eliminada.", tipo: "exito" });
        } catch (error) {
            mostrarError(error, "No se pudo eliminar la materia.");
        }
    };

    if (cargando) return <div className="p-4 text-center">Cargando materias...</div>;

    const termino = busqueda.trim().toLocaleLowerCase("es");
    const filtrados = cursos.filter((c) =>
        `${c.clave ?? ""} ${c.nombre} ${c.profesor} ${c.profesorNumeroControl ?? ""} ${c.carreraClave ?? ""}`.toLocaleLowerCase("es").includes(termino)
    );

    return (
        <div className="grid grid-cols-1 gap-8 lg:grid-cols-12">
            {esJefe && (
                <div className="lg:col-span-4">
                    <div className="rounded-xl bg-blue-950 p-6 shadow-md">
                        <h3 className="mb-4 border-b border-blue-800 pb-2 text-lg font-bold text-white">Nueva materia</h3>
                        <form onSubmit={crear} className="space-y-4">
                            <div>
                                <label htmlFor="curso-nombre" className="mb-1 block text-xs font-semibold text-blue-100">Nombre (materia y grupo)</label>
                                <input
                                    id="curso-nombre"
                                    type="text"
                                    maxLength={100}
                                    placeholder="Ej. Bases de Datos - SIS-A"
                                    className="w-full rounded border border-blue-300/30 bg-white/5 p-2 text-sm text-white focus:border-orange-500 focus:outline-none"
                                    value={nombre}
                                    onChange={(e) => setNombre(e.target.value)}
                                    required
                                />
                            </div>
                            <div className="grid grid-cols-2 gap-3">
                                <div>
                                    <label htmlFor="curso-clave" className="mb-1 block text-xs font-semibold text-blue-100">Clave</label>
                                    <input
                                        id="curso-clave"
                                        type="text"
                                        maxLength={20}
                                        placeholder="Ej. ISC-601"
                                        className="w-full rounded border border-blue-300/30 bg-white/5 p-2 font-mono text-sm uppercase text-white placeholder:normal-case focus:border-orange-500 focus:outline-none"
                                        value={clave}
                                        onChange={(e) => setClave(e.target.value)}
                                        required
                                    />
                                </div>
                                <div>
                                    <label htmlFor="curso-creditos" className="mb-1 block text-xs font-semibold text-blue-100">Creditos</label>
                                    <input
                                        id="curso-creditos"
                                        type="number"
                                        min={1}
                                        max={20}
                                        placeholder="Ej. 5"
                                        className="w-full rounded border border-blue-300/30 bg-white/5 p-2 text-sm text-white focus:border-orange-500 focus:outline-none"
                                        value={creditos}
                                        onChange={(e) => setCreditos(e.target.value)}
                                        required
                                    />
                                </div>
                            </div>
                            <div>
                                <label htmlFor="curso-profesor" className="mb-1 block text-xs font-semibold text-blue-100">Profesor</label>
                                <select
                                    id="curso-profesor"
                                    className="w-full rounded border border-blue-300/30 bg-blue-900 p-2 text-sm text-white focus:border-orange-500 focus:outline-none"
                                    value={profesorId}
                                    onChange={(e) => setProfesorId(e.target.value)}
                                    required
                                >
                                    <option value="">Selecciona un profesor...</option>
                                    {profesoresActivos.map((p) => <option key={p.id} value={p.id}>{etiquetaProfesor(p)}</option>)}
                                </select>
                            </div>
                            <div>
                                <label htmlFor="curso-parciales" className="mb-1 block text-xs font-semibold text-blue-100">Parciales</label>
                                <input
                                    id="curso-parciales"
                                    type="number"
                                    min={1}
                                    max={10}
                                    className="w-full rounded border border-blue-300/30 bg-white/5 p-2 text-sm text-white focus:border-orange-500 focus:outline-none"
                                    value={parciales}
                                    onChange={(e) => setParciales(e.target.value)}
                                    required
                                />
                            </div>
                            <button type="submit" disabled={guardando}
                                className="mt-2 w-full rounded bg-orange-500 px-4 py-2 text-sm font-bold uppercase text-white transition-colors hover:bg-orange-600 disabled:opacity-50">
                                Crear materia
                            </button>
                        </form>
                    </div>
                </div>
            )}

            <div className={`rounded-xl border border-gray-200 bg-white p-6 shadow-sm ${esJefe ? "lg:col-span-8" : "lg:col-span-12"}`}>
                <div className="mb-4 flex flex-wrap items-center justify-between gap-3 border-b pb-2">
                    <h3 className="text-lg font-bold text-blue-900">{esJefe ? "Materias de tu carrera" : "Materias registradas"}</h3>
                    <input
                        type="search"
                        aria-label="Buscar materia"
                        placeholder="Clave, materia, profesor o carrera..."
                        className="rounded border border-gray-300 px-3 py-1.5 text-sm"
                        value={busqueda}
                        onChange={(e) => setBusqueda(e.target.value)}
                    />
                </div>

                {mensaje.texto && (
                    <p role="alert" className={`mb-4 rounded p-3 text-sm ${mensaje.tipo === "exito" ? "bg-green-100 text-green-700" : "bg-red-100 text-red-700"}`}>
                        {mensaje.texto}
                    </p>
                )}

                <div className="overflow-x-auto">
                    <table className="w-full border-collapse text-left text-sm">
                        <thead>
                            <tr className="bg-slate-100 text-blue-900">
                                <th className="p-3 font-semibold">Clave</th>
                                <th className="p-3 font-semibold">Materia</th>
                                {!esJefe && <th className="p-3 font-semibold">Carrera</th>}
                                <th className="p-3 font-semibold">Profesor</th>
                                <th className="p-3 text-center font-semibold">Creditos</th>
                                <th className="p-3 text-center font-semibold">Parciales</th>
                                <th className="p-3 text-center font-semibold">Inscritos</th>
                                {esJefe && <th className="p-3 text-right font-semibold">Acciones</th>}
                            </tr>
                        </thead>
                        <tbody>
                            {filtrados.map((curso) => edicion?.id === curso.id ? (
                                <tr key={curso.id} className="border-b border-gray-100 bg-orange-50/40 align-top">
                                    <td className="p-2">
                                        <input aria-label="Clave de la materia" className={`${campo} w-28 font-mono uppercase`} maxLength={20}
                                            placeholder="ISC-601"
                                            value={edicion.clave} onChange={(e) => setEdicion({ ...edicion, clave: e.target.value })} />
                                    </td>
                                    <td className="p-2">
                                        <input aria-label="Nombre de la materia" className={campo} maxLength={100}
                                            value={edicion.nombre} onChange={(e) => setEdicion({ ...edicion, nombre: e.target.value })} />
                                    </td>
                                    <td className="p-2">
                                        <select aria-label="Profesor" className={campo} value={edicion.profesorId}
                                            onChange={(e) => setEdicion({ ...edicion, profesorId: e.target.value })}>
                                            {profesores
                                                .filter((p) => p.activo || p.id === curso.profesorId)
                                                .map((p) => <option key={p.id} value={p.id}>{etiquetaProfesor(p)}</option>)}
                                        </select>
                                    </td>
                                    <td className="p-2">
                                        <input aria-label="Creditos" type="number" min={1} max={20} className={`${campo} w-20`}
                                            value={edicion.creditos} onChange={(e) => setEdicion({ ...edicion, creditos: e.target.value })} />
                                    </td>
                                    <td className="p-2">
                                        <input aria-label="Parciales" type="number" min={1} max={10} className={`${campo} w-20`}
                                            value={edicion.cantidadParciales} onChange={(e) => setEdicion({ ...edicion, cantidadParciales: e.target.value })} />
                                    </td>
                                    <td className="p-3 text-center text-gray-600">{curso.inscritos}</td>
                                    <td className="p-2 text-right">
                                        <div className="flex justify-end gap-2">
                                            <button type="button" onClick={() => setEdicion(null)}
                                                className="rounded border border-gray-300 px-2 py-1 text-xs text-gray-600">Cancelar</button>
                                            <button type="button" onClick={guardarEdicion} disabled={guardando}
                                                className="rounded bg-blue-900 px-2 py-1 text-xs font-semibold text-white disabled:opacity-50">Guardar</button>
                                        </div>
                                    </td>
                                </tr>
                            ) : (
                                <tr key={curso.id} className="border-b border-gray-100 hover:bg-slate-50">
                                    <td className="whitespace-nowrap p-3 font-mono text-xs text-gray-700">
                                        {curso.clave ?? <span className="font-sans text-orange-600" title="Edita la materia para capturar su clave">Sin clave</span>}
                                    </td>
                                    <td className="p-3 font-bold text-gray-800">{curso.nombre}</td>
                                    {!esJefe && <td className="p-3 text-gray-600">{curso.carreraClave ?? curso.carrera}</td>}
                                    <td className="p-3 text-gray-700">
                                        <span className="font-mono text-xs text-gray-500">{curso.profesorNumeroControl}</span>
                                        <span className="block">{curso.profesor}</span>
                                    </td>
                                    <td className="p-3 text-center text-gray-600">{curso.creditos ?? "—"}</td>
                                    <td className="p-3 text-center text-gray-600">{curso.cantidadParciales}</td>
                                    <td className="p-3 text-center text-gray-600">{curso.inscritos}</td>
                                    {esJefe && (
                                        <td className="p-3 text-right">
                                            <div className="flex justify-end gap-2">
                                                <button type="button"
                                                    onClick={() => setEdicion({
                                                        id: curso.id,
                                                        nombre: curso.nombre,
                                                        clave: curso.clave ?? "",
                                                        creditos: curso.creditos?.toString() ?? "",
                                                        profesorId: String(curso.profesorId),
                                                        cantidadParciales: String(curso.cantidadParciales),
                                                    })}
                                                    className="rounded border border-blue-300 px-2 py-1 text-xs font-semibold text-blue-900 hover:bg-blue-50">
                                                    Editar
                                                </button>
                                                <button type="button" onClick={() => eliminar(curso)} disabled={curso.inscritos > 0}
                                                    title={curso.inscritos > 0 ? "Tiene alumnos inscritos" : undefined}
                                                    className="rounded border border-red-300 px-2 py-1 text-xs font-semibold text-red-600 hover:bg-red-50 disabled:cursor-not-allowed disabled:opacity-40">
                                                    Eliminar
                                                </button>
                                            </div>
                                        </td>
                                    )}
                                </tr>
                            ))}
                        </tbody>
                    </table>
                    {filtrados.length === 0 && <p className="p-4 text-center text-sm text-gray-500">No hay materias registradas.</p>}
                </div>
            </div>
        </div>
    );
}
