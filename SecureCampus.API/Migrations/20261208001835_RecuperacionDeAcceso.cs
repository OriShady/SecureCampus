using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SecureCampus.API.Migrations
{
    /// <inheritdoc />
    public partial class RecuperacionDeAcceso : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "DebeCambiarPassword",
                table: "Usuarios",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "RecuperacionesAcceso",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    UsuarioId = table.Column<int>(type: "INTEGER", nullable: false),
                    FechaSolicitud = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Estado = table.Column<int>(type: "INTEGER", nullable: false),
                    AtendidaPorId = table.Column<int>(type: "INTEGER", nullable: true),
                    FechaAtencion = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Comentario = table.Column<string>(type: "TEXT", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecuperacionesAcceso", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RecuperacionesAcceso_Usuarios_AtendidaPorId",
                        column: x => x.AtendidaPorId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RecuperacionesAcceso_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RecuperacionesAcceso_AtendidaPorId",
                table: "RecuperacionesAcceso",
                column: "AtendidaPorId");

            migrationBuilder.CreateIndex(
                name: "IX_RecuperacionesAcceso_Estado_UsuarioId",
                table: "RecuperacionesAcceso",
                columns: new[] { "Estado", "UsuarioId" });

            migrationBuilder.CreateIndex(
                name: "IX_RecuperacionesAcceso_UsuarioId",
                table: "RecuperacionesAcceso",
                column: "UsuarioId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RecuperacionesAcceso");

            migrationBuilder.DropColumn(
                name: "DebeCambiarPassword",
                table: "Usuarios");
        }
    }
}
