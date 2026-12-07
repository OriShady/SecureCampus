"use client";

import { useState } from "react";
import { api } from "../services/api";

interface Departamento {
    id: number;
    nombre: string;
}

interface UsuarioRegistrado {
    id: number;
    numeroControl: string;
    correo: string;
}

const campo = "w-full rounded border border-gray-300 bg-slate-50 p-2 text-sm text-gray-800 focus:border-orange-500 focus:outline-none";

// Formulario con el que el jefe de carrera da de alta profesores o alumnos.
// El numero de control y el correo los genera el sistema.
export default function AltaUsuario({
    tipo,
    departamentos = [],
    onRegistrado,
}: {
    tipo: "profesor" | "alumno";
    departamentos?: Departamento[];
    onRegistrado: () => void;
}) {
    const [nombre, setNombre] = useState("");
    const [apellidoPaterno, setApellidoPaterno] = useState("");
    const [apellidoMaterno, setApellidoMaterno] = useState("");
    const [telefono, setTelefono] = useState("");
    const [password, setPassword] = useState("");
    const [departamentoId, setDepartamentoId] = useState("");
    const [guardando, setGuardando] = useState(false);
    const [mensaje, setMensaje] = useState({ texto: "", tipo: "" });

    const enviar = async (event: React.FormEvent) => {
        event.preventDefault();
        setGuardando(true);
        setMensaje({ texto: "", tipo: "" });
        try {
            const registrado: UsuarioRegistrado = await api.post(tipo === "profesor" ? "/profesores" : "/alumnos", {
                nombre,
                apellidoPaterno,
                apellidoMaterno,
                telefono,
                password,
                departamentoId: tipo === "profesor" && departamentoId !== "" ? Number(departamentoId) : null,
            });
            setMensaje({
                texto: `Registrado con numero de control ${registrado.numeroControl}. Correo para iniciar sesion: ${registrado.correo}`,
                tipo: "exito",
            });
            setNombre("");
            setApellidoPaterno("");
            setApellidoMaterno("");
            setTelefono("");
            setPassword("");
            setDepartamentoId("");
            onRegistrado();
        } catch (error) {
            setMensaje({ texto: error instanceof Error ? error.message : "No se pudo registrar.", tipo: "error" });
        } finally {
            setGuardando(false);
        }
    };

    return (
        <form onSubmit={enviar} className="space-y-3 rounded-lg border border-gray-200 bg-white p-6 shadow-sm">
            <h3 className="text-lg font-bold text-blue-900">{tipo === "profesor" ? "Alta de profesor" : "Alta de alumno"}</h3>

            {mensaje.texto && (
                <p role="alert" className={`rounded border p-3 text-sm ${mensaje.tipo === "exito"
                    ? "border-green-200 bg-green-50 text-green-700"
                    : "border-red-200 bg-red-50 text-red-700"}`}>
                    {mensaje.texto}
                </p>
            )}

            <div>
                <label htmlFor={`${tipo}-nombre`} className="mb-1 block text-xs font-semibold text-gray-600">Nombre</label>
                <input id={`${tipo}-nombre`} className={campo} value={nombre} onChange={(e) => setNombre(e.target.value)} required maxLength={50} />
            </div>
            <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
                <div>
                    <label htmlFor={`${tipo}-paterno`} className="mb-1 block text-xs font-semibold text-gray-600">Apellido paterno</label>
                    <input id={`${tipo}-paterno`} className={campo} value={apellidoPaterno} onChange={(e) => setApellidoPaterno(e.target.value)} required maxLength={50} />
                </div>
                <div>
                    <label htmlFor={`${tipo}-materno`} className="mb-1 block text-xs font-semibold text-gray-600">Apellido materno</label>
                    <input id={`${tipo}-materno`} className={campo} value={apellidoMaterno} onChange={(e) => setApellidoMaterno(e.target.value)} maxLength={50} />
                </div>
            </div>
            <div>
                <label htmlFor={`${tipo}-telefono`} className="mb-1 block text-xs font-semibold text-gray-600">Telefono</label>
                <input id={`${tipo}-telefono`} className={campo} value={telefono} onChange={(e) => setTelefono(e.target.value)} maxLength={15} />
            </div>
            {tipo === "profesor" && (
                <div>
                    <label htmlFor="profesor-departamento" className="mb-1 block text-xs font-semibold text-gray-600">Departamento</label>
                    <select id="profesor-departamento" className={campo} value={departamentoId} onChange={(e) => setDepartamentoId(e.target.value)} required>
                        <option value="">Selecciona un departamento...</option>
                        {departamentos.map((d) => <option key={d.id} value={d.id}>{d.nombre}</option>)}
                    </select>
                </div>
            )}
            <div>
                <label htmlFor={`${tipo}-password`} className="mb-1 block text-xs font-semibold text-gray-600">Contrasena temporal (min. 8)</label>
                <input id={`${tipo}-password`} type="password" className={campo} value={password} onChange={(e) => setPassword(e.target.value)} required minLength={8} maxLength={128} />
            </div>
            <p className="text-xs text-gray-500">
                {tipo === "alumno"
                    ? "Se registra en tu carrera. El numero de control y el correo se generan automaticamente."
                    : "El numero de control y el correo se generan automaticamente."}
            </p>
            <button type="submit" disabled={guardando}
                className="w-full rounded bg-orange-500 px-4 py-2 text-sm font-bold text-white hover:bg-orange-600 disabled:opacity-50">
                {guardando ? "Registrando..." : "Registrar"}
            </button>
        </form>
    );
}
