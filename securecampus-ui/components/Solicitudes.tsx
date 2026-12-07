"use client";

import { useCallback, useEffect, useState } from "react";
import { api } from "../services/api";

// Solicitud tal como la devuelve el backend.
interface Solicitud {
    id: number;
    folio: string;
    tipo: number;
    estado: number;
    fechaSolicitud: string;
    motivo: string | null;
    estudianteId: number;
    estudianteNumeroControl: string | null;
    estudianteNombre: string;
    carreraId: number;
    carrera: string;
    revisadoPorNombre: string | null;
    revisadoPorNumeroControl: string | null;
    fechaRevision: string | null;
    comentario: string | null;
}

const PENDIENTE = 0;
const APROBADA = 1;

const ESTADOS = [
    { nombre: "Pendiente", clase: "bg-amber-100 text-amber-800" },
    { nombre: "Aprobada", clase: "bg-green-100 text-green-800" },
    { nombre: "Rechazada", clase: "bg-red-100 text-red-700" },
];

const formatearFecha = (fecha: string | null) =>
    fecha ? new Date(fecha).toLocaleString("es-MX", { dateStyle: "short", timeStyle: "short" }) : "—";

function EstadoBadge({ estado }: { estado: number }) {
    const info = ESTADOS[estado] ?? { nombre: "Desconocido", clase: "bg-gray-100 text-gray-700" };
    return <span className={`rounded-full px-3 py-1 text-xs font-bold ${info.clase}`}>{info.nombre}</span>;
}

// Punto de entrada: muestra la vista segun el rol de la sesion.
export default function Solicitudes() {
    const [rol, setRol] = useState<number | null>(null);

    useEffect(() => {
        const data = localStorage.getItem("usuario");
        if (data) {
            // eslint-disable-next-line react-hooks/set-state-in-effect
            setRol(JSON.parse(data).rol);
        }
    }, []);

    if (rol === null) return null;
    if (rol === 0) return <SolicitudesEstudiante />;
    if (rol === 2 || rol === 3) return <RevisionSolicitudes esJefe={rol === 3} />;

    return (
        <p className="rounded border border-red-200 bg-red-50 p-4 text-sm text-red-700">
            Este modulo no esta disponible para tu rol.
        </p>
    );
}

