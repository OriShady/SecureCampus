"use client";

import { useEffect, useState } from "react";
import { api } from "../services/api";

// Registro de la bitacora tal como lo devuelve el backend.
interface LogActividad {
    id: number;
    fecha: string;
    categoria: string;
    accion: string;
    descripcion: string;
    usuarioId: number | null;
    usuarioNombre: string | null;
    usuarioNumeroControl: string | null;
    usuarioRol: number | null;
    usuarioAfectadoId: number | null;
    usuarioAfectadoNombre: string | null;
    usuarioAfectadoNumeroControl: string | null;
    direccionIp: string | null;
}

interface PaginaLogs {
    total: number;
    pagina: number;
    tamano: number;
    registros: LogActividad[];
}

interface UsuarioResumen {
    id: number;
    numeroControl: string | null;
    nombre: string;
    apellidoPaterno: string;
    rol: number;
}

interface Filtros {
    categoria: string;
    rol: string;
    usuarioId: string;
    desde: string;
    hasta: string;
}

const FILTROS_VACIOS: Filtros = { categoria: "", rol: "", usuarioId: "", desde: "", hasta: "" };
const TAMANO_PAGINA = 50;

const CATEGORIAS = [
    "Acceso", "Seguridad", "Usuario", "Perfil", "Catalogo",
    "Curso", "Inscripcion", "Calificacion", "Documento", "Solicitud",
];

const ROLES = ["Estudiante", "Profesor", "Administrador", "Jefe de Carrera"];

// Colores para identificar rapidamente las acciones sensibles.
const ACCIONES_ALERTA = new Set(["LoginFallido", "CuentaBloqueada", "AccesoDenegado"]);

// Arma la consulta a partir de los filtros.
// Las fechas del formulario son locales; se envian en UTC con su hora limite.
function construirConsulta(filtros: Filtros, pagina: number): string {
    const params = new URLSearchParams({ pagina: String(pagina), tamano: String(TAMANO_PAGINA) });
    if (filtros.categoria) params.set("categoria", filtros.categoria);
    if (filtros.rol) params.set("rol", filtros.rol);
    if (filtros.usuarioId) params.set("usuarioId", filtros.usuarioId);
    if (filtros.desde) params.set("desde", new Date(`${filtros.desde}T00:00:00`).toISOString());
    if (filtros.hasta) params.set("hasta", new Date(`${filtros.hasta}T23:59:59.999`).toISOString());
    return params.toString();
}

