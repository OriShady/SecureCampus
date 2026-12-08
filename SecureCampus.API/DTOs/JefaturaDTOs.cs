using System.ComponentModel.DataAnnotations;
using SecureCampus.API.Models;

namespace SecureCampus.API.DTOs
{
    // Materia (grupo) con los datos de su carrera y su profesor.
    public class CursoDTO
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string? Clave { get; set; }
        public int? Creditos { get; set; }
        public int CantidadParciales { get; set; }
        public int ProfesorId { get; set; }
        public string? ProfesorNumeroControl { get; set; }
        public string Profesor { get; set; } = string.Empty;
        public int CarreraId { get; set; }
        public string Carrera { get; set; } = string.Empty;
        public string? CarreraClave { get; set; }
        public int Inscritos { get; set; }
    }

    // Datos que captura el jefe al crear o editar una materia.
    // La carrera no se envia: es siempre la del jefe.
    public class CursoGuardarDTO
    {
        [Required(ErrorMessage = "El nombre de la materia es obligatorio.")]
        [StringLength(100, ErrorMessage = "El nombre no puede exceder los 100 caracteres.")]
        public string Nombre { get; set; } = string.Empty;

        [Required(ErrorMessage = "La clave de la materia es obligatoria.")]
        [StringLength(20, MinimumLength = 2, ErrorMessage = "La clave debe tener entre 2 y 20 caracteres.")]
        [RegularExpression(@"^\s*[A-Za-z0-9]+(-[A-Za-z0-9]+)*\s*$", ErrorMessage = "La clave solo admite letras, numeros y guiones (ej. ISC-601).")]
        public string Clave { get; set; } = string.Empty;

        [Range(1, 20, ErrorMessage = "Los creditos deben estar entre 1 y 20.")]
        public int Creditos { get; set; }

        [Range(1, 10, ErrorMessage = "La cantidad de parciales debe estar entre 1 y 10.")]
        public int CantidadParciales { get; set; } = 3;

        [Range(1, int.MaxValue, ErrorMessage = "Selecciona un profesor.")]
        public int ProfesorId { get; set; }
    }

    // Profesor con su departamento, su estado y sus materias.
    public class ProfesorDTO
    {
        public int Id { get; set; }
        public string? NumeroControl { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Correo { get; set; } = string.Empty;
        public string Telefono { get; set; } = string.Empty;
        public bool Activo { get; set; }
        public int? DepartamentoId { get; set; }
        public string? Departamento { get; set; }
        public int MateriasTotal { get; set; }
        public int MateriasEnMiCarrera { get; set; }
    }

    // Alumno con su situacion academica.
    public class AlumnoDTO
    {
        public int Id { get; set; }
        public string? NumeroControl { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Correo { get; set; } = string.Empty;
        public int CarreraId { get; set; }
        public string Carrera { get; set; } = string.Empty;
        public int SemestreActual { get; set; }
        public EstadoAcademico EstadoAcademico { get; set; }
        public bool Activo { get; set; }
    }
}
