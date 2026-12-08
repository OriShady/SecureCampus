using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SecureCampus.API.Migrations
{
    /// <inheritdoc />
    public partial class SemestreDeInscripcion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Semestre",
                table: "Inscripciones",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            // Las inscripciones existentes se consideran del semestre actual del alumno.
            migrationBuilder.Sql(
                "UPDATE \"Inscripciones\" SET \"Semestre\" = COALESCE((SELECT p.\"SemestreActual\" FROM \"PerfilesEstudiantes\" AS p WHERE p.\"UsuarioId\" = \"Inscripciones\".\"EstudianteId\"), 0);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Semestre",
                table: "Inscripciones");
        }
    }
}