// Vista de auditoria: movimientos de todos los actores del sistema.
export default function Auditoria() {
    const [formulario, setFormulario] = useState<Filtros>(FILTROS_VACIOS);
    const [filtros, setFiltros] = useState<Filtros>(FILTROS_VACIOS);
    const [pagina, setPagina] = useState(1);
    const [resultado, setResultado] = useState<PaginaLogs | null>(null);
    const [usuarios, setUsuarios] = useState<UsuarioResumen[]>([]);
    const [cargando, setCargando] = useState(true);
    const [error, setError] = useState("");

    // Carga la lista de usuarios para el filtro por actor.
    useEffect(() => {
        api.get("/usuarios")
            .then((data: UsuarioResumen[]) => setUsuarios(data))
            .catch((err: unknown) => console.error(err));
    }, []);

    // Consulta la bitacora cada vez que cambian los filtros o la pagina.
    useEffect(() => {
        let cancelada = false;

        const cargar = async () => {
            setCargando(true);
            setError("");
            try {
                const data: PaginaLogs = await api.get(`/logsactividad?${construirConsulta(filtros, pagina)}`);
                if (!cancelada) setResultado(data);
            } catch (err) {
                console.error(err);
                if (!cancelada) {
                    setError(err instanceof Error ? err.message : "No se pudo consultar la bitacora.");
                }
            } finally {
                if (!cancelada) setCargando(false);
            }
        };

        cargar();
        return () => {
            cancelada = true;
        };
    }, [filtros, pagina]);

    const aplicarFiltros = (event: React.FormEvent) => {
        event.preventDefault();
        setPagina(1);
        setFiltros({ ...formulario });
    };

    const limpiarFiltros = () => {
        setFormulario(FILTROS_VACIOS);
        setPagina(1);
        setFiltros(FILTROS_VACIOS);
    };

    const actualizar = (campo: keyof Filtros, valor: string) =>
        setFormulario((actual) => ({ ...actual, [campo]: valor }));

    const totalPaginas = resultado ? Math.max(1, Math.ceil(resultado.total / resultado.tamano)) : 1;

    return (
        <section className="mx-auto w-full max-w-7xl space-y-6">
            <header className="rounded-lg border border-gray-200 bg-white p-6 shadow-sm">
                <h2 className="text-xl font-bold text-gray-800">Auditoria y Logs</h2>
                <p className="mt-2 text-gray-600">
                    Historial de movimientos de todos los actores: accesos, cambios de datos, descargas e intentos sin permiso.
                </p>
            </header>

            <form onSubmit={aplicarFiltros} className="grid grid-cols-1 gap-4 rounded-lg border border-gray-200 bg-white p-6 shadow-sm md:grid-cols-3 lg:grid-cols-6">
                <div>
                    <label htmlFor="filtro-categoria" className="mb-1 block text-xs font-semibold text-gray-600">Categoria</label>
                    <select id="filtro-categoria" className="w-full rounded border border-gray-300 bg-slate-50 p-2 text-sm text-gray-800"
                        value={formulario.categoria} onChange={(e) => actualizar("categoria", e.target.value)}>
                        <option value="">Todas</option>
                        {CATEGORIAS.map((c) => <option key={c} value={c}>{c}</option>)}
                    </select>
                </div>
                <div>
                    <label htmlFor="filtro-rol" className="mb-1 block text-xs font-semibold text-gray-600">Rol del actor</label>
                    <select id="filtro-rol" className="w-full rounded border border-gray-300 bg-slate-50 p-2 text-sm text-gray-800"
                        value={formulario.rol} onChange={(e) => actualizar("rol", e.target.value)}>
                        <option value="">Todos</option>
                        {ROLES.map((r, i) => <option key={r} value={i}>{r}</option>)}
                    </select>
                </div>
                <div>
                    <label htmlFor="filtro-usuario" className="mb-1 block text-xs font-semibold text-gray-600">Actor</label>
                    <select id="filtro-usuario" className="w-full rounded border border-gray-300 bg-slate-50 p-2 text-sm text-gray-800"
                        value={formulario.usuarioId} onChange={(e) => actualizar("usuarioId", e.target.value)}>
                        <option value="">Todos</option>
                        {usuarios.map((u) => (
                            <option key={u.id} value={u.id}>{u.numeroControl ?? `ID ${u.id}`} — {u.nombre} {u.apellidoPaterno} ({ROLES[u.rol] ?? "?"})</option>
                        ))}
                    </select>
                </div>
                <div>
                    <label htmlFor="filtro-desde" className="mb-1 block text-xs font-semibold text-gray-600">Desde</label>
                    <input id="filtro-desde" type="date" className="w-full rounded border border-gray-300 bg-slate-50 p-2 text-sm text-gray-800"
                        value={formulario.desde} onChange={(e) => actualizar("desde", e.target.value)} />
                </div>
                <div>
                    <label htmlFor="filtro-hasta" className="mb-1 block text-xs font-semibold text-gray-600">Hasta</label>
                    <input id="filtro-hasta" type="date" className="w-full rounded border border-gray-300 bg-slate-50 p-2 text-sm text-gray-800"
                        value={formulario.hasta} onChange={(e) => actualizar("hasta", e.target.value)} />
                </div>
                <div className="flex items-end gap-2">
                    <button type="submit" className="flex-1 rounded bg-orange-500 px-4 py-2 text-sm font-bold text-white hover:bg-orange-600">
                        Filtrar
                    </button>
                    <button type="button" onClick={limpiarFiltros} className="rounded border border-gray-300 px-3 py-2 text-sm text-gray-600 hover:bg-slate-50">
                        Limpiar
                    </button>
                </div>
            </form>

            {error && <p role="alert" className="rounded border border-red-200 bg-red-50 p-4 text-sm text-red-700">{error}</p>}

            <div className="rounded-lg border border-gray-200 bg-white p-6 shadow-sm">
                <div className="mb-4 flex flex-wrap items-center justify-between gap-4">
                    <p className="text-sm text-gray-600">
                        {cargando ? "Consultando..." : `${resultado?.total ?? 0} movimientos encontrados`}
                    </p>
                    <div className="flex items-center gap-2 text-sm">
                        <button type="button" disabled={cargando || pagina <= 1} onClick={() => setPagina((p) => p - 1)}
                            className="rounded border border-gray-300 px-3 py-1 text-gray-700 disabled:opacity-40">
                            Anterior
                        </button>
                        <span className="text-gray-600">Pagina {pagina} de {totalPaginas}</span>
                        <button type="button" disabled={cargando || pagina >= totalPaginas} onClick={() => setPagina((p) => p + 1)}
                            className="rounded border border-gray-300 px-3 py-1 text-gray-700 disabled:opacity-40">
                            Siguiente
                        </button>
                    </div>
                </div>

                {resultado && resultado.registros.length > 0 ? (
                    <div className="overflow-x-auto">
                        <table className="w-full border-collapse text-left text-sm">
                            <thead>
                                <tr className="bg-blue-900 text-white">
                                    <th className="p-3">Fecha</th>
                                    <th className="p-3">Actor</th>
                                    <th className="p-3">Categoria</th>
                                    <th className="p-3">Accion</th>
                                    <th className="p-3">Descripcion</th>
                                    <th className="p-3">Afectado</th>
                                    <th className="p-3">IP</th>
                                </tr>
                            </thead>
                            <tbody>
                                {resultado.registros.map((log, index) => (
                                    <tr key={log.id} className={index % 2 === 0 ? "bg-slate-50" : "bg-white"}>
                                        <td className="whitespace-nowrap border-b border-gray-200 p-3 text-gray-600">
                                            {new Date(log.fecha).toLocaleString("es-MX", { dateStyle: "short", timeStyle: "medium" })}
                                        </td>
                                        <td className="border-b border-gray-200 p-3">
                                            {log.usuarioNombre ? (
                                                <>
                                                    <span className="font-medium text-gray-800">{log.usuarioNombre}</span>
                                                    <span className="block text-xs text-gray-500">
                                                        {log.usuarioRol !== null ? ROLES[log.usuarioRol] : ""} · {log.usuarioNumeroControl ?? `ID ${log.usuarioId}`}
                                                    </span>
                                                </>
                                            ) : (
                                                <span className="text-gray-400">Sistema / anonimo</span>
                                            )}
                                        </td>
                                        <td className="border-b border-gray-200 p-3 text-gray-700">{log.categoria}</td>
                                        <td className="border-b border-gray-200 p-3">
                                            <span className={`rounded-md px-2 py-1 font-medium ${ACCIONES_ALERTA.has(log.accion)
                                                ? "bg-red-50 text-red-700"
                                                : "bg-blue-50 text-blue-800"}`}>
                                                {log.accion}
                                            </span>
                                        </td>
                                        <td className="border-b border-gray-200 p-3 text-gray-600">{log.descripcion}</td>
                                        <td className="border-b border-gray-200 p-3 text-gray-600">
                                            {log.usuarioAfectadoNombre ? (
                                                <>
                                                    {log.usuarioAfectadoNombre}
                                                    {log.usuarioAfectadoNumeroControl && (
                                                        <span className="block font-mono text-xs text-gray-500">{log.usuarioAfectadoNumeroControl}</span>
                                                    )}
                                                </>
                                            ) : (log.usuarioAfectadoId ? `ID ${log.usuarioAfectadoId}` : "-")}
                                        </td>
                                        <td className="whitespace-nowrap border-b border-gray-200 p-3 font-mono text-xs text-gray-500">
                                            {log.direccionIp ?? "-"}
                                        </td>
                                    </tr>
                                ))}
                            </tbody>
                        </table>
                    </div>
                ) : !cargando && (
                    <p className="rounded border border-dashed border-gray-200 bg-slate-50 p-8 text-center text-sm text-gray-500">
                        No hay movimientos que coincidan con los filtros.
                    </p>
                )}
            </div>
        </section>
    );
}
