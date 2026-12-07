using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SecureCampus.API.Migrations
{
    /// <inheritdoc />
    public partial class AuditoriaCompleta : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DireccionIp",
                table: "LogsActividad",
                type: "TEXT",
                maxLength: 45,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_LogsActividad_Fecha",
                table: "LogsActividad",
                column: "Fecha");

            migrationBuilder.CreateIndex(
                name: "IX_LogsActividad_UsuarioId",
                table: "LogsActividad",
                column: "UsuarioId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_LogsActividad_Fecha",
                table: "LogsActividad");

            migrationBuilder.DropIndex(
                name: "IX_LogsActividad_UsuarioId",
                table: "LogsActividad");

            migrationBuilder.DropColumn(
                name: "DireccionIp",
                table: "LogsActividad");
        }
    }
}
