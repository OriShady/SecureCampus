"use client";

import { useCallback, useEffect, useState } from "react";
import { api } from "../services/api";
import ConfirmarOperacion from "./ConfirmarOperacion";

// Cuenta tal como la devuelve GET /usuarios.
interface Cuenta {
    id: number;
    numeroControl: string | null;
    nombre: string;
    apellidoPaterno: string;
    apellidoMaterno: string;
    correo: string;
    rol: number;
    activo: boolean;
    bloqueado: boolean;
    bloqueadoHasta: string | null;
    intentosFallidos: number;
    debeCambiarPassword: boolean;
}

// Solicitud de recuperacion de acceso.
interface Recuperacion {
    id: number;
    usuarioId: number;
    numeroControl: string | null;
    nombre: string;
    rol: number;
    usuarioActivo: boolean;
    fechaSolicitud: string;
    estado: number;
    atendidaPorNombre: string | null;
    fechaAtencion: string | null;
    comentario: string | null;
}

type TipoOperacion = "restablecer" | "desbloquear" | "baja" | "reactivar" | "descartar";

interface Operacion {
    tipo: TipoOperacion;
    usuarioId: number;
    etiqueta: string;
    recuperacionId?: number;
}

interface PasswordTemporal {
    etiqueta: string;
    correo: string;
    passwordTemporal: string;
}

const ROLES = ["Estudiante", "Profesor", "Administrador", "Jefe de Carrera"];
const ESTADOS_RECUPERACION = ["Pendiente", "Atendida", "Descartada"];
const ADMINISTRADOR = 2;

type Filtro = "todas" | "bloqueadas" | "baja" | "temporal";

const formatoFecha = (valor: string) =>
    new Date(valor).toLocaleString("es-MX", { dateStyle: "short", timeStyle: "short" });

const formatoHora = (valor: string) =>
    new Date(valor).toLocaleTimeString("es-MX", { hour: "2-digit", minute: "2-digit" });

const nombreCompleto = (c: Cuenta) =>
    [c.nombre, c.apellidoPaterno, c.apellidoMaterno].filter(Boolean).join(" ");

// Textos del modal para cada operacion.
const TEXTOS: Record<TipoOperacion, { titulo: string; descripcion: (etiqueta: string) => string; boton: string; peligrosa?: boolean }> = {
    restablecer: {
        titulo: "Restablecer contrasena",
        descripcion: (e) => `Se generara una contrasena temporal para ${e}. Al iniciar sesion debera cambiarla. Sus sesiones abiertas quedaran limitadas al cambio de contrasena.`,
        boton: "Generar contrasena temporal",
    },
    desbloquear: {
        titulo: "Desbloquear cuenta",
        descripcion: (e) => `Se quitara el bloqueo por intentos fallidos de ${e}.`,
        boton: "Desbloquear",
    },
    baja: {
        titulo: "Dar de baja la cuenta",
        descripcion: (e) => `${e} no podra iniciar sesion y sus sesiones abiertas dejaran de funcionar.`,
        boton: "Dar de baja",
        peligrosa: true,
    },
    reactivar: {
        titulo: "Reactivar cuenta",
        descripcion: (e) => `${e} podra volver a iniciar sesion.`,
        boton: "Reactivar",
    },
    descartar: {
        titulo: "Descartar solicitud de recuperacion",
        descripcion: (e) => `La solicitud de ${e} se cerrara sin generar una contrasena (por ejemplo, si el titular no la reconoce).`,
        boton: "Descartar",
        peligrosa: true,
    },
};

