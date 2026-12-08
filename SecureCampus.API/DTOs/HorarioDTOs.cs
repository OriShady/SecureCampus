using System.ComponentModel.DataAnnotations;

namespace SecureCampus.API.DTOs
{
    // Horario del estudiante con el rango de horas disponible.
    public class HorarioDTO
    {
        public int PrimeraHora { get; set; }
        public int UltimaHora { get; set; }
        public List<BloqueHorarioDTO> Bloques { get; set; } = new();
    }

    public class BloqueHorarioDTO
    {
        public int Dia { get; set; }
        public int Hora { get; set; }
        public int CursoId { get; set; }
    }

    // Asigna una materia a un bloque, o lo libera si CursoId es null.
    public class AsignarBloqueDTO
    {
        [Range(1, 5, ErrorMessage = "El dia debe ser de lunes a viernes.")]
        public int Dia { get; set; }

        [Range(0, 23, ErrorMessage = "La hora no es valida.")]
        public int Hora { get; set; }

        public int? CursoId { get; set; }
    }
}