// ---------------------------------------------------------------------------
// Vista del estudiante: solicitar constancia, ver historial y descargar.
// ---------------------------------------------------------------------------
function SolicitudesEstudiante() {
    const [solicitudes, setSolicitudes] = useState<Solicitud[]>([]);
    const [motivo, setMotivo] = useState("");
    const [cargando, setCargando] = useState(true);
    const [enviando, setEnviando] = useState(false);
    const [descargandoId, setDescargandoId] = useState<number | null>(null);
    const [mensaje, setMensaje] = useState({ texto: "", tipo: "" });

    const cargar = useCallback(async () => {
        try {
            setSolicitudes(await api.get("/solicitudes/mias"));
        } catch (error) {
            setMensaje({ texto: error instanceof Error ? error.message : "No se pudo cargar tu historial.", tipo: "error" });
        } finally {
            setCargando(false);
        }
    }, []);

    useEffect(() => {
        // eslint-disable-next-line react-hooks/set-state-in-effect
        cargar();
    }, [cargar]);

    const tienePendiente = solicitudes.some((s) => s.estado === PENDIENTE);

    const enviar = async (event: React.FormEvent) => {
        event.preventDefault();
        setEnviando(true);
        setMensaje({ texto: "", tipo: "" });
        try {
            const nueva: Solicitud = await api.post("/solicitudes", { tipo: 0, motivo: motivo.trim() || null });
            setSolicitudes((actuales) => [nueva, ...actuales]);
            setMotivo("");
            setMensaje({ texto: `Solicitud ${nueva.folio} enviada. Tu jefe de carrera la revisara.`, tipo: "exito" });
        } catch (error) {
            setMensaje({ texto: error instanceof Error ? error.message : "No se pudo enviar la solicitud.", tipo: "error" });
        } finally {
            setEnviando(false);
        }
    };

    const descargar = async (solicitud: Solicitud) => {
        setDescargandoId(solicitud.id);
        setMensaje({ texto: "", tipo: "" });
        try {
            const contenido = await api.download(`/solicitudes/${solicitud.id}/constancia`);
            const url = URL.createObjectURL(contenido);
            const enlace = document.createElement("a");
            enlace.href = url;
            enlace.download = `Constancia_${solicitud.estudianteNumeroControl ?? solicitud.estudianteId}_${solicitud.folio}.pdf`;
            document.body.appendChild(enlace);
            enlace.click();
            enlace.remove();
            URL.revokeObjectURL(url);
        } catch (error) {
            setMensaje({ texto: error instanceof Error ? error.message : "No se pudo descargar la constancia.", tipo: "error" });
        } finally {
            setDescargandoId(null);
        }
    };

    return (
        <section className="mx-auto w-full max-w-5xl space-y-6">
            <header className="rounded-lg border border-gray-200 bg-white p-6 shadow-sm">
                <h2 className="text-xl font-bold text-gray-800">Solicitudes</h2>
                <p className="mt-2 text-gray-600">
                    La constancia de inscripcion requiere la autorizacion de tu jefe de carrera.
                    Una vez aprobada, puedes descargarla las veces que necesites. El kardex se descarga directamente en Documentos.
                </p>
            </header>

            {mensaje.texto && (
                <p role="alert" className={`rounded border p-4 text-sm ${mensaje.tipo === "exito"
                    ? "border-green-200 bg-green-50 text-green-700"
                    : "border-red-200 bg-red-50 text-red-700"}`}>
                    {mensaje.texto}
                </p>
            )}

            <form onSubmit={enviar} className="rounded-lg border border-gray-200 bg-white p-6 shadow-sm">
                <h3 className="mb-3 text-lg font-bold text-blue-900">Solicitar constancia de inscripcion</h3>
                <label htmlFor="motivo" className="mb-1 block text-sm font-semibold text-gray-700">
                    Motivo (opcional)
                </label>
                <textarea
                    id="motivo"
                    rows={2}
                    maxLength={300}
                    placeholder="Ej. Tramite de beca, seguro social, transporte..."
                    className="w-full rounded border border-gray-300 bg-slate-50 p-2 text-sm text-gray-800 focus:border-orange-500 focus:outline-none"
                    value={motivo}
                    onChange={(e) => setMotivo(e.target.value)}
                    disabled={enviando || tienePendiente}
                />
                <div className="mt-3 flex flex-wrap items-center justify-between gap-3">
                    <p className="text-xs text-gray-500">
                        {tienePendiente
                            ? "Ya tienes una solicitud en revision. Espera la respuesta de tu jefe de carrera."
                            : "Solo los estudiantes activos pueden solicitarla."}
                    </p>
                    <button
                        type="submit"
                        disabled={enviando || tienePendiente || cargando}
                        className="rounded bg-orange-500 px-4 py-2 text-sm font-bold text-white hover:bg-orange-600 disabled:cursor-not-allowed disabled:opacity-50"
                    >
                        {enviando ? "Enviando..." : "Enviar solicitud"}
                    </button>
                </div>
            </form>

            <div className="rounded-lg border border-gray-200 bg-white p-6 shadow-sm">
                <h3 className="mb-4 text-lg font-bold text-blue-900">Historial</h3>
                {cargando ? (
                    <p className="py-6 text-center text-sm text-gray-500">Cargando...</p>
                ) : solicitudes.length === 0 ? (
                    <p className="rounded border border-dashed border-gray-200 bg-slate-50 p-8 text-center text-sm text-gray-500">
                        Aun no has realizado solicitudes.
                    </p>
                ) : (
                    <div className="overflow-x-auto">
                        <table className="w-full border-collapse text-left text-sm">
                            <thead>
                                <tr className="bg-blue-900 text-white">
                                    <th className="p-3">Folio</th>
                                    <th className="p-3">Solicitada</th>
                                    <th className="p-3">Estado</th>
                                    <th className="p-3">Respuesta del jefe</th>
                                    <th className="p-3 text-right">Constancia</th>
                                </tr>
                            </thead>
                            <tbody>
                                {solicitudes.map((s, index) => (
                                    <tr key={s.id} className={index % 2 === 0 ? "bg-slate-50" : "bg-white"}>
                                        <td className="border-b border-gray-200 p-3 font-mono text-gray-700">{s.folio}</td>
                                        <td className="border-b border-gray-200 p-3 text-gray-600">
                                            {formatearFecha(s.fechaSolicitud)}
                                            {s.motivo && <span className="block text-xs text-gray-500">{s.motivo}</span>}
                                        </td>
                                        <td className="border-b border-gray-200 p-3"><EstadoBadge estado={s.estado} /></td>
                                        <td className="border-b border-gray-200 p-3 text-gray-600">
                                            {s.revisadoPorNombre ? (
                                                <>
                                                    <span className="font-medium text-gray-800">{s.revisadoPorNombre}</span>
                                                    <span className="block text-xs text-gray-500">{formatearFecha(s.fechaRevision)}</span>
                                                    {s.comentario && <span className="block text-xs italic text-gray-600">&ldquo;{s.comentario}&rdquo;</span>}
                                                </>
                                            ) : "En revision"}
                                        </td>
                                        <td className="border-b border-gray-200 p-3 text-right">
                                            {s.estado === APROBADA ? (
                                                <button
                                                    type="button"
                                                    onClick={() => descargar(s)}
                                                    disabled={descargandoId === s.id}
                                                    className="rounded bg-blue-900 px-3 py-1.5 text-xs font-semibold text-white hover:bg-blue-800 disabled:opacity-50"
                                                >
                                                    {descargandoId === s.id ? "Descargando..." : "Descargar"}
                                                </button>
                                            ) : <span className="text-xs text-gray-400">—</span>}
                                        </td>
                                    </tr>
                                ))}
                            </tbody>
                        </table>
                    </div>
                )}
            </div>
        </section>
    );
}

// ---------------------------------------------------------------------------
// Vista del jefe de carrera (revisa) y del administrador (solo consulta).
// ---------------------------------------------------------------------------
function RevisionSolicitudes({ esJefe }: { esJefe: boolean }) {
    const [solicitudes, setSolicitudes] = useState<Solicitud[]>([]);
    const [estado, setEstado] = useState(esJefe ? String(PENDIENTE) : "");
    const [busqueda, setBusqueda] = useState("");
    const [cargando, setCargando] = useState(true);
    const [procesandoId, setProcesandoId] = useState<number | null>(null);
    const [rechazandoId, setRechazandoId] = useState<number | null>(null);
    const [comentario, setComentario] = useState("");
    const [error, setError] = useState("");
    const [mensaje, setMensaje] = useState("");

    const cargar = useCallback(async (filtroEstado: string) => {
        setCargando(true);
        setError("");
        try {
            const consulta = filtroEstado === "" ? "" : `?estado=${filtroEstado}`;
            setSolicitudes(await api.get(`/solicitudes${consulta}`));
        } catch (err) {
            setSolicitudes([]);
            setError(err instanceof Error ? err.message : "No se pudieron cargar las solicitudes.");
        } finally {
            setCargando(false);
        }
    }, []);

    useEffect(() => {
        // eslint-disable-next-line react-hooks/set-state-in-effect
        cargar(estado);
    }, [cargar, estado]);

    const revisar = async (solicitud: Solicitud, aprobar: boolean) => {
        setProcesandoId(solicitud.id);
        setError("");
        setMensaje("");
        try {
            if (aprobar) {
                await api.put(`/solicitudes/${solicitud.id}/aprobar`, {});
            } else {
                await api.put(`/solicitudes/${solicitud.id}/rechazar`, { comentario: comentario.trim() });
            }
            setMensaje(`Solicitud ${solicitud.folio} ${aprobar ? "aprobada" : "rechazada"}.`);
            setRechazandoId(null);
            setComentario("");
            await cargar(estado);
        } catch (err) {
            setError(err instanceof Error ? err.message : "No se pudo registrar la revision.");
        } finally {
            setProcesandoId(null);
        }
    };

    const termino = busqueda.trim().toLocaleLowerCase("es");
    const filtradas = solicitudes.filter((s) =>
        `${s.estudianteNumeroControl ?? ""} ${s.estudianteNombre} ${s.folio}`.toLocaleLowerCase("es").includes(termino)
    );

    return (
        <section className="mx-auto w-full max-w-7xl space-y-6">
            <header className="rounded-lg border border-gray-200 bg-white p-6 shadow-sm">
                <h2 className="text-xl font-bold text-gray-800">Solicitudes de constancia</h2>
                <p className="mt-2 text-gray-600">
                    {esJefe
                        ? "Aprueba o rechaza las constancias de inscripcion de los alumnos de tu carrera."
                        : "Consulta las solicitudes de todas las carreras. La autorizacion corresponde al jefe de cada carrera."}
                </p>
            </header>

            <div className="flex flex-wrap items-end gap-4 rounded-lg border border-gray-200 bg-white p-6 shadow-sm">
                <div>
                    <label htmlFor="filtro-estado" className="mb-1 block text-xs font-semibold text-gray-600">Estado</label>
                    <select id="filtro-estado" className="rounded border border-gray-300 bg-slate-50 p-2 text-sm text-gray-800"
                        value={estado} onChange={(e) => setEstado(e.target.value)}>
                        <option value="">Todas</option>
                        {ESTADOS.map((e, i) => <option key={e.nombre} value={i}>{e.nombre}</option>)}
                    </select>
                </div>
                <div className="flex-1">
                    <label htmlFor="buscar-solicitud" className="mb-1 block text-xs font-semibold text-gray-600">Buscar</label>
                    <input id="buscar-solicitud" type="search" placeholder="No. de control, nombre o folio..."
                        className="w-full rounded border border-gray-300 bg-slate-50 p-2 text-sm text-gray-800"
                        value={busqueda} onChange={(e) => setBusqueda(e.target.value)} />
                </div>
            </div>

            {error && <p role="alert" className="rounded border border-red-200 bg-red-50 p-4 text-sm text-red-700">{error}</p>}
            {mensaje && <p className="rounded border border-green-200 bg-green-50 p-4 text-sm text-green-700">{mensaje}</p>}

            <div className="rounded-lg border border-gray-200 bg-white p-6 shadow-sm">
                {cargando ? (
                    <p className="py-6 text-center text-sm text-gray-500">Cargando...</p>
                ) : filtradas.length === 0 ? (
                    <p className="rounded border border-dashed border-gray-200 bg-slate-50 p-8 text-center text-sm text-gray-500">
                        No hay solicitudes que mostrar.
                    </p>
                ) : (
                    <div className="overflow-x-auto">
                        <table className="w-full border-collapse text-left text-sm">
                            <thead>
                                <tr className="bg-blue-900 text-white">
                                    <th className="p-3">Folio</th>
                                    <th className="p-3">Alumno</th>
                                    {!esJefe && <th className="p-3">Carrera</th>}
                                    <th className="p-3">Solicitada</th>
                                    <th className="p-3">Estado</th>
                                    <th className="p-3">Revision</th>
                                    {esJefe && <th className="p-3 text-right">Acciones</th>}
                                </tr>
                            </thead>
                            <tbody>
                                {filtradas.map((s, index) => (
                                    <tr key={s.id} className={`align-top ${index % 2 === 0 ? "bg-slate-50" : "bg-white"}`}>
                                        <td className="border-b border-gray-200 p-3 font-mono text-gray-700">{s.folio}</td>
                                        <td className="border-b border-gray-200 p-3">
                                            <span className="font-mono text-xs text-gray-500">{s.estudianteNumeroControl ?? `ID ${s.estudianteId}`}</span>
                                            <span className="block font-medium text-gray-800">{s.estudianteNombre}</span>
                                        </td>
                                        {!esJefe && <td className="border-b border-gray-200 p-3 text-gray-600">{s.carrera}</td>}
                                        <td className="border-b border-gray-200 p-3 text-gray-600">
                                            {formatearFecha(s.fechaSolicitud)}
                                            {s.motivo && <span className="block text-xs text-gray-500">{s.motivo}</span>}
                                        </td>
                                        <td className="border-b border-gray-200 p-3"><EstadoBadge estado={s.estado} /></td>
                                        <td className="border-b border-gray-200 p-3 text-gray-600">
                                            {s.revisadoPorNombre ? (
                                                <>
                                                    <span>{s.revisadoPorNombre}</span>
                                                    <span className="block text-xs text-gray-500">{formatearFecha(s.fechaRevision)}</span>
                                                    {s.comentario && <span className="block text-xs italic">&ldquo;{s.comentario}&rdquo;</span>}
                                                </>
                                            ) : "—"}
                                        </td>
                                        {esJefe && (
                                            <td className="border-b border-gray-200 p-3 text-right">
                                                {s.estado === PENDIENTE && (
                                                    rechazandoId === s.id ? (
                                                        <div className="ml-auto flex max-w-xs flex-col gap-2">
                                                            <input
                                                                type="text"
                                                                autoFocus
                                                                maxLength={300}
                                                                placeholder="Motivo del rechazo..."
                                                                className="rounded border border-gray-300 p-2 text-xs"
                                                                value={comentario}
                                                                onChange={(e) => setComentario(e.target.value)}
                                                            />
                                                            <div className="flex justify-end gap-2">
                                                                <button type="button" onClick={() => { setRechazandoId(null); setComentario(""); }}
                                                                    className="rounded border border-gray-300 px-2 py-1 text-xs text-gray-600">
                                                                    Cancelar
                                                                </button>
                                                                <button type="button" onClick={() => revisar(s, false)}
                                                                    disabled={procesandoId === s.id || comentario.trim().length < 5}
                                                                    className="rounded bg-red-600 px-2 py-1 text-xs font-semibold text-white disabled:opacity-50">
                                                                    Confirmar rechazo
                                                                </button>
                                                            </div>
                                                        </div>
                                                    ) : (
                                                        <div className="flex justify-end gap-2">
                                                            <button type="button" onClick={() => revisar(s, true)}
                                                                disabled={procesandoId === s.id}
                                                                className="rounded bg-green-600 px-3 py-1.5 text-xs font-semibold text-white hover:bg-green-700 disabled:opacity-50">
                                                                Aprobar
                                                            </button>
                                                            <button type="button" onClick={() => { setRechazandoId(s.id); setComentario(""); }}
                                                                disabled={procesandoId === s.id}
                                                                className="rounded border border-red-300 px-3 py-1.5 text-xs font-semibold text-red-600 hover:bg-red-50 disabled:opacity-50">
                                                                Rechazar
                                                            </button>
                                                        </div>
                                                    )
                                                )}
                                            </td>
                                        )}
                                    </tr>
                                ))}
                            </tbody>
                        </table>
                    </div>
                )}
            </div>
        </section>
    );
}