// Administracion del estado de las cuentas y de las solicitudes de recuperacion.
export default function CuentasAdmin() {
    const [cuentas, setCuentas] = useState<Cuenta[]>([]);
    const [recuperaciones, setRecuperaciones] = useState<Recuperacion[]>([]);
    const [verHistorial, setVerHistorial] = useState(false);
    const [cargando, setCargando] = useState(true);
    const [error, setError] = useState("");
    const [exito, setExito] = useState("");
    const [busqueda, setBusqueda] = useState("");
    const [filtro, setFiltro] = useState<Filtro>("todas");
    const [operacion, setOperacion] = useState<Operacion | null>(null);
    const [temporal, setTemporal] = useState<PasswordTemporal | null>(null);
    const [copiado, setCopiado] = useState(false);
    const [miId, setMiId] = useState<number | null>(null);

    useEffect(() => {
        const data = localStorage.getItem("usuario");
        if (data) {
            // eslint-disable-next-line react-hooks/set-state-in-effect
            setMiId(JSON.parse(data).id ?? null);
        }
    }, []);

    const cargar = useCallback(async (historial: boolean) => {
        setError("");
        try {
            const [listaCuentas, listaRecuperaciones] = await Promise.all([
                api.get("/usuarios"),
                api.get(historial ? "/recuperaciones" : "/recuperaciones?estado=0"),
            ]);
            setCuentas(listaCuentas);
            setRecuperaciones(listaRecuperaciones);
        } catch (err) {
            setError(err instanceof Error ? err.message : "No se pudieron cargar las cuentas.");
        } finally {
            setCargando(false);
        }
    }, []);

    useEffect(() => {
        // eslint-disable-next-line react-hooks/set-state-in-effect
        cargar(verHistorial);
    }, [cargar, verHistorial]);

    const abrir = (tipo: TipoOperacion, usuarioId: number, etiqueta: string, recuperacionId?: number) => {
        setExito("");
        setOperacion({ tipo, usuarioId, etiqueta, recuperacionId });
    };

    // Ejecuta la operacion confirmada; los errores los muestra el modal.
    const ejecutar = async ({ passwordAdmin, motivo }: { passwordAdmin: string; motivo: string }) => {
        if (!operacion) return;
        const { tipo, usuarioId, etiqueta, recuperacionId } = operacion;

        if (tipo === "restablecer") {
            const respuesta = await api.post(`/usuarios/${usuarioId}/restablecer-password`, { passwordAdmin, motivo });
            setTemporal({ etiqueta, correo: respuesta.correo, passwordTemporal: respuesta.passwordTemporal });
            setCopiado(false);
        } else if (tipo === "descartar") {
            const respuesta = await api.put(`/recuperaciones/${recuperacionId}/descartar`, { motivo });
            setExito(respuesta.mensaje);
        } else {
            const respuesta = await api.post(`/usuarios/${usuarioId}/${tipo}`, { passwordAdmin, motivo });
            setExito(`${etiqueta}: ${respuesta.mensaje}`);
        }

        setOperacion(null);
        await cargar(verHistorial);
    };

    const copiar = async () => {
        if (!temporal) return;
        try {
            await navigator.clipboard.writeText(temporal.passwordTemporal);
            setCopiado(true);
        } catch {
            setCopiado(false);
        }
    };

    const termino = busqueda.trim().toLocaleLowerCase("es");
    const cuentasFiltradas = cuentas.filter((c) => {
        if (filtro === "bloqueadas" && !c.bloqueado) return false;
        if (filtro === "baja" && c.activo) return false;
        if (filtro === "temporal" && !c.debeCambiarPassword) return false;
        return `${c.numeroControl ?? ""} ${nombreCompleto(c)} ${c.correo}`.toLocaleLowerCase("es").includes(termino);
    });

    const pendientes = recuperaciones.filter((r) => r.estado === 0).length;
    const textos = operacion ? TEXTOS[operacion.tipo] : null;

    if (cargando) {
        return (
            <div className="flex min-h-[300px] items-center justify-center">
                <div className="h-12 w-12 animate-spin rounded-full border-4 border-blue-900 border-t-orange-500"></div>
            </div>
        );
    }

    return (
        <div className="space-y-6">
            {error && (
                <div className="rounded border-l-4 border-red-500 bg-red-50 p-4 text-sm text-red-700">{error}</div>
            )}
            {exito && (
                <div className="rounded border-l-4 border-green-500 bg-green-50 p-4 text-sm text-green-700">{exito}</div>
            )}

            {/* Solicitudes de recuperacion de acceso */}
            <section className="rounded-lg border border-gray-200 bg-white p-6 shadow-sm">
                <div className="mb-4 flex flex-wrap items-center justify-between gap-3 border-b pb-2">
                    <h3 className="text-lg font-bold text-blue-900">
                        Solicitudes de recuperacion de acceso
                        {pendientes > 0 && (
                            <span className="ml-2 rounded-full bg-orange-100 px-2 py-0.5 text-xs font-bold text-orange-800">
                                {pendientes} pendiente(s)
                            </span>
                        )}
                    </h3>
                    <label className="flex items-center gap-2 text-sm text-gray-600">
                        <input
                            type="checkbox"
                            checked={verHistorial}
                            onChange={(e) => setVerHistorial(e.target.checked)}
                        />
                        Ver atendidas y descartadas
                    </label>
                </div>
                <p className="mb-4 text-sm text-gray-600">
                    Antes de restablecer, verifica la identidad del titular (por ejemplo, con su credencial).
                    La contrasena temporal se muestra una sola vez.
                </p>

                {recuperaciones.length === 0 ? (
                    <p className="p-4 text-center text-sm text-gray-500">No hay solicitudes {verHistorial ? "registradas" : "pendientes"}.</p>
                ) : (
                    <div className="overflow-x-auto">
                        <table className="w-full border-collapse text-left text-sm">
                            <thead>
                                <tr className="bg-blue-900 text-white">
                                    <th className="p-3 font-semibold">Fecha</th>
                                    <th className="p-3 font-semibold">No. de control</th>
                                    <th className="p-3 font-semibold">Nombre</th>
                                    <th className="p-3 font-semibold">Rol</th>
                                    <th className="p-3 font-semibold">Estado</th>
                                    <th className="p-3 font-semibold">Acciones / detalle</th>
                                </tr>
                            </thead>
                            <tbody>
                                {recuperaciones.map((r, i) => {
                                    const etiqueta = `${r.nombre} (${r.numeroControl ?? "sin numero"})`;
                                    return (
                                        <tr key={r.id} className={i % 2 === 0 ? "bg-slate-50" : "bg-white"}>
                                            <td className="border-b border-gray-200 p-3 text-gray-700">{formatoFecha(r.fechaSolicitud)}</td>
                                            <td className="border-b border-gray-200 p-3 font-mono text-gray-700">{r.numeroControl ?? "—"}</td>
                                            <td className="border-b border-gray-200 p-3 font-bold text-gray-800">{r.nombre}</td>
                                            <td className="border-b border-gray-200 p-3 text-gray-700">{ROLES[r.rol]}</td>
                                            <td className="border-b border-gray-200 p-3">
                                                <span className={`rounded-full px-3 py-1 text-xs font-bold ${
                                                    r.estado === 0 ? "bg-orange-100 text-orange-800"
                                                        : r.estado === 1 ? "bg-green-100 text-green-800"
                                                            : "bg-gray-200 text-gray-700"
                                                }`}>
                                                    {ESTADOS_RECUPERACION[r.estado]}
                                                </span>
                                            </td>
                                            <td className="border-b border-gray-200 p-3">
                                                {r.estado === 0 ? (
                                                    <div className="flex flex-wrap gap-2">
                                                        {r.usuarioActivo ? (
                                                            <button
                                                                onClick={() => abrir("restablecer", r.usuarioId, etiqueta)}
                                                                className="rounded bg-blue-900 px-3 py-1 text-xs font-bold text-white hover:bg-blue-800"
                                                            >
                                                                Restablecer contrasena
                                                            </button>
                                                        ) : (
                                                            <span className="text-xs text-red-700">La cuenta esta dada de baja</span>
                                                        )}
                                                        <button
                                                            onClick={() => abrir("descartar", r.usuarioId, etiqueta, r.id)}
                                                            className="rounded border border-gray-300 px-3 py-1 text-xs font-semibold text-gray-700 hover:bg-gray-50"
                                                        >
                                                            Descartar
                                                        </button>
                                                    </div>
                                                ) : (
                                                    <p className="text-xs text-gray-600">
                                                        {r.atendidaPorNombre ?? "—"}
                                                        {r.fechaAtencion && `, ${formatoFecha(r.fechaAtencion)}`}
                                                        {r.comentario && <span className="block italic">&ldquo;{r.comentario}&rdquo;</span>}
                                                    </p>
                                                )}
                                            </td>
                                        </tr>
                                    );
                                })}
                            </tbody>
                        </table>
                    </div>
                )}
            </section>

            {/* Estado de las cuentas */}
            <section className="rounded-lg border border-gray-200 bg-white p-6 shadow-sm">
                <h3 className="mb-4 border-b pb-2 text-lg font-bold text-blue-900">Estado de las cuentas</h3>
                <p className="mb-4 text-sm text-gray-600">
                    Restablecer la contrasena, desbloquear, dar de baja y reactivar son operaciones condicionadas:
                    piden tu contrasena y un motivo, y quedan en la bitacora de auditoria. Los roles no se cambian.
                </p>

                <div className="mb-4 flex flex-wrap gap-3">
                    <input
                        type="search"
                        aria-label="Buscar cuenta"
                        placeholder="Buscar por numero de control, nombre o correo..."
                        className="min-w-[16rem] flex-1 rounded border border-gray-300 bg-slate-50 p-2 text-sm text-gray-800 focus:border-orange-500 focus:outline-none"
                        value={busqueda}
                        onChange={(e) => setBusqueda(e.target.value)}
                    />
                    <select
                        aria-label="Filtrar cuentas"
                        className="rounded border border-gray-300 bg-slate-50 p-2 text-sm text-gray-800 focus:border-orange-500 focus:outline-none"
                        value={filtro}
                        onChange={(e) => setFiltro(e.target.value as Filtro)}
                    >
                        <option value="todas">Todas las cuentas</option>
                        <option value="bloqueadas">Bloqueadas</option>
                        <option value="baja">Dadas de baja</option>
                        <option value="temporal">Con contrasena temporal</option>
                    </select>
                </div>

                <div className="overflow-x-auto">
                    <table className="w-full border-collapse text-left text-sm">
                        <thead>
                            <tr className="bg-blue-900 text-white">
                                <th className="p-3 font-semibold">No. de control</th>
                                <th className="p-3 font-semibold">Nombre</th>
                                <th className="p-3 font-semibold">Rol</th>
                                <th className="p-3 font-semibold">Estado</th>
                                <th className="p-3 font-semibold">Acciones</th>
                            </tr>
                        </thead>
                        <tbody>
                            {cuentasFiltradas.map((c, i) => {
                                const etiqueta = `${nombreCompleto(c)} (${c.numeroControl ?? c.correo})`;
                                const esPropia = c.id === miId;
                                return (
                                    <tr key={c.id} className={i % 2 === 0 ? "bg-slate-50" : "bg-white"}>
                                        <td className="border-b border-gray-200 p-3 font-mono text-gray-700">{c.numeroControl ?? "—"}</td>
                                        <td className="border-b border-gray-200 p-3">
                                            <span className="font-bold text-gray-800">{nombreCompleto(c)}</span>
                                            <span className="block text-xs text-gray-500">{c.correo}</span>
                                        </td>
                                        <td className="border-b border-gray-200 p-3 text-gray-700">{ROLES[c.rol]}</td>
                                        <td className="border-b border-gray-200 p-3">
                                            <div className="flex flex-wrap gap-1">
                                                {c.activo ? (
                                                    <span className="rounded-full bg-green-100 px-2 py-0.5 text-xs font-bold text-green-800">Activa</span>
                                                ) : (
                                                    <span className="rounded-full bg-red-100 px-2 py-0.5 text-xs font-bold text-red-700">Baja</span>
                                                )}
                                                {c.bloqueado && c.bloqueadoHasta && (
                                                    <span className="rounded-full bg-orange-100 px-2 py-0.5 text-xs font-bold text-orange-800">
                                                        Bloqueada hasta {formatoHora(c.bloqueadoHasta)}
                                                    </span>
                                                )}
                                                {c.debeCambiarPassword && (
                                                    <span className="rounded-full bg-blue-100 px-2 py-0.5 text-xs font-bold text-blue-900">
                                                        Contrasena temporal
                                                    </span>
                                                )}
                                                {!c.bloqueado && c.intentosFallidos > 0 && (
                                                    <span className="rounded-full bg-gray-100 px-2 py-0.5 text-xs font-semibold text-gray-700">
                                                        {c.intentosFallidos} intento(s) fallido(s)
                                                    </span>
                                                )}
                                            </div>
                                        </td>
                                        <td className="border-b border-gray-200 p-3">
                                            {esPropia ? (
                                                <span className="text-xs text-gray-500">Tu cuenta (cambia tu contrasena desde tu perfil)</span>
                                            ) : (
                                                <div className="flex flex-wrap gap-2">
                                                    {c.activo && (
                                                        <button
                                                            onClick={() => abrir("restablecer", c.id, etiqueta)}
                                                            className="rounded bg-blue-900 px-3 py-1 text-xs font-bold text-white hover:bg-blue-800"
                                                        >
                                                            Restablecer contrasena
                                                        </button>
                                                    )}
                                                    {c.bloqueado && (
                                                        <button
                                                            onClick={() => abrir("desbloquear", c.id, etiqueta)}
                                                            className="rounded bg-orange-500 px-3 py-1 text-xs font-bold text-white hover:bg-orange-600"
                                                        >
                                                            Desbloquear
                                                        </button>
                                                    )}
                                                    {c.activo && c.rol !== ADMINISTRADOR && (
                                                        <button
                                                            onClick={() => abrir("baja", c.id, etiqueta)}
                                                            className="rounded border border-red-300 px-3 py-1 text-xs font-semibold text-red-700 hover:bg-red-50"
                                                        >
                                                            Dar de baja
                                                        </button>
                                                    )}
                                                    {!c.activo && (
                                                        <button
                                                            onClick={() => abrir("reactivar", c.id, etiqueta)}
                                                            className="rounded border border-green-300 px-3 py-1 text-xs font-semibold text-green-700 hover:bg-green-50"
                                                        >
                                                            Reactivar
                                                        </button>
                                                    )}
                                                </div>
                                            )}
                                        </td>
                                    </tr>
                                );
                            })}
                        </tbody>
                    </table>
                    {cuentasFiltradas.length === 0 && (
                        <p className="p-6 text-center text-sm text-gray-500">Ninguna cuenta coincide con la busqueda.</p>
                    )}
                </div>
            </section>

            {operacion && textos && (
                <ConfirmarOperacion
                    titulo={textos.titulo}
                    descripcion={textos.descripcion(operacion.etiqueta)}
                    textoBoton={textos.boton}
                    peligrosa={textos.peligrosa}
                    pedirPassword={operacion.tipo !== "descartar"}
                    motivoMinimo={operacion.tipo === "descartar" ? 5 : 10}
                    onConfirmar={ejecutar}
                    onCerrar={() => setOperacion(null)}
                />
            )}

            {/* La contraseña temporal solo existe en esta ventana: no se guarda ni se vuelve a mostrar. */}
            {temporal && (
                <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/50 p-4" role="dialog" aria-modal="true">
                    <div className="w-full max-w-md space-y-4 rounded-lg bg-white p-6 shadow-xl">
                        <h3 className="text-lg font-bold text-blue-900">Contrasena temporal generada</h3>
                        <p className="text-sm text-gray-600">
                            Entregala en persona a <strong>{temporal.etiqueta}</strong>. Debera cambiarla al iniciar sesion
                            con <span className="font-mono">{temporal.correo}</span>.
                        </p>
                        <div className="flex items-center gap-3 rounded border-2 border-dashed border-orange-400 bg-orange-50 p-4">
                            <span className="flex-1 select-all text-center font-mono text-2xl font-bold tracking-widest text-blue-900">
                                {temporal.passwordTemporal}
                            </span>
                            <button
                                onClick={copiar}
                                className="rounded border border-gray-300 bg-white px-3 py-1 text-xs font-semibold text-gray-700 hover:bg-gray-50"
                            >
                                {copiado ? "Copiada" : "Copiar"}
                            </button>
                        </div>
                        <p className="text-xs font-semibold text-red-700">
                            No se volvera a mostrar. Si se pierde, genera otra.
                        </p>
                        <div className="flex justify-end">
                            <button
                                onClick={() => setTemporal(null)}
                                className="rounded bg-blue-900 px-4 py-2 text-sm font-bold text-white hover:bg-blue-800"
                            >
                                Ya la entregue
                            </button>
                        </div>
                    </div>
                </div>
            )}
        </div>
    );
}
