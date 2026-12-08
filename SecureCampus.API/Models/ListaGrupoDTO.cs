namespace SecureCampus.API.Models
{
    // Listas que el profesor descarga de cada grupo.
    public enum TipoLista
    {
        Conformidad,
        Asistencia,
        Calificaciones,
        Diagnostico
    }

    // Datos de un grupo para generar sus listas en PDF.
    public class ListaGrupoDTO
    {
        public string Materia { get; set; } = string.Empty;
        public string Carrera { get; set; } = string.Empty;
        public string Profesor { get; set; } = string.Empty;
        public string? ProfesorNumeroControl { get; set; }
        public int CantidadParciales { get; set; }
        public DateTime FechaEmision { get; set; }
        public List<AlumnoListaDTO> Alumnos { get; set; } = new();
    }

    // Un renglon de la lista.
    public class AlumnoListaDTO
    {
        public string NumeroControl { get; set; } = string.Empty;

        // Apellidos y nombre, como en las listas escolares.
        public string Nombre { get; set; } = string.Empty;

        // El alumno esta dado de baja academicamente.
        public bool Baja { get; set; }

        // Calificacion de cada parcial (null si aun no se captura).
        public List<int?> Parciales { get; set; } = new();

        // Promedio redondeado; solo existe cuando estan todos los parciales.
        public int? Final { get; set; }
    }
}
