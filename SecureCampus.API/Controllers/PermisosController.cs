using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SecureCampus.API.Controllers
{
    // Matriz de permisos por rol (solo consulta).
    // Describe lo que aplican los [Authorize] y las reglas de cada controlador;
    // si cambia un permiso, debe actualizarse aqui tambien.
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = RolAdministrador)]
    public class PermisosController : ApiBaseController
    {
        // Cada rol tiene el alcance con el que puede hacer la accion (null = sin acceso).
        public record PermisoDTO(
            string Modulo,
            string Accion,
            string? Estudiante,
            string? Profesor,
            string? Administrador,
            string? JefeCarrera,
            bool Condicionada = false);

        private const string Todos = "Todos";
        private const string Propio = "Propio";
        private const string SuCarrera = "Su carrera";
        private const string SusGrupos = "Sus grupos";
        private const string Consulta = "Solo consulta";

        private static readonly PermisoDTO[] Matriz =
        {
            new("Acceso", "Iniciar sesion y solicitar recuperacion de acceso", Propio, Propio, Propio, Propio),
            new("Acceso", "Cambiar su contrasena", Propio, Propio, Propio, Propio),

            new("Perfil", "Consultar su perfil", Propio, Propio, Propio, Propio),
            new("Perfil", "Consultar su promedio, creditos e historial academico", Propio, null, null, null),

            new("Calificaciones", "Consultar calificaciones y promedios", Propio, SusGrupos, Consulta, SuCarrera),
            new("Calificaciones", "Capturar y modificar calificaciones", null, SusGrupos, null, null),

            new("Documentos", "Consultar y descargar documentos", Propio, null, Todos, null),
            new("Documentos", "Descargar kardex", Propio, null, null, null),

            new("Solicitudes", "Solicitar constancias (inscripcion o estudios con promedio)", Propio, null, null, null),
            new("Solicitudes", "Consultar solicitudes", Propio, null, Consulta, SuCarrera),
            new("Solicitudes", "Aprobar o rechazar solicitudes", null, null, null, SuCarrera),
            new("Solicitudes", "Descargar constancia aprobada", Propio, null, null, null),

            new("Profesor y grupos", "Consultar materias", "Inscritas", "Asignadas", Consulta, SuCarrera),
            new("Profesor y grupos", "Armar su horario de clases", Propio, null, null, null),
            new("Profesor y grupos", "Crear, editar y eliminar materias", null, null, null, SuCarrera),
            new("Profesor y grupos", "Inscribir y quitar alumnos de una materia", null, null, null, SuCarrera),
            new("Profesor y grupos", "Consultar alumnos de un grupo", null, SusGrupos, Consulta, SuCarrera),
            new("Profesor y grupos", "Descargar listas del grupo en PDF", null, SusGrupos, null, null),
            new("Profesor y grupos", "Registrar profesores", null, null, Todos, "Si"),
            new("Profesor y grupos", "Dar de baja y reactivar profesores", null, null, null, "Sin materias asignadas"),
            new("Profesor y grupos", "Registrar alumnos", null, null, "Cualquier carrera", SuCarrera),
            new("Profesor y grupos", "Cambiar el estado academico de un alumno", null, null, null, SuCarrera),

            new("Administracion de usuarios", "Consultar usuarios y estado de sus cuentas", null, null, Todos, null),
            new("Administracion de usuarios", "Registrar usuarios de cualquier rol", null, null, Todos, null),
            new("Administracion de usuarios", "Asignar carrera a jefes y departamento a profesores", null, null, Todos, null),
            new("Administracion de usuarios", "Registrar carreras y departamentos", null, null, Todos, null),
            new("Administracion de usuarios", "Registrar los creditos del plan de cada carrera", null, null, Todos, null),
            new("Administracion de usuarios", "Atender solicitudes de recuperacion de acceso", null, null, Todos, null),
            new("Administracion de usuarios", "Restablecer contrasena (temporal)", null, null, "Otras cuentas", null, Condicionada: true),
            new("Administracion de usuarios", "Desbloquear cuenta", null, null, "Otras cuentas", null, Condicionada: true),
            new("Administracion de usuarios", "Dar de baja y reactivar cuentas", null, null, "Otras cuentas", null, Condicionada: true),

            new("Auditoria", "Consultar la bitacora de actividad", null, null, Todos, null),
        };

        // GET: api/Permisos
        [HttpGet]
        public ActionResult<IEnumerable<PermisoDTO>> Get() => Matriz;
    }
}
