"use client";

import { useState } from "react";
import { api } from "../services/api";

// Formulario para cambiar la contraseña del usuario autenticado.
// Se usa en el perfil y en el cambio obligatorio tras recibir una contraseña temporal.
export default function CambiarPasswordForm({
    obligatorio = false,
    onListo,
}: {
    obligatorio?: boolean;
    onListo?: () => void;
}) {
    const [actual, setActual] = useState("");
    const [nueva, setNueva] = useState("");
    const [confirmacion, setConfirmacion] = useState("");
    const [error, setError] = useState("");
    const [exito, setExito] = useState("");
    const [enviando, setEnviando] = useState(false);

    const handleSubmit = async (e: React.FormEvent) => {
        e.preventDefault();
        setError("");
        setExito("");

        if (nueva.length < 8) {
            setError("La nueva contrasena debe tener al menos 8 caracteres.");
            return;
        }
        if (nueva !== confirmacion) {
            setError("La confirmacion no coincide con la nueva contrasena.");
            return;
        }

        setEnviando(true);
        try {
            await api.post("/auth/cambiar-password", {
                passwordActual: actual,
                passwordNueva: nueva,
            });

            // La sesion ya no tiene una contraseña temporal pendiente.
            const data = localStorage.getItem("usuario");
            if (data) {
                localStorage.setItem("usuario", JSON.stringify({ ...JSON.parse(data), debeCambiarPassword: false }));
            }

            setActual("");
            setNueva("");
            setConfirmacion("");
            setExito("Contrasena actualizada correctamente.");
            onListo?.();
        } catch (err) {
            setError(err instanceof Error ? err.message : "No se pudo cambiar la contrasena.");
        } finally {
            setEnviando(false);
        }
    };

    const claseInput = "w-full rounded border border-gray-300 bg-slate-50 p-2 text-sm text-gray-800 focus:border-orange-500 focus:outline-none";

    return (
        <form onSubmit={handleSubmit} className="space-y-4">
            {obligatorio && (
                <div className="rounded border-l-4 border-orange-500 bg-orange-50 p-3 text-sm text-orange-900">
                    Tu contrasena es temporal. Para continuar, escribela y elige una nueva que solo tu conozcas.
                </div>
            )}

            {error && (
                <div className="rounded border-l-4 border-red-500 bg-red-50 p-3 text-sm text-red-700">{error}</div>
            )}
            {exito && (
                <div className="rounded border-l-4 border-green-500 bg-green-50 p-3 text-sm text-green-700">{exito}</div>
            )}

            <div>
                <label className="mb-1 block text-xs font-bold uppercase tracking-wide text-gray-600" htmlFor="password-actual">
                    {obligatorio ? "Contrasena temporal" : "Contrasena actual"}
                </label>
                <input
                    id="password-actual"
                    type="password"
                    autoComplete="current-password"
                    className={claseInput}
                    value={actual}
                    onChange={(e) => setActual(e.target.value)}
                    required
                />
            </div>
            <div>
                <label className="mb-1 block text-xs font-bold uppercase tracking-wide text-gray-600" htmlFor="password-nueva">
                    Nueva contrasena
                </label>
                <input
                    id="password-nueva"
                    type="password"
                    autoComplete="new-password"
                    minLength={8}
                    maxLength={128}
                    className={claseInput}
                    value={nueva}
                    onChange={(e) => setNueva(e.target.value)}
                    required
                />
                <p className="mt-1 text-xs text-gray-500">Minimo 8 caracteres y distinta de la actual.</p>
            </div>
            <div>
                <label className="mb-1 block text-xs font-bold uppercase tracking-wide text-gray-600" htmlFor="password-confirmacion">
                    Confirmar nueva contrasena
                </label>
                <input
                    id="password-confirmacion"
                    type="password"
                    autoComplete="new-password"
                    className={claseInput}
                    value={confirmacion}
                    onChange={(e) => setConfirmacion(e.target.value)}
                    required
                />
            </div>

            <button
                type="submit"
                disabled={enviando}
                className="w-full rounded bg-blue-900 px-4 py-2 text-sm font-bold uppercase tracking-wide text-white transition-colors hover:bg-blue-800 disabled:opacity-60"
            >
                {enviando ? "Guardando..." : "Cambiar contrasena"}
            </button>
        </form>
    );
}
