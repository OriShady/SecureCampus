// Define la estructura de datos para carrera.
export interface Carrera {
    id: number;
    nombre: string;
    // Prefijo del numero de control de sus alumnos (SIS, IND, QUI).
    clave: string;
}