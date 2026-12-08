"use client";

import { useState } from "react";

// Modal para confirmar una operacion del administrador.
// Las operaciones condicionadas piden su contraseña ademas del motivo;
// el backend vuelve a verificar ambos y registra todo en auditoria.
export default function ConfirmarOperacion({
    titulo,
    descripcion,
    textoBoton,
    pedirPassword = true,
    motivoMinimo = 10,
    peligrosa = false,
    onConfirmar,
    onCerrar,
}: {
    titulo: string;
    descripcion: string;
    textoBoton: string;
    pedirPassword?: boolean;
    motivoMinimo?: number;
    peligrosa?: boolean;
    onConfirmar: (datos: { passwordAdmin: string; motivo: string }) => Promise<void>;
    onCerrar: () => void;
}) {
    const [passwordAdmin, setPasswordAdmin] = useState("");
    const [motivo, setMotivo] = useState("");
    const [error, setError] = useState("");
    const [enviando, setEnviando] = useState(false);

    const handleSubmit = async (e: React.FormEvent) => {
        e.preventDefault();
        setError("");

        if (motivo.trim().length < motivoMinimo) {
            setError(`El motivo debe tener al menos ${motivoMinimo} caracteres.`);
            return;
        }

        setEnviando(true);
        try {
            await onConfirmar({ passwordAdmin, motivo: motivo.trim() });
        } catch (err) {
            setError(err instanceof Error ? err.message : "No se pudo completar la operacion.");
            // Una contraseña incorrecta no se conserva en el formulario.
            setPasswordAdmin("");
        } finally {
            setEnviando(false);
        }
    };

    return (
        <div
            className="fixed inset-0 z-50 flex items-center justify-center bg-black/50 p-4"
            role="dialog"
            aria-modal="true"
            aria-labelledby="titulo-confirmacion"
        >
            <form onSubmit={handleSubmit} className="w-full max-w-md space-y-4 rounded-lg bg-white p-6 shadow-xl">
                <div>
                    <h3 id="titulo-confirmacion" className="text-lg font-bold text-blue-900">{titulo}</h3>
                    <p className="mt-1 text-sm text-gray-600">{descripcion}</p>
                </div>

                {error && (
                    <div className="rounded border-l-4 border-red-500 bg-red-50 p-3 text-sm text-red-700">{error}</div>
                )}

                <div>
                    <label className="mb-1 block text-xs font-bold uppercase tracking-wide text-gray-600" htmlFor="motivo-operacion">
                        Motivo
                    </label>
                    <textarea
                        id="motivo-operacion"
                        rows={3}
                        maxLength={300}
                        className="w-full rounded border border-gray-300 bg-slate-50 p-2 text-sm text-gray-800 focus:border-orange-500 focus:outline-none"
                        placeholder="Ej. El usuario se presento con su credencial y solicito el cambio."
                        value={motivo}
                        onChange={(e) => setMotivo(e.target.value)}
                        required
                        autoFocus
                    />
                    <p className="mt-1 text-xs text-gray-500">Queda registrado en la bitacora de auditoria.</p>
                </div>

                {pedirPassword && (
                    <div>
                        <label className="mb-1 block text-xs font-bold uppercase tracking-wide text-gray-600" htmlFor="password-admin">
                            Tu contrasena de administrador
                        </label>
                        <input
                            id="password-admin"
                            type="password"
                            autoComplete="current-password"
                            className="w-full rounded border border-gray-300 bg-slate-50 p-2 text-sm text-gray-800 focus:border-orange-500 focus:outline-none"
                            value={passwordAdmin}
                            onChange={(e) => setPasswordAdmin(e.target.value)}
                            required
                        />
                        <p className="mt-1 text-xs text-gray-500">Tres contrasenas incorrectas bloquean tu cuenta 15 minutos.</p>
                    </div>
                )}

                <div className="flex justify-end gap-3 pt-2">
                    <button
                        type="button"
                        onClick={onCerrar}
                        disabled={enviando}
                        className="rounded border border-gray-300 px-4 py-2 text-sm font-semibold text-gray-700 hover:bg-gray-50"
                    >
                        Cancelar
                    </button>
                    <button
                        type="submit"
                        disabled={enviando}
                        className={`rounded px-4 py-2 text-sm font-bold text-white disabled:opacity-60 ${
                            peligrosa ? "bg-red-600 hover:bg-red-700" : "bg-blue-900 hover:bg-blue-800"
                        }`}
                    >
                        {enviando ? "Procesando..." : textoBoton}
                    </button>
                </div>
            </form>
        </div>
    );
}
