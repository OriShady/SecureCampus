using SecureCampus.API.Models;

namespace SecureCampus.API.Data
{
    // Una inscripcion es vigente cuando se registro en el semestre que el
    // alumno cursa actualmente. Las demas forman parte de su historial:
    // conservan sus calificaciones, pero ya no aparecen en su horario ni en
    // las listas y capturas del profesor.
    public static class InscripcionesVigentes
    {
        public static IQueryable<Inscripcion> Vigentes(
            this IQueryable<Inscripcion> inscripciones,
            SecureCampusContext context) =>
            inscripciones.Where(i => context.PerfilesEstudiantes.Any(p =>
                p.UsuarioId == i.EstudianteId && p.SemestreActual == i.Semestre));
    }
}
