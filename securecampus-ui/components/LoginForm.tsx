"use client";

import { useState } from "react";
import { useRouter } from "next/navigation";
import { api } from "../services/api";

// Define el componente de interfaz para el acceso al sistema.
export default function LoginForm() {
    // Define el estado local para las credenciales de acceso.
    const [correo, setCorreo] = useState("");
    const [password, setPassword] = useState("");
    const [error, setError] = useState("");

    // Recuperacion de acceso: el administrador genera una contraseña temporal.
    const [recuperando, setRecuperando] = useState(false);
    const [identificador, setIdentificador] = useState("");
    const [aviso, setAviso] = useState("");
    const [enviando, setEnviando] = useState(false);
    
    // Inicializa el controlador de rutas.
    const router = useRouter();

    // Maneja el evento de envio del formulario.
    const handleSubmit = async (e: React.FormEvent) => {
        e.preventDefault();
        try {
            
            const response = await api.post("/auth/login", {
                correo,
                password
            });

            // Guarda los datos del usuario para mostrar su perfil.
            const { token, ...datosUsuario } = response;

            localStorage.setItem(
                "usuario",
                JSON.stringify(datosUsuario)
            );

            // Conserva el token temporalmente en la pestaña actual.
            sessionStorage.setItem("token", token);

            
            // Con una contraseña temporal primero se obliga a cambiarla.
            router.push(datosUsuario.debeCambiarPassword ? "/cambiar-password" : "/dashboard");

        } catch (err) {
            // Muestra el mensaje real enviado por el backend.
            if (err instanceof Error) {
                setError(err.message);
            } else {
                setError("Ocurrio un error inesperado.");
            }
        }

    };

    // Envia la solicitud de recuperacion. La respuesta es la misma exista o no la cuenta.
    const handleRecuperar = async (e: React.FormEvent) => {
        e.preventDefault();
        setError("");
        setAviso("");
        setEnviando(true);
        try {
            const response = await api.post("/auth/recuperar", { identificador });
            setAviso(response.mensaje);
            setIdentificador("");
        } catch (err) {
            setError(err instanceof Error ? err.message : "Ocurrio un error inesperado.");
        } finally {
            setEnviando(false);
        }
    };

    const cambiarModo = (recuperar: boolean) => {
        setRecuperando(recuperar);
        setError("");
        setAviso("");
    };

    return (
        <div className="mx-auto w-full max-w-md bg-white/10 backdrop-blur-lg p-8 rounded-3xl shadow-2xl border border-white/20">
            <div className="text-center mb-8">
                <h2 className="text-4xl font-bold text-white tracking-tight mb-2">SecureCampus</h2>
                <div className="h-1 w-16 bg-orange-500 mx-auto rounded-full mb-4"></div>
                <p className="text-blue-200 text-sm font-medium tracking-wide">PORTAL ACADEMICO</p>
            </div>
            
            {error && (
                <div className="bg-red-500/20 border-l-4 border-red-500 text-red-100 p-4 mb-6 rounded text-sm backdrop-blur-sm">
                    <p>{error}</p>
                </div>
            )}
            
            {aviso && (
                <div className="bg-green-500/20 border-l-4 border-green-400 text-green-50 p-4 mb-6 rounded text-sm backdrop-blur-sm">
                    <p>{aviso}</p>
                </div>
            )}

            {recuperando ? (
                <form onSubmit={handleRecuperar} className="space-y-6">
                    <p className="text-blue-100 text-sm">
                        Escribe tu numero de control o tu correo institucional. El administrador revisara tu solicitud
                        y te entregara en persona una contrasena temporal, que deberas cambiar al entrar.
                    </p>
                    <div>
                        <label className="block text-blue-100 text-sm font-semibold mb-2" htmlFor="identificador">
                            Numero de control o correo
                        </label>
                        <input
                            id="identificador"
                            type="text"
                            maxLength={100}
                            className="w-full p-3 bg-white/5 border border-blue-300/30 rounded-xl focus:outline-none focus:ring-2 focus:ring-orange-500 focus:border-transparent transition-all text-white placeholder-blue-300/50"
                            placeholder="SIS2847"
                            value={identificador}
                            onChange={(e) => setIdentificador(e.target.value)}
                            required
                        />
                    </div>
                    <button
                        type="submit"
                        disabled={enviando}
                        className="w-full bg-gradient-to-r from-orange-500 to-orange-600 text-white font-bold py-3 px-4 rounded-xl hover:from-orange-600 hover:to-orange-700 transition-all shadow-lg shadow-orange-500/30 uppercase tracking-wider text-sm disabled:opacity-60"
                    >
                        {enviando ? "Enviando..." : "Solicitar recuperacion"}
                    </button>
                    <button
                        type="button"
                        onClick={() => cambiarModo(false)}
                        className="w-full text-center text-sm text-blue-200 hover:text-white"
                    >
                        Volver al inicio de sesion
                    </button>
                </form>
            ) : (
            <form onSubmit={handleSubmit} className="space-y-6">
                <div>
                    <label className="block text-blue-100 text-sm font-semibold mb-2" htmlFor="correo">
                        Correo electronico
                    </label>
                    <input 
                        id="correo"
                        type="email" 
                        className="w-full p-3 bg-white/5 border border-blue-300/30 rounded-xl focus:outline-none focus:ring-2 focus:ring-orange-500 focus:border-transparent transition-all text-white placeholder-blue-300/50"
                        placeholder="sis2847@securecampus.mx"
                        value={correo}
                        onChange={(e) => setCorreo(e.target.value)}
                        required 
                    />
                </div>
                
                <div>
                    <label className="block text-blue-100 text-sm font-semibold mb-2" htmlFor="password">
                        Contrasena
                    </label>
                    <input 
                        id="password"
                        type="password" 
                        className="w-full p-3 bg-white/5 border border-blue-300/30 rounded-xl focus:outline-none focus:ring-2 focus:ring-orange-500 focus:border-transparent transition-all text-white placeholder-blue-300/50"
                        placeholder="••••••••"
                        value={password}
                        onChange={(e) => setPassword(e.target.value)}
                        required 
                    />
                </div>
                
                <button 
                    type="submit" 
                    className="w-full bg-gradient-to-r from-orange-500 to-orange-600 text-white font-bold py-3 px-4 rounded-xl hover:from-orange-600 hover:to-orange-700 transition-all shadow-lg shadow-orange-500/30 uppercase tracking-wider text-sm mt-4"
                >
                    Ingresar al Sistema
                </button>
                <button
                    type="button"
                    onClick={() => cambiarModo(true)}
                    className="w-full text-center text-sm text-blue-200 hover:text-white"
                >
                    Olvide mi contrasena
                </button>
            </form>
            )}
        </div>
    );
}