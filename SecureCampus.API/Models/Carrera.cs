using System.ComponentModel.DataAnnotations;

namespace SecureCampus.API.Models
{
    /// Define el modelo de la carrera.
    public class Carrera
    {
        /// Define el identificador.
        [Key]
        public int Id { get; set; }

        /// Define el nombre.
        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(100, ErrorMessage = "El nombre no puede exceder los 100 caracteres.")]
        public string Nombre { get; set; } = string.Empty;

        /// Clave de 3 letras que antecede al numero de control
        /// de sus alumnos (por ejemplo SIS, IND, QUI).
        [Required(ErrorMessage = "La clave es obligatoria.")]
        [RegularExpression("^[A-Z]{3}$", ErrorMessage = "La clave debe tener exactamente 3 letras mayusculas.")]
        public string Clave { get; set; } = string.Empty;

        /// Total de creditos del plan de estudios. Sirve para mostrar
        /// el avance curricular del alumno. Puede faltar en carreras anteriores.
        [Range(1, 999, ErrorMessage = "Los creditos del plan deben estar entre 1 y 999.")]
        public int? CreditosPlan { get; set; }
    }
}