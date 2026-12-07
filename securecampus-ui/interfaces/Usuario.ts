import { RolUsuario } from "./RolUsuario";

// Representa la estructura de datos del usuario que se comunicara con la API.
export interface Usuario {
    id: number;
    // Identificador institucional: admin, JEF28xx, PRF28xx, SIS28xx...
    numeroControl: string | null;
    nombre: string;
    correo: string;
    password?: string;
    rol: RolUsuario;
}