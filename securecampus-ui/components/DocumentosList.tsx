"use client";

import Link from "next/link";
import { useEffect, useState } from "react";
import { api } from "../services/api";

interface Documento {
    id: number;
    nombreArchivo: string;
    fechaCarga: string;
    estudianteId: number;
}

interface SesionEstudiante {
    id: number;
    rol: number;
}

export default function DocumentosList() {
    const [estudianteId, setEstudianteId] = useState<number | null>(null);
    const [documentos, setDocumentos] = useState<Documento[]>([]);
    const [descargandoId, setDescargandoId] = useState<number | null>(null);
    const [mensaje, setMensaje] = useState({ texto: "", tipo: "" });
    
    const [token, setToken] = useState<string | null>(null);

    


    useEffect(() => {
        const cargarDocumentos = async () => {
            try {
                const sesion = localStorage.getItem("usuario");
                if (!sesion) throw new Error("No se encontro una sesion activa.");

                const usuario: SesionEstudiante = JSON.parse(sesion);
                if (usuario.rol !== 0) {
                    setMensaje({ texto: "Este modulo es exclusivo para estudiantes.", tipo: "error" });
                    return;
                }

                setEstudianteId(usuario.id);
                
                // Recupera el token JWT guardado al iniciar sesion.
                const tokenGuardado = sessionStorage.getItem("token");
                setToken(tokenGuardado);

                




                setDocumentos(await api.get(`/documentos/estudiante/${usuario.id}`));
            } catch (error) {
                console.error(error);
                setMensaje({
                    texto: error instanceof Error ? error.message : "No se pudieron cargar tus documentos.",
                    tipo: "error"
                });
            }
        };

        cargarDocumentos();
    }, []);

    // Descarga el kardex academico del estudiante autenticado.
    const descargarKardex = async () => {
        if (estudianteId === null) return;

        if (!token) {
            setMensaje({
                texto: "Tu sesion ha expirado. Inicia sesion nuevamente.",
                tipo: "error"
            });
            return;
        }

        setMensaje({ texto: "", tipo: "" });

        try {
            // Solicita el PDF al backend utilizando el token JWT.
            const contenido = await api.download(
                `/documentos/estudiante/${estudianteId}/kardex`,
                token
            );

            // Prepara el archivo para descargarlo.
            const url = URL.createObjectURL(contenido);
            const enlace = document.createElement("a");

            enlace.href = url;
            enlace.download = `Kardex_${estudianteId}.pdf`;

            document.body.appendChild(enlace);
            enlace.click();
            enlace.remove();

            URL.revokeObjectURL(url);
        } catch (error) {
            console.error(error);
            setMensaje({
                texto: error instanceof Error
                    ? error.message
                    : "No se pudo descargar el kardex.",
                tipo: "error"
            });
        }
    };


    
    const descargar = async (documento: Documento) => {
        if (estudianteId === null) return;

        setDescargandoId(documento.id);
        setMensaje({ texto: "", tipo: "" });
        try {
            const contenido = await api.download(
                `/documentos/estudiante/${estudianteId}/${documento.id}/descargar`
            );
            const url = URL.createObjectURL(contenido);
            const enlace = document.createElement("a");
            enlace.href = url;
            enlace.download = documento.nombreArchivo;
            document.body.appendChild(enlace);
            enlace.click();
            enlace.remove();
            URL.revokeObjectURL(url);
        } catch (error) {
            console.error(error);
            setMensaje({
                texto: error instanceof Error ? error.message : "No se pudo descargar el documento.",
                tipo: "error"
            });
        } finally {
            setDescargandoId(null);
        }
    };

    return (
        <div className="space-y-6">
            
            {/* Seccion de documentos academicos */}
            <section className="rounded-lg border border-gray-200 bg-white p-6 shadow-sm">
                <h3 className="mb-2 text-lg font-bold text-blue-900">
                     Documentos 
                </h3>

            
                <div className="rounded-lg border border-gray-200 bg-slate-50 p-4">
                    <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
                        <div>
                            <p className="font-semibold text-gray-800">
                                Kardex académico
                            </p> 

                        </div>

                        <button
                            type="button"
                            onClick={descargarKardex}
                            disabled={estudianteId === null || !token}
                            className="rounded bg-blue-900 px-4 py-2 text-sm font-semibold text-white hover:bg-blue-800 disabled:cursor-not-allowed disabled:opacity-50"
                        >
                            Descargar 
                        </button>
                        
                    </div>

                    {/* La constancia de inscripcion requiere autorizacion del jefe de carrera */}
                    <div className="mt-3 flex flex-col gap-3 rounded-lg border border-gray-200 bg-white p-4 sm:flex-row sm:items-center sm:justify-between">
                        <div>
                            <p className="font-semibold text-gray-800">Constancia de inscripcion</p>
                            <p className="text-sm text-gray-600">Requiere solicitud autorizada por tu jefe de carrera.</p>
                        </div>
                        <Link
                            href="/dashboard/solicitudes"
                            className="rounded bg-orange-500 px-4 py-2 text-center text-sm font-semibold text-white hover:bg-orange-600"
                        >
                            Ir a Solicitudes
                        </Link>
                    </div>
                </div>
            </section>

            {mensaje.texto && (
                <p role={mensaje.tipo === "error" ? "alert" : "status"}
                    className={`rounded p-3 text-sm ${mensaje.tipo === "exito" ? "bg-green-100 text-green-700" : "bg-red-100 text-red-700"}`}>
                    {mensaje.texto}
                </p>
            )}

            {/* La carga de documentos ya no esta disponible; solo se muestran
                los que se registraron antes, si existen. */}
            {documentos.length > 0 && (
                <section className="rounded-lg border border-gray-200 bg-white p-6 shadow-sm">
                    <h3 className="mb-4 text-lg font-bold text-blue-900">Mis documentos</h3>
                    <ul className="divide-y divide-gray-100">
                        {documentos.map((documento) => (
                            <li key={documento.id} className="flex flex-col justify-between gap-3 py-4 sm:flex-row sm:items-center">
                                <div>
                                    <p className="font-semibold text-gray-800">{documento.nombreArchivo}</p>
                                    <p className="text-xs text-gray-500">
                                        Cargado el {new Date(documento.fechaCarga).toLocaleDateString()}
                                    </p>
                                </div>
                                <button
                                    type="button"
                                    onClick={() => descargar(documento)}
                                    disabled={descargandoId !== null}
                                    className="rounded border border-blue-900 px-4 py-2 text-sm font-semibold text-blue-900 hover:bg-blue-50 disabled:opacity-50"
                                >
                                    {descargandoId === documento.id ? "Descargando..." : "Descargar"}
                                </button>
                            </li>
                        ))}
                    </ul>
                </section>
            )}
        </div>
    );
}
