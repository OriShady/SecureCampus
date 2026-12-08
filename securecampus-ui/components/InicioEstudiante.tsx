"use client";

import { useCallback, useEffect, useState } from "react";
import { Eraser } from "lucide-react";
import { api } from "../services/api";

interface Curso {
    id: number;
    nombre: string;
    clave: string | null;
    creditos: number | null;
    cantidadParciales: number;
}

interface Calificacion {
    cursoId: number;
    numeroParcial: number;
    valor: number;
}

interface Horario {
    primeraHora: number;
    ultimaHora: number;
    bloques: { dia: number; hora: number; cursoId: number }[];
}

// Herramienta activa del horario: una materia o el borrador.
type Herramienta = number | "borrar" | null;

const DIAS = ["Lunes", "Martes", "Miercoles", "Jueves", "Viernes"];
const MINIMA_APROBATORIA = 70;

// Colores por materia. El azul y el naranja de la app van primero.
// Las clases estan completas para que Tailwind las genere.
const PALETA = [
    { bloque: "bg-blue-100 text-blue-900", punto: "bg-blue-900", anillo: "ring-blue-900" },
    { bloque: "bg-orange-100 text-orange-800", punto: "bg-orange-500", anillo: "ring-orange-500" },
    { bloque: "bg-emerald-100 text-emerald-800", punto: "bg-emerald-600", anillo: "ring-emerald-600" },
    { bloque: "bg-slate-200 text-slate-800", punto: "bg-slate-600", anillo: "ring-slate-600" },
    { bloque: "bg-rose-100 text-rose-800", punto: "bg-rose-600", anillo: "ring-rose-600" },
    { bloque: "bg-sky-100 text-sky-800", punto: "bg-sky-600", anillo: "ring-sky-600" },
    { bloque: "bg-amber-100 text-amber-900", punto: "bg-amber-500", anillo: "ring-amber-500" },
    { bloque: "bg-violet-100 text-violet-800", punto: "bg-violet-600", anillo: "ring-violet-600" },
];

const color = (indice: number) => PALETA[indice % PALETA.length];

// "Programacion I - SIS-A - Lun/Mie 08:00" -> "Programacion I"
const nombreCorto = (nombre: string) => nombre.split(" - ")[0].trim();

const hora = (h: number) => `${String(h).padStart(2, "0")}:00`;

const clave = (dia: number, h: number) => `${dia}-${h}`;

// Situacion de una materia segun sus parciales capturados.
function resumen(curso: Curso, calificaciones: Calificacion[]) {
    const valores = calificaciones
        .filter((c) => c.cursoId === curso.id && c.numeroParcial <= curso.cantidadParciales)
        .map((c) => c.valor);

    if (valores.length === 0) {
        return { promedio: "—", estado: "Sin calificar", estilo: "bg-blue-100 text-blue-900", colorPromedio: "text-gray-400" };
    }

    const media = valores.reduce((a, b) => a + b, 0) / valores.length;

    // Con todos los parciales, la final se redondea igual que en el kardex.
    if (valores.length === curso.cantidadParciales) {
        const final = Math.round(media);
        return final >= MINIMA_APROBATORIA
            ? { promedio: String(final), estado: "Aprobada", estilo: "bg-green-100 text-green-800", colorPromedio: "text-green-700" }
            : { promedio: String(final), estado: "No aprobada", estilo: "bg-red-100 text-red-700", colorPromedio: "text-red-600" };
    }

    return { promedio: media.toFixed(1), estado: "En curso", estilo: "bg-orange-100 text-orange-800", colorPromedio: "text-gray-900" };
}

