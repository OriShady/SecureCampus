using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SecureCampus.API.Migrations
{
    /// <inheritdoc />
    public partial class ClaveCreditosYHorario : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Clave",
                table: "Cursos",
                type: "TEXT",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Creditos",
                table: "Cursos",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "BloquesHorario",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    EstudianteId = table.Column<int>(type: "INTEGER", nullable: false),
                    Dia = table.Column<int>(type: "INTEGER", nullable: false),
                    Hora = table.Column<int>(type: "INTEGER", nullable: false),
                    CursoId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BloquesHorario", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BloquesHorario_Cursos_CursoId",
                        column: x => x.CursoId,
                        principalTable: "Cursos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_BloquesHorario_Usuarios_EstudianteId",
                        column: x => x.EstudianteId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BloquesHorario_CursoId",
                table: "BloquesHorario",
                column: "CursoId");

            migrationBuilder.CreateIndex(
                name: "IX_BloquesHorario_EstudianteId_Dia_Hora",
                table: "BloquesHorario",
                columns: new[] { "EstudianteId", "Dia", "Hora" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BloquesHorario");

            migrationBuilder.DropColumn(
                name: "Clave",
                table: "Cursos");

            migrationBuilder.DropColumn(
                name: "Creditos",
                table: "Cursos");
        }
    }
}
