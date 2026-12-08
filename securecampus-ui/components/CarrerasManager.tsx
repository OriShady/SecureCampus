"use client";

import { useEffect, useState } from "react";
import { api } from "../services/api";

interface Carrera {
    id: number;
    nombre: string;
    clave: string;
    creditosPlan: number | null;
}

/// Define el componente para la creacion y listado de carreras en el sistema.
export default function CarrerasManager() {
    const [carreras, setCarreras] = useState<Carrera[]>([]);
    const [nombreCarrera, setNombreCarrera] = useState("");
    const [claveCarrera, setClaveCarrera] = useState("");
    const [creditosPlan, setCreditosPlan] = useState("");
    const [edicion, setEdicion] = useState<{ id: number; creditos: string } | null>(null);
    const [mensaje, setMensaje] = useState({ texto: "", tipo: "" });

    /// Recupera la lista de carreras al inicializar el componente.
    useEffect(() => {
        const cargarCarreras = async () => {
            try {
                const data = await api.get("/carreras");
                setCarreras(data);
            } catch (error) {
                console.error(error);
            }
        };
        cargarCarreras();
    }, []);

    /// Ejecuta la transaccion para registrar una nueva carrera en la base de datos.
    const handleSubmit = async (e: React.FormEvent) => {
        e.preventDefault();
        
        if (!nombreCarrera.trim()) {
            setMensaje({ texto: "El nombre de la carrera no puede estar vacio.", tipo: "error" });
            return;
        }

        if (!/^[A-Z]{3}$/.test(claveCarrera)) {
            setMensaje({ texto: "La clave debe tener exactamente 3 letras (ej. SIS).", tipo: "error" });
            return;
        }

        try {
            const nuevaCarrera = await api.post("/carreras", {
                nombre: nombreCarrera.trim(),
                clave: claveCarrera,
                creditosPlan: creditosPlan ? Number(creditosPlan) : null,
            });
            setMensaje({ texto: "Carrera registrada exitosamente.", tipo: "exito" });
            
            // Actualiza la lista en pantalla sin necesidad de recargar.
            setCarreras([...carreras, nuevaCarrera]);
            setNombreCarrera("");
            setClaveCarrera("");
            setCreditosPlan("");
        } catch (error) {
            setMensaje({
                texto: error instanceof Error ? error.message : "Fallo en el procesamiento al registrar la carrera.",
                tipo: "error"
            });
        }
    };

    /// Guarda el total de creditos del plan de una carrera.
    const guardarCreditos = async () => {
        if (!edicion) return;
        try {
            const actualizada: Carrera = await api.put(`/carreras/${edicion.id}/creditos-plan`, {
                creditosPlan: Number(edicion.creditos),
            });
            setCarreras((actuales) => actuales.map((c) => (c.id === actualizada.id ? actualizada : c)));
            setEdicion(null);
            setMensaje({ texto: `Creditos del plan de ${actualizada.clave} actualizados.`, tipo: "exito" });
        } catch (error) {
            setMensaje({
                texto: error instanceof Error ? error.message : "No se pudieron guardar los creditos del plan.",
                tipo: "error"
            });
        }
    };

    return (
        <div className="grid grid-cols-1 lg:grid-cols-12 gap-8">
            <div className="lg:col-span-5">
                <div className="bg-blue-950 p-6 rounded-xl shadow-md border border-gray-200">
                    <h3 className="text-lg font-bold text-white mb-4 border-b border-blue-800 pb-2">Registrar Nueva Carrera</h3>
                    
                    {mensaje.texto && (
                        <div className={`p-3 mb-4 rounded text-sm font-semibold ${mensaje.tipo === "exito" ? "bg-green-100 text-green-700" : "bg-red-100 text-red-700"}`}>
                            <p>{mensaje.texto}</p>
                        </div>
                    )}

                    <form onSubmit={handleSubmit} className="space-y-4">
                        <div>
                            <label className="block text-blue-100 text-xs font-semibold mb-1">Nombre Oficial de la Carrera</label>
                            <input 
                                type="text" 
                                placeholder="Ej. Ingenieria en Sistemas Computacionales" 
                                className="w-full p-2 bg-white/10 border border-blue-300/30 rounded text-white text-sm focus:outline-none focus:border-orange-500" 
                                value={nombreCarrera}
                                onChange={(e) => setNombreCarrera(e.target.value)}
                                required
                            />
                        </div>

                        <div>
                            <label className="block text-blue-100 text-xs font-semibold mb-1">Clave (prefijo del numero de control)</label>
                            <input 
                                type="text" 
                                placeholder="Ej. SIS" 
                                maxLength={3}
                                className="w-full p-2 bg-white/10 border border-blue-300/30 rounded text-white text-sm uppercase focus:outline-none focus:border-orange-500" 
                                value={claveCarrera}
                                onChange={(e) => setClaveCarrera(e.target.value.toUpperCase().replace(/[^A-Z]/g, ""))}
                                required
                            />
                            <p className="mt-1 text-xs text-blue-200">Sus alumnos tendran numeros como {claveCarrera || "XXX"}2847.</p>
                        </div>

                        <div>
                            <label className="block text-blue-100 text-xs font-semibold mb-1" htmlFor="creditos-plan">Creditos del plan de estudios</label>
                            <input
                                id="creditos-plan"
                                type="number"
                                min={1}
                                max={999}
                                placeholder="Ej. 260"
                                className="w-full p-2 bg-white/10 border border-blue-300/30 rounded text-white text-sm focus:outline-none focus:border-orange-500"
                                value={creditosPlan}
                                onChange={(e) => setCreditosPlan(e.target.value)}
                            />
                            <p className="mt-1 text-xs text-blue-200">Con este total se calcula el avance curricular de cada alumno.</p>
                        </div>

                        <button 
                            type="submit" 
                            disabled={!nombreCarrera.trim() || claveCarrera.length !== 3}
                            className="w-full bg-orange-500 text-white font-bold py-2 px-4 rounded hover:bg-orange-600 transition-colors text-sm uppercase disabled:opacity-50 disabled:cursor-not-allowed"
                        >
                            Guardar Carrera
                        </button>
                    </form>
                </div>
            </div>

            <div className="lg:col-span-7 bg-white p-6 rounded-xl shadow-sm border border-gray-200">
                <div className="mb-4 border-b pb-2">
                    <h3 className="text-lg font-bold text-blue-900">Catalogo de Carreras Registradas</h3>
                </div>
                
                <div className="overflow-x-auto">
                    <table className="w-full text-left border-collapse">
                        <thead>
                            <tr className="bg-slate-100 text-blue-900">
                                <th className="p-3 font-semibold text-sm w-20">Clave</th>
                                <th className="p-3 font-semibold text-sm">Nombre de la Carrera</th>
                                <th className="p-3 font-semibold text-sm text-center">Creditos del plan</th>
                            </tr>
                        </thead>
                        <tbody>
                            {carreras.map((carrera) => (
                                <tr key={carrera.id} className="border-b border-gray-100 hover:bg-slate-50">
                                    <td className="p-3 text-sm text-gray-600 font-mono">{carrera.clave}</td>
                                    <td className="p-3 text-sm font-bold text-gray-800">{carrera.nombre}</td>
                                    <td className="p-3 text-sm text-center">
                                        {edicion?.id === carrera.id ? (
                                            <div className="flex items-center justify-center gap-2">
                                                <input
                                                    aria-label={`Creditos del plan de ${carrera.clave}`}
                                                    type="number"
                                                    min={1}
                                                    max={999}
                                                    className="w-20 rounded border border-gray-300 p-1 text-sm focus:border-orange-500 focus:outline-none"
                                                    value={edicion.creditos}
                                                    onChange={(e) => setEdicion({ ...edicion, creditos: e.target.value })}
                                                    autoFocus
                                                />
                                                <button type="button" onClick={guardarCreditos} disabled={!edicion.creditos}
                                                    className="rounded bg-blue-900 px-2 py-1 text-xs font-semibold text-white disabled:opacity-50">Guardar</button>
                                                <button type="button" onClick={() => setEdicion(null)}
                                                    className="rounded border border-gray-300 px-2 py-1 text-xs text-gray-600">Cancelar</button>
                                            </div>
                                        ) : (
                                            <button
                                                type="button"
                                                onClick={() => setEdicion({ id: carrera.id, creditos: carrera.creditosPlan?.toString() ?? "" })}
                                                className="rounded border border-blue-300 px-2 py-1 text-xs font-semibold text-blue-900 hover:bg-blue-50"
                                                title="Editar creditos del plan"
                                            >
                                                {carrera.creditosPlan ?? <span className="text-orange-600">Registrar</span>}
                                            </button>
                                        )}
                                    </td>
                                </tr>
                            ))}
                        </tbody>
                    </table>
                    {carreras.length === 0 && (
                        <p className="text-center text-gray-500 text-sm p-8 bg-slate-50 mt-2 rounded">
                            No hay carreras registradas en el sistema.
                        </p>
                    )}
                </div>
            </div>
        </div>
    );
}