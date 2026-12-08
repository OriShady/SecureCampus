
using Microsoft.EntityFrameworkCore;
using SecureCampus.API.Models;

namespace SecureCampus.API.Data
{
    /// Gestiona la conexion con la base de datos.
    public class SecureCampusContext : DbContext
    {
        // Inicializa el contexto de datos.
        public SecureCampusContext(DbContextOptions options)
            : base(options) { }

        // Representa la tabla de usuarios.
        public DbSet<Usuario> Usuarios { get; set; }

        // Representa la tabla de cursos.
        public DbSet<Curso> Cursos { get; set; }

        // Representa la tabla de calificaciones.
        public DbSet<Calificacion> Calificaciones { get; set; }

        // Representa la tabla de documentos.
        public DbSet<Documento> Documentos { get; set; }

        // Representa la tabla de carreras.
        public DbSet<Carrera> Carreras { get; set; }

        // Representa la tabla de departamentos.
        public DbSet<Departamento> Departamentos { get; set; }

        // Representa los perfiles de estudiantes.
        public DbSet<PerfilEstudiante> PerfilesEstudiantes { get; set; }

        // Representa los perfiles de profesores.
        public DbSet<PerfilProfesor> PerfilesProfesores { get; set; }

        // Representa los perfiles de jefes.
        public DbSet<PerfilJefe> PerfilesJefes { get; set; }

        // Representa los perfiles de administradores.
        public DbSet<PerfilAdministrador> PerfilesAdministradores { get; set; }

        // Representa las inscripciones.
        public DbSet<Inscripcion> Inscripciones { get; set; }

        // Representa los registros de actividad del sistema.
        public DbSet<LogActividad> LogsActividad { get; set; }

        // Representa las solicitudes de los estudiantes.
        public DbSet<Solicitud> Solicitudes { get; set; }

        // Solicitudes de recuperacion de acceso.
        public DbSet<RecuperacionAcceso> RecuperacionesAcceso { get; set; }

        // Horario que arma cada estudiante.
        public DbSet<BloqueHorario> BloquesHorario { get; set; }

        
        // Configura las restricciones de las tablas.
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Evita calificaciones duplicadas para el mismo
            // estudiante, curso y numero de parcial.
            modelBuilder.Entity<Calificacion>()
                .HasIndex(c => new
                {
                    c.EstudianteId,
                    c.CursoId,
                    c.NumeroParcial
                })
                .IsUnique();

            // El numero de control y el correo identifican al usuario.
            modelBuilder.Entity<Usuario>()
                .HasIndex(u => u.NumeroControl)
                .IsUnique();

            modelBuilder.Entity<Usuario>()
                .HasIndex(u => u.Correo)
                .IsUnique();

            // Cada carrera tiene una clave unica para los numeros de control.
            modelBuilder.Entity<Carrera>()
                .HasIndex(c => c.Clave)
                .IsUnique();

            // Una carrera tiene un solo jefe.
            modelBuilder.Entity<PerfilJefe>()
                .HasIndex(p => p.CarreraId)
                .IsUnique();

            // Materias de cada carrera.
            modelBuilder.Entity<Curso>()
                .HasIndex(c => c.CarreraId);

            // Solicitudes: el estudiante y el jefe que la reviso son usuarios.
            modelBuilder.Entity<Solicitud>()
                .HasOne(s => s.Estudiante)
                .WithMany()
                .HasForeignKey(s => s.EstudianteId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Solicitud>()
                .HasOne(s => s.RevisadoPor)
                .WithMany()
                .HasForeignKey(s => s.RevisadoPorId)
                .OnDelete(DeleteBehavior.Restrict);

            // Consultas frecuentes: pendientes por carrera e historial del alumno.
            modelBuilder.Entity<Solicitud>()
                .HasIndex(s => new { s.CarreraId, s.Estado });

            modelBuilder.Entity<Solicitud>()
                .HasIndex(s => s.EstudianteId);

            // Recuperacion de acceso: el usuario y el admin que la atendio.
            modelBuilder.Entity<RecuperacionAcceso>()
                .HasOne(r => r.Usuario)
                .WithMany()
                .HasForeignKey(r => r.UsuarioId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<RecuperacionAcceso>()
                .HasOne(r => r.AtendidaPor)
                .WithMany()
                .HasForeignKey(r => r.AtendidaPorId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<RecuperacionAcceso>()
                .HasIndex(r => new { r.Estado, r.UsuarioId });

            // Un solo bloque por estudiante, dia y hora.
            modelBuilder.Entity<BloqueHorario>()
                .HasIndex(b => new { b.EstudianteId, b.Dia, b.Hora })
                .IsUnique();

            modelBuilder.Entity<BloqueHorario>()
                .HasOne(b => b.Curso)
                .WithMany()
                .HasForeignKey(b => b.CursoId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<BloqueHorario>()
                .HasOne(b => b.Estudiante)
                .WithMany()
                .HasForeignKey(b => b.EstudianteId)
                .OnDelete(DeleteBehavior.Restrict);

            // Agiliza las consultas de auditoria por fecha y por actor.
            modelBuilder.Entity<LogActividad>()
                .HasIndex(l => l.Fecha);

            modelBuilder.Entity<LogActividad>()
                .HasIndex(l => l.UsuarioId);
        }

    }
}
