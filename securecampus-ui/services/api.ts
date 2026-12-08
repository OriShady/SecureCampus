// Establece la URL base del backend.
const API_URL = process.env.NEXT_PUBLIC_API_URL || "http://localhost:5110/api";

async function getErrorMessage(response: Response, method: string): Promise<string> {
    const body = await response.text();
    let detail = "";

    if (body) {
        try {
            const payload: unknown = JSON.parse(body);
            if (typeof payload === "object" && payload !== null) {
                const data = payload as Record<string, unknown>;

                // Muestra el primer error de validacion cuando el backend los envia.
                if (typeof data.errors === "object" && data.errors !== null) {
                    const primero = Object.values(data.errors as Record<string, unknown>)[0];
                    if (Array.isArray(primero) && typeof primero[0] === "string") {
                        return primero[0];
                    }
                }

                const message = data.mensaje ?? data.error ?? data.title;
                if (typeof message === "string") detail = message;
            }
        } catch {
            detail = body;
        }
    }

    if (!detail && response.status === 403) {
        return "No tienes permiso para realizar esta accion.";
    }

    return detail || `${method}: ${response.status} ${response.statusText}`;
}

// Recupera el token JWT guardado al iniciar sesion.
function obtenerToken(): string | null {
    if (typeof window === "undefined") return null;
    return sessionStorage.getItem("token");
}

// Elimina los datos de sesion guardados en el navegador.
export function cerrarSesion() {
    if (typeof window === "undefined") return;
    localStorage.removeItem("usuario");
    sessionStorage.removeItem("token");
}

// Realiza la peticion agregando el token y controla la sesion expirada.
async function solicitar(
    endpoint: string,
    init: RequestInit,
    method: string,
    tokenExplicito?: string
): Promise<Response> {
    // El inicio de sesion y la recuperacion de acceso nunca envian un token previo.
    const esAutenticacion = /^\/auth\/(login|recuperar)/i.test(endpoint);
    const token = esAutenticacion ? null : tokenExplicito ?? obtenerToken();
    const headers = new Headers(init.headers);

    if (token) {
        headers.set("Authorization", `Bearer ${token}`);
    }

    const res = await fetch(`${API_URL}${endpoint}`, { ...init, headers });

    // Si se envio un token y el backend lo rechaza, la sesion ya no es valida.
    if (res.status === 401 && token) {
        cerrarSesion();
        if (typeof window !== "undefined") {
            // Fuera de un componente no hay router; se fuerza una recarga limpia al login.
            // eslint-disable-next-line @next/next/no-location-assign-relative-destination
            window.location.href = "/";
        }
        throw new Error("Tu sesion ha expirado. Inicia sesion nuevamente.");
    }

    if (!res.ok) {
        throw new Error(await getErrorMessage(res, method));
    }

    return res;
}

// Proporciona metodos para realizar peticiones HTTP.
// Todas las peticiones envian el token JWT de la sesion actual.
export const api = {
    get: async (endpoint: string, token?: string) => {
        const res = await solicitar(endpoint, {}, "GET", token);
        return res.json();
    },

    post: async (endpoint: string, data: unknown) => {
        const res = await solicitar(endpoint, {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify(data),
        }, "POST");
        return res.json();
    },

    put: async (endpoint: string, data: unknown) => {
        const res = await solicitar(endpoint, {
            method: "PUT",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify(data),
        }, "PUT");
        return res.json();
    },

    upload: async (endpoint: string, data: FormData) => {
        const res = await solicitar(endpoint, {
            method: "POST",
            body: data,
        }, "Carga de archivo");
        return res.json();
    },

    // Descarga archivos como Blob.
    download: async (endpoint: string, token?: string) => {
        const res = await solicitar(endpoint, {}, "Descarga de archivo", token);
        return res.blob();
    },

    delete: async (endpoint: string) => {
        const res = await solicitar(endpoint, { method: "DELETE" }, "DELETE");
        return res.json();
    }
};
