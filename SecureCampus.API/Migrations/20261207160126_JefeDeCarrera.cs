using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SecureCampus.API.Migrations
{
    /// <inheritdoc />
    public partial class JefeDeCarrera : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Todas las cuentas existentes quedan activas.
            migrationBuilder.AddColumn<bool>(
                name: "Activo",
                table: "Usuarios",
                type: "INTEGER",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<int>(
                name: "CarreraId",
                table: "Cursos",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            // Asigna una carrera a las materias existentes, antes de quitar el
            // departamento del jefe (se usa como segunda opcion):
            //   1. La carrera de la mayoria de sus alumnos inscritos.
            //   2. La carrera del jefe del departamento de su profesor.
            //   3. La primera carrera registrada.
            migrationBuilder.Sql(@"
UPDATE ""Cursos"" SET ""CarreraId"" = COALESCE(
    (SELECT p.""CarreraId""
       FROM ""Inscripciones"" i
       JOIN ""PerfilesEstudiantes"" p ON p.""UsuarioId"" = i.""EstudianteId""
      WHERE i.""CursoId"" = ""Cursos"".""Id""
      GROUP BY p.""CarreraId""
      ORDER BY COUNT(*) DESC, p.""CarreraId""
      LIMIT 1),
    (SELECT j.""CarreraId""
       FROM ""PerfilesJefes"" j
       JOIN ""PerfilesProfesores"" pp ON pp.""DepartamentoId"" = j.""DepartamentoId""
      WHERE pp.""UsuarioId"" = ""Cursos"".""ProfesorId"" AND j.""CarreraId"" IS NOT NULL
      ORDER BY j.""Id""
      LIMIT 1),
    (SELECT MIN(""Id"") FROM ""Carreras""),
    0);");

            // Ya no existen jefes de departamento: el jefe solo coordina una carrera.
            migrationBuilder.DropColumn(
                name: "DepartamentoId",
                table: "PerfilesJefes");

            migrationBuilder.CreateIndex(
                name: "IX_Cursos_CarreraId",
                table: "Cursos",
                column: "CarreraId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Cursos_CarreraId",
                table: "Cursos");

            migrationBuilder.DropColumn(
                name: "Activo",
                table: "Usuarios");

            migrationBuilder.DropColumn(
                name: "CarreraId",
                table: "Cursos");

            migrationBuilder.AddColumn<int>(
                name: "DepartamentoId",
                table: "PerfilesJefes",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);
        }
    }
}
