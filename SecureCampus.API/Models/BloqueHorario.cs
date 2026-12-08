using System.ComponentModel.DataAnnotations;

namespace SecureCampus.API.Models
{
    // Bloque de una hora del horario que arma el estudiante:
    // en ese dia y hora tiene la materia indicada.
    public class BloqueHorario
    {
        [Key]
        public int Id { get; set; }

        public int EstudianteId { get; set; }
        public Usuario? Estudiante { get; set; }

        // 1 = lunes ... 5 = viernes.
        [Range(1, 5)]
        public int Dia { get; set; }

        // Hora de inicio del bloque (8 = 08:00 a 09:00).
        [Range(0, 23)]
        public int Hora { get; set; }

        public int CursoId { get; set; }
        public Curso? Curso { get; set; }
    }
}