// Inicio del estudiante: su horario de clases y sus calificaciones.
export default function InicioEstudiante() {
    const [cursos, setCursos] = useState<Curso[]>([]);
    const [calificaciones, setCalificaciones] = useState<Calificacion[]>([]);
    const [rango, setRango] = useState({ primeraHora: 7, ultimaHora: 14 });
    const [bloques, setBloques] = useState<Record<string, number>>({});
    const [herramienta, setHerramienta] = useState<Herramienta>(null);
    const [cargando, setCargando] = useState(true);
    const [error, setError] = useState("");

    const cargar = useCallback(async () => {
        try {
            const data = localStorage.getItem("usuario");
            if (!data) throw new Error("No se encontro una sesion activa.");
            const { id } = JSON.parse(data);

            const [listaCursos, listaCalificaciones, horario]: [Curso[], Calificacion[], Horario] = await Promise.all([
                api.get("/cursos"),
                api.get(`/calificaciones/estudiante/${id}`),
                api.get("/horario"),
            ]);

            setCursos(listaCursos);
            setCalificaciones(listaCalificaciones);
            setRango({ primeraHora: horario.primeraHora, ultimaHora: horario.ultimaHora });
            setBloques(Object.fromEntries(horario.bloques.map((b) => [clave(b.dia, b.hora), b.cursoId])));
            setHerramienta(listaCursos[0]?.id ?? null);
        } catch (err) {
            setError(err instanceof Error ? err.message : "No se pudo cargar tu informacion.");
        } finally {
            setCargando(false);
        }
    }, []);

    useEffect(() => {
        // eslint-disable-next-line react-hooks/set-state-in-effect
        cargar();
    }, [cargar]);

    // Asigna la materia activa al bloque (o lo libera con el borrador).
    // Volver a hacer clic con la misma materia tambien lo libera.
    const asignar = async (dia: number, h: number) => {
        if (herramienta === null) return;

        const llave = clave(dia, h);
        const actual = bloques[llave];
        const nuevo = herramienta === "borrar" || actual === herramienta ? undefined : herramienta;
        if (nuevo === actual) return;

        const cambiar = (valor: number | undefined) =>
            setBloques((previos) => {
                const copia = { ...previos };
                if (valor === undefined) delete copia[llave];
                else copia[llave] = valor;
                return copia;
            });

        setError("");
        cambiar(nuevo);
        try {
            await api.put("/horario", { dia, hora: h, cursoId: nuevo ?? null });
        } catch (err) {
            cambiar(actual);
            setError(err instanceof Error ? err.message : "No se pudo guardar el horario.");
        }
    };

    if (cargando) {
        return (
            <div className="flex min-h-[400px] items-center justify-center">
                <div className="h-12 w-12 animate-spin rounded-full border-4 border-blue-900 border-t-orange-500"></div>
            </div>
        );
    }

    const indicePorCurso = new Map(cursos.map((c, i) => [c.id, i]));
    const horas = Array.from({ length: rango.ultimaHora - rango.primeraHora + 1 }, (_, i) => rango.primeraHora + i);
    const conCreditos = cursos.filter((c) => c.creditos !== null);
    const totalCreditos = conCreditos.reduce((suma, c) => suma + (c.creditos ?? 0), 0);
    const maxParciales = Math.max(1, ...cursos.map((c) => c.cantidadParciales));

    return (
        <div className="mx-auto max-w-6xl space-y-8">
            <h1 className="text-3xl font-bold text-gray-900">Inicio</h1>

            {error && (
                <div role="alert" className="rounded border-l-4 border-red-500 bg-red-50 p-3 text-sm text-red-700">{error}</div>
            )}

            {/* Horario de clases */}
            <section className="space-y-4">
                <div className="flex flex-wrap items-start justify-between gap-3">
                    <div>
                        <h2 className="text-xl font-bold text-gray-900">Horario de clases</h2>
                        <p className="text-sm text-gray-600">
                            Selecciona una materia y haz clic en cualquier bloque horario para asignarla con su color.
                        </p>
                    </div>
                    <span
                        className="rounded-full bg-blue-50 px-3 py-1 text-xs font-bold text-blue-900"
                        title={conCreditos.length < cursos.length ? "Algunas materias aun no tienen creditos registrados." : undefined}
                    >
                        {cursos.length} {cursos.length === 1 ? "materia" : "materias"}
                        {conCreditos.length > 0 && ` · ${totalCreditos} creditos`}
                    </span>
                </div>

                {cursos.length === 0 ? (
                    <p className="rounded-xl border border-dashed border-gray-300 bg-white p-8 text-center text-sm text-gray-500">
                        Aun no estas inscrito en ninguna materia. Tu jefe de carrera realiza las inscripciones.
                    </p>
                ) : (
                    <>
                        <div className="flex flex-wrap items-center gap-2 rounded-xl border border-gray-200 bg-white p-4">
                            <span className="mr-1 text-sm text-gray-700">Materia activa:</span>
                            {cursos.map((curso, i) => {
                                const activa = herramienta === curso.id;
                                return (
                                    <button
                                        key={curso.id}
                                        type="button"
                                        onClick={() => setHerramienta(curso.id)}
                                        aria-pressed={activa}
                                        title={curso.nombre}
                                        className={`flex items-center gap-2 rounded-full px-3 py-1.5 text-xs font-semibold transition ${color(i).bloque} ${
                                            activa ? `ring-2 ring-offset-1 ${color(i).anillo}` : "hover:brightness-95"
                                        }`}
                                    >
                                        <span className={`h-2.5 w-2.5 rounded-full ${color(i).punto}`}></span>
                                        {nombreCorto(curso.nombre)}
                                    </button>
                                );
                            })}
                            <button
                                type="button"
                                onClick={() => setHerramienta("borrar")}
                                aria-pressed={herramienta === "borrar"}
                                title="Haz clic en un bloque para liberarlo"
                                className={`flex items-center gap-1.5 rounded-full border border-gray-300 bg-white px-3 py-1.5 text-xs font-semibold text-gray-700 transition ${
                                    herramienta === "borrar" ? "ring-2 ring-orange-500 ring-offset-1" : "hover:bg-gray-50"
                                }`}
                            >
                                <Eraser size={14} />
                                Limpiar
                            </button>
                        </div>

                        <div className="overflow-x-auto rounded-xl border border-gray-200 bg-white">
                            <table className="w-full min-w-[720px] table-fixed border-collapse text-sm">
                                <thead>
                                    <tr className="border-b border-gray-200 bg-slate-50 text-left text-xs font-semibold text-gray-600">
                                        <th className="w-24 px-4 py-3">Hora</th>
                                        {DIAS.map((d) => <th key={d} className="px-2 py-3">{d}</th>)}
                                    </tr>
                                </thead>
                                <tbody>
                                    {horas.map((h) => (
                                        <tr key={h} className="border-b border-gray-100 last:border-0">
                                            <td className="px-4 py-2 font-mono text-xs leading-tight text-gray-600">
                                                {hora(h)} -<br />{hora(h + 1)}
                                            </td>
                                            {DIAS.map((d, i) => {
                                                const dia = i + 1;
                                                const cursoId = bloques[clave(dia, h)];
                                                const indice = cursoId !== undefined ? indicePorCurso.get(cursoId) : undefined;
                                                const curso = indice !== undefined ? cursos[indice] : undefined;
                                                return (
                                                    <td key={d} className="px-2 py-1.5">
                                                        <button
                                                            type="button"
                                                            onClick={() => asignar(dia, h)}
                                                            title={curso ? curso.nombre : undefined}
                                                            aria-label={`${d} ${hora(h)}: ${curso ? nombreCorto(curso.nombre) : "libre"}`}
                                                            className={`h-9 w-full truncate rounded-lg px-2 text-left text-xs transition ${
                                                                curso && indice !== undefined
                                                                    ? `font-semibold ${color(indice).bloque} hover:brightness-95`
                                                                    : "bg-slate-100 text-gray-500 hover:bg-slate-200"
                                                            }`}
                                                        >
                                                            {curso ? nombreCorto(curso.nombre) : "+ Asignar"}
                                                        </button>
                                                    </td>
                                                );
                                            })}
                                        </tr>
                                    ))}
                                </tbody>
                            </table>
                        </div>
                    </>
                )}
            </section>

            {/* Calificaciones */}
            {cursos.length > 0 && (
                <section className="space-y-4">
                    <h2 className="text-xl font-bold text-gray-900">Calificaciones</h2>
                    <div className="overflow-x-auto rounded-xl border border-gray-200 bg-white">
                        <table className="w-full border-collapse text-sm">
                            <thead>
                                <tr className="border-b border-gray-200 bg-slate-50 text-left text-xs font-semibold text-gray-600">
                                    <th className="px-5 py-3">Clave</th>
                                    <th className="px-3 py-3">Materia</th>
                                    <th className="px-3 py-3 text-right">Creditos</th>
                                    {Array.from({ length: maxParciales }, (_, p) => (
                                        <th key={p} className="px-3 py-3 text-right">Parcial {p + 1}</th>
                                    ))}
                                    <th className="px-3 py-3 text-right">Promedio</th>
                                    <th className="px-5 py-3">Estado</th>
                                </tr>
                            </thead>
                            <tbody>
                                {cursos.map((curso) => {
                                    const r = resumen(curso, calificaciones);
                                    return (
                                        <tr key={curso.id} className="border-b border-gray-100 last:border-0">
                                            <td className="px-5 py-4 font-mono text-xs text-gray-600">{curso.clave ?? "—"}</td>
                                            <td className="px-3 py-4 text-gray-900">{curso.nombre}</td>
                                            <td className="px-3 py-4 text-right font-mono text-xs text-gray-700">{curso.creditos ?? "—"}</td>
                                            {Array.from({ length: maxParciales }, (_, p) => {
                                                if (p >= curso.cantidadParciales) {
                                                    return <td key={p} className="px-3 py-4"></td>;
                                                }
                                                const valor = calificaciones.find((c) => c.cursoId === curso.id && c.numeroParcial === p + 1)?.valor;
                                                return (
                                                    <td key={p} className={`px-3 py-4 text-right font-mono text-xs ${
                                                        valor === undefined ? "text-gray-400" : valor < MINIMA_APROBATORIA ? "text-red-600" : "text-gray-700"
                                                    }`}>
                                                        {valor ?? "—"}
                                                    </td>
                                                );
                                            })}
                                            <td className={`px-3 py-4 text-right font-mono text-base font-semibold ${r.colorPromedio}`}>{r.promedio}</td>
                                            <td className="px-5 py-4">
                                                <span className={`whitespace-nowrap rounded-full px-3 py-1 text-xs font-bold ${r.estilo}`}>{r.estado}</span>
                                            </td>
                                        </tr>
                                    );
                                })}
                            </tbody>
                        </table>
                    </div>
                    <p className="text-xs text-gray-500">
                        Calificacion minima aprobatoria: {MINIMA_APROBATORIA}. El promedio de una materia en curso considera solo los parciales capturados.
                    </p>
                </section>
            )}
        </div>
    );
}
