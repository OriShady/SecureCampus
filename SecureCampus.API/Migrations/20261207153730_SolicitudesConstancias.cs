using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SecureCampus.API.Migrations
{
    /// <inheritdoc />
    public partial class SolicitudesConstancias : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CarreraId",
                table: "PerfilesJefes",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Solicitudes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Tipo = table.Column<int>(type: "INTEGER", nullable: false),
                    Estado = table.Column<int>(type: "INTEGER", nullable: false),
                    EstudianteId = table.Column<int>(type: "INTEGER", nullable: false),
                    CarreraId = table.Column<int>(type: "INTEGER", nullable: false),
                    Motivo = table.Column<string>(type: "TEXT", maxLength: 300, nullable: true),
                    FechaSolicitud = table.Column<DateTime>(type: "TEXT", nullable: false),
                    RevisadoPorId = table.Column<int>(type: "INTEGER", nullable: true),
                    FechaRevision = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Comentario = table.Column<string>(type: "TEXT", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Solicitudes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Solicitudes_Usuarios_EstudianteId",
                        column: x => x.EstudianteId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Solicitudes_Usuarios_RevisadoPorId",
                        column: x => x.RevisadoPorId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PerfilesJefes_CarreraId",
                table: "PerfilesJefes",
                column: "CarreraId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Solicitudes_CarreraId_Estado",
                table: "Solicitudes",
                columns: new[] { "CarreraId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_Solicitudes_EstudianteId",
                table: "Solicitudes",
                column: "EstudianteId");

            migrationBuilder.CreateIndex(
                name: "IX_Solicitudes_RevisadoPorId",
                table: "Solicitudes",
                column: "RevisadoPorId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Solicitudes");

            migrationBuilder.DropIndex(
                name: "IX_PerfilesJefes_CarreraId",
                table: "PerfilesJefes");

            migrationBuilder.DropColumn(
                name: "CarreraId",
                table: "PerfilesJefes");
        }
    }
}
