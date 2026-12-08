// Solicitud de constancia tal como la devuelve el backend.
export interface Solicitud {
    id: number;
    folio: string;
    tipo: number;
    estado: number;
    fechaSolicitud: string;
    motivo: string | null;
    estudianteId: number;
    estudianteNumeroControl: string | null;
    estudianteNombre: string;
    carreraId: number;
    carrera: string;
    revisadoPorNombre: string | null;
    revisadoPorNumeroControl: string | null;
    fechaRevision: string | null;
    comentario: string | null;
}

export const SOLICITUD_PENDIENTE = 0;
export const SOLICITUD_APROBADA = 1;

// Tipos de constancia que autoriza el jefe de carrera (mismo orden que el enum del backend).
export const TIPOS_CONSTANCIA = [
    {
        valor: 0,
        nombre: "Constancia de inscripcion",
        descripcion: "Hace constar que estas inscrito en tu carrera y el semestre que cursas.",
    },
    {
        valor: 1,
        nombre: "Constancia de estudios con promedio",
        descripcion: "Incluye tu promedio general, materias aprobadas y creditos acumulados al momento de la aprobacion.",
    },
];

export const nombreTipoConstancia = (tipo: number) =>
    TIPOS_CONSTANCIA.find((t) => t.valor === tipo)?.nombre ?? "Constancia";
