"use client";

import Link from "next/link";
import { useCallback, useEffect, useState } from "react";
import { Download, FileText, ShieldCheck } from "lucide-react";
import { api } from "../services/api";
import {
    nombreTipoConstancia,
    Solicitud,
    SOLICITUD_APROBADA,
    SOLICITUD_PENDIENTE,
    TIPOS_CONSTANCIA,
} from "../interfaces/Solicitud";

// Documentos que el alumno cargo antes de que se quitara la carga.
interface DocumentoCargado {
    id: number;
    nombreArchivo: string;
    fechaCarga: string;
}

// Resumen academico que se muestra en la tarjeta del kardex.
interface ResumenAcademico {
    numeroControl: string;
    estadoAcademico: number;
    promedioGeneral: number | null;
    creditosAcumulados: number;
    ultimaActualizacion: string | null;
}

const ACTIVO = 0;

const formatearFecha = (fecha: string | null) =>
    fecha ? new Date(fecha).toLocaleDateString("es-MX", { day: "2-digit", month: "short", year: "numeric" }) : "—";

// Descarga un archivo recibido como Blob.
function guardarArchivo(contenido: Blob, nombre: string) {
    const url = URL.createObjectURL(contenido);
    const enlace = document.createElement("a");
    enlace.href = url;
    enlace.download = nombre;
    document.body.appendChild(enlace);
    enlace.click();
    enlace.remove();
    URL.revokeObjectURL(url);
}

export default function DocumentosList() {
    const [estudianteId, setEstudianteId] = useState<number | null>(null);
    const [resumen, setResumen] = useState<ResumenAcademico | null>(null);
    const [solicitudes, setSolicitudes] = useState<Solicitud[]>([]);
    const [documentos, setDocumentos] = useState<DocumentoCargado[]>([]);
    const [tipo, setTipo] = useState(TIPOS_CONSTANCIA[0].valor);
    const [cargando, setCargando] = useState(true);
    const [enviando, setEnviando] = useState(false);
    const [descargando, setDescargando] = useState<string | null>(null);
    const [mensaje, setMensaje] = useState({ texto: "", tipo: "" });

    const cargar = useCallback(async () => {
        const sesion = localStorage.getItem("usuario");
        const usuario = sesion ? JSON.parse(sesion) : null;
        if (!usuario || usuario.rol !== 0) {
            setMensaje({ texto: "Este modulo es exclusivo para estudiantes.", tipo: "error" });
            setCargando(false);
            return;
        }
        setEstudianteId(usuario.id);

        const [perfil, mias, cargados] = await Promise.allSettled([
            api.get("/perfilesestudiantes/mio/academico"),
            api.get("/solicitudes/mias"),
            api.get(`/documentos/estudiante/${usuario.id}`),
        ]);

        if (perfil.status === "fulfilled") setResumen(perfil.value);
        if (mias.status === "fulfilled") setSolicitudes(mias.value);
        if (cargados.status === "fulfilled") setDocumentos(cargados.value);
        if (mias.status === "rejected") {
            setMensaje({ texto: "No se pudieron cargar tus constancias.", tipo: "error" });
        }
        setCargando(false);
    }, []);

    useEffect(() => {
        // eslint-disable-next-line react-hooks/set-state-in-effect
        cargar();
    }, [cargar]);

    const error = (e: unknown, alterno: string) =>
        setMensaje({ texto: e instanceof Error ? e.message : alterno, tipo: "error" });

    const descargarKardex = async () => {
        if (estudianteId === null) return;
        setDescargando("kardex");
        setMensaje({ texto: "", tipo: "" });
        try {
            const contenido = await api.download(`/documentos/estudiante/${estudianteId}/kardex`);
            guardarArchivo(contenido, `Kardex_${resumen?.numeroControl ?? estudianteId}.pdf`);
        } catch (e) {
            error(e, "No se pudo descargar el kardex.");
        } finally {
            setDescargando(null);
        }
    };

    const descargarConstancia = async (solicitud: Solicitud) => {
        setDescargando(solicitud.folio);
        setMensaje({ texto: "", tipo: "" });
        try {
            const contenido = await api.download(`/solicitudes/${solicitud.id}/constancia`);
            guardarArchivo(contenido, `Constancia_${solicitud.estudianteNumeroControl ?? solicitud.estudianteId}_${solicitud.folio}.pdf`);
        } catch (e) {
            error(e, "No se pudo descargar la constancia.");
        } finally {
            setDescargando(null);
        }
    };

    const descargarCargado = async (documento: DocumentoCargado) => {
        if (estudianteId === null) return;
        setDescargando(`doc-${documento.id}`);
        setMensaje({ texto: "", tipo: "" });
        try {
            const contenido = await api.download(`/documentos/estudiante/${estudianteId}/${documento.id}/descargar`);
            guardarArchivo(contenido, documento.nombreArchivo);
        } catch (e) {
            error(e, "No se pudo descargar el documento.");
        } finally {
            setDescargando(null);
        }
    };

    const solicitar = async () => {
        setEnviando(true);
        setMensaje({ texto: "", tipo: "" });
        try {
            const nueva: Solicitud = await api.post("/solicitudes", { tipo, motivo: null });
            setSolicitudes((actuales) => [nueva, ...actuales]);
            setMensaje({
                texto: `Solicitud ${nueva.folio} enviada. Cuando tu jefe de carrera la apruebe, la constancia aparecera en la tabla de abajo.`,
                tipo: "exito",
            });
        } catch (e) {
            error(e, "No se pudo enviar la solicitud.");
        } finally {
            setEnviando(false);
        }
    };

    const tipoElegido = TIPOS_CONSTANCIA.find((t) => t.valor === tipo) ?? TIPOS_CONSTANCIA[0];
    const pendiente = solicitudes.find((s) => s.tipo === tipo && s.estado === SOLICITUD_PENDIENTE);
    const inactivo = resumen !== null && resumen.estadoAcademico !== ACTIVO;
    const aprobadas = solicitudes
        .filter((s) => s.estado === SOLICITUD_APROBADA)
        .sort((a, b) => (b.fechaRevision ?? "").localeCompare(a.fechaRevision ?? ""));

    const promedio = resumen?.promedioGeneral == null
        ? "—"
        : resumen.promedioGeneral.toLocaleString("es-MX", { maximumFractionDigits: 2 });

    return (
        <div className="mx-auto max-w-5xl space-y-8">
            <header>
                <h1 className="text-3xl font-bold text-gray-900">Documentos</h1>
                <p className="mt-1 text-sm text-gray-600">
                    Descarga tu kardex academico oficial o solicita una constancia de estudios.
                </p>
            </header>

            {mensaje.texto && (
                <p role={mensaje.tipo === "error" ? "alert" : "status"}
                    className={`rounded-lg border-l-4 p-3 text-sm ${mensaje.tipo === "exito"
                        ? "border-green-500 bg-green-50 text-green-700"
                        : "border-red-500 bg-red-50 text-red-700"}`}>
                    {mensaje.texto}
                </p>
            )}

            <div className="grid gap-6 md:grid-cols-2">
                {/* Kardex: se genera al momento con los datos vigentes */}
                <section className="flex flex-col rounded-xl border border-gray-200 bg-white p-6 shadow-sm">
                    <div className="flex items-start justify-between gap-4">
                        <div>
                            <h2 className="text-lg font-bold text-gray-900">Kardex academico oficial</h2>
                            <p className="text-xs text-gray-500">Documento PDF generado con tus datos vigentes</p>
                        </div>
                        <span className="rounded-lg bg-blue-50 p-2.5 text-blue-900"><FileText size={20} /></span>
                    </div>
                    <p className="mt-4 text-sm leading-relaxed text-gray-700">
                        Reune tu historial completo de materias cursadas, calificaciones parciales y finales,
                        y tu promedio general a la fecha.
                    </p>
                    <dl className="mt-4 grid grid-cols-2 gap-4 rounded-lg bg-slate-50 p-4">
                        <div>
                            <dt className="text-xs font-semibold text-gray-600">Ultima actualizacion</dt>
                            <dd className="mt-1 text-sm text-gray-900">
                                {cargando ? "..." : resumen?.ultimaActualizacion ? formatearFecha(resumen.ultimaActualizacion) : "Sin movimientos"}
                            </dd>
                        </div>
                        <div>
                            <dt className="text-xs font-semibold text-gray-600">Promedio / Creditos</dt>
                            <dd className="mt-1 font-mono text-sm text-gray-900">
                                {cargando ? "..." : `${promedio} · ${resumen?.creditosAcumulados ?? 0} cr.`}
                            </dd>
                        </div>
                    </dl>
                    <div className="mt-auto flex flex-wrap items-center justify-between gap-3 border-t border-gray-200 pt-5">
                        <span className="text-xs text-gray-600">Descarga inmediata · Sin costo</span>
                        <button
                            type="button"
                            onClick={descargarKardex}
                            disabled={estudianteId === null || descargando === "kardex"}
                            className="inline-flex items-center gap-2 rounded-lg bg-blue-900 px-5 py-2.5 text-sm font-semibold text-white hover:bg-blue-800 disabled:cursor-not-allowed disabled:opacity-50"
                        >
                            <Download size={16} />
                            {descargando === "kardex" ? "Descargando..." : "Descargar kardex"}
                        </button>
                    </div>
                </section>

                {/* Constancias: requieren autorizacion del jefe de carrera */}
                <section className="flex flex-col rounded-xl border border-gray-200 bg-white p-6 shadow-sm">
                    <div className="flex items-start justify-between gap-4">
                        <div>
                            <h2 className="text-lg font-bold text-gray-900">Solicitar constancia</h2>
                            <p className="text-xs text-gray-500">Emision autorizada por tu jefe de carrera</p>
                        </div>
                        <span className="rounded-lg bg-orange-100 p-2.5 text-orange-700"><ShieldCheck size={20} /></span>
                    </div>
                    <label htmlFor="tipo-constancia" className="mt-4 block text-xs font-semibold text-gray-700">
                        Tipo de constancia
                    </label>
                    <select
                        id="tipo-constancia"
                        value={tipo}
                        onChange={(e) => setTipo(Number(e.target.value))}
                        disabled={enviando}
                        className="mt-2 w-full rounded-lg border border-gray-300 bg-white px-3 py-2.5 text-sm text-gray-800 focus:border-orange-500 focus:outline-none focus:ring-2 focus:ring-orange-100"
                    >
                        {TIPOS_CONSTANCIA.map((t) => (
                            <option key={t.valor} value={t.valor}>{t.nombre}</option>
                        ))}
                    </select>
                    <p className="mt-3 text-xs leading-relaxed text-gray-600">{tipoElegido.descripcion}</p>
                    {pendiente && (
                        <p className="mt-3 rounded-lg bg-orange-50 p-3 text-xs text-orange-800">
                            Ya tienes esta solicitud en revision (<span className="font-mono">{pendiente.folio}</span>).
                            Espera la respuesta de tu jefe de carrera.
                        </p>
                    )}
                    {inactivo && (
                        <p className="mt-3 rounded-lg bg-red-50 p-3 text-xs text-red-700">
                            Solo los estudiantes activos pueden solicitar constancias.
                        </p>
                    )}
                    <div className="mt-auto flex flex-wrap items-center justify-between gap-3 border-t border-gray-200 pt-5">
                        <button
                            type="button"
                            onClick={solicitar}
                            disabled={cargando || enviando || !!pendiente || inactivo}
                            className="rounded-lg bg-orange-600 px-5 py-2.5 text-sm font-semibold text-white hover:bg-orange-700 disabled:cursor-not-allowed disabled:opacity-50"
                        >
                            {enviando ? "Enviando..." : "Solicitar constancia"}
                        </button>
                        <Link href="/dashboard/solicitudes" className="text-xs font-semibold text-blue-900 hover:text-orange-600">
                            Ver mis solicitudes
                        </Link>
                    </div>
                </section>
            </div>

            {/* Constancias aprobadas, con su folio */}
            <section className="space-y-4">
                <h2 className="text-xl font-bold text-gray-900">Documentos disponibles para descarga</h2>
                <div className="overflow-x-auto rounded-xl border border-gray-200 bg-white shadow-sm">
                    <table className="w-full text-left text-sm">
                        <thead className="bg-slate-50 text-xs font-semibold text-gray-600">
                            <tr>
                                <th className="px-5 py-3">Documento</th>
                                <th className="px-5 py-3">Folio</th>
                                <th className="px-5 py-3">Fecha de emision</th>
                                <th className="px-5 py-3 text-right">Accion</th>
                            </tr>
                        </thead>
                        <tbody>
                            {cargando ? (
                                <tr><td colSpan={4} className="px-5 py-8 text-center text-gray-500">Cargando...</td></tr>
                            ) : aprobadas.length === 0 ? (
                                <tr>
                                    <td colSpan={4} className="px-5 py-8 text-center text-gray-500">
                                        Aun no tienes constancias aprobadas. Cuando tu jefe de carrera apruebe una solicitud, aparecera aqui.
                                    </td>
                                </tr>
                            ) : aprobadas.map((s) => (
                                <tr key={s.id} className="border-t border-gray-200">
                                    <td className="px-5 py-3.5 text-gray-900">{nombreTipoConstancia(s.tipo)}</td>
                                    <td className="whitespace-nowrap px-5 py-3.5 font-mono text-xs text-gray-700">{s.folio}</td>
                                    <td className="whitespace-nowrap px-5 py-3.5 text-gray-700">{formatearFecha(s.fechaRevision)}</td>
                                    <td className="px-5 py-3.5 text-right">
                                        <button
                                            type="button"
                                            onClick={() => descargarConstancia(s)}
                                            disabled={descargando !== null}
                                            className="inline-flex items-center gap-1.5 whitespace-nowrap rounded-lg bg-blue-50 px-3 py-1.5 text-xs font-semibold text-blue-900 hover:bg-blue-100 disabled:opacity-50"
                                        >
                                            <Download size={14} />
                                            {descargando === s.folio ? "Descargando..." : "Descargar PDF"}
                                        </button>
                                    </td>
                                </tr>
                            ))}
                        </tbody>
                    </table>
                </div>
            </section>

            {/* La carga de documentos ya no esta disponible; solo se muestran
                los que se registraron antes, si existen. */}
            {documentos.length > 0 && (
                <section className="space-y-4">
                    <h2 className="text-xl font-bold text-gray-900">Documentos cargados anteriormente</h2>
                    <ul className="divide-y divide-gray-200 rounded-xl border border-gray-200 bg-white shadow-sm">
                        {documentos.map((documento) => (
                            <li key={documento.id} className="flex flex-col justify-between gap-3 px-5 py-3.5 sm:flex-row sm:items-center">
                                <div>
                                    <p className="text-sm text-gray-900">{documento.nombreArchivo}</p>
                                    <p className="text-xs text-gray-500">Cargado el {formatearFecha(documento.fechaCarga)}</p>
                                </div>
                                <button
                                    type="button"
                                    onClick={() => descargarCargado(documento)}
                                    disabled={descargando !== null}
                                    className="inline-flex items-center gap-1.5 self-start rounded-lg bg-blue-50 px-3 py-1.5 text-xs font-semibold text-blue-900 hover:bg-blue-100 disabled:opacity-50 sm:self-auto"
                                >
                                    <Download size={14} />
                                    {descargando === `doc-${documento.id}` ? "Descargando..." : "Descargar"}
                                </button>
                            </li>
                        ))}
                    </ul>
                </section>
            )}
        </div>
    );
}
