using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SecureCampus.API.Migrations
{
    /// <inheritdoc />
    public partial class ConstanciaConPromedio : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CreditosAcumulados",
                table: "Solicitudes",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CreditosPlan",
                table: "Solicitudes",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MateriasAprobadas",
                table: "Solicitudes",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PromedioGeneral",
                table: "Solicitudes",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaActualizacion",
                table: "Calificaciones",
                type: "TEXT",
                nullable: true);

            // Las calificaciones anteriores a este campo toman la fecha de la migracion.
            migrationBuilder.Sql(
                "UPDATE \"Calificaciones\" SET \"FechaActualizacion\" = strftime('%Y-%m-%d %H:%M:%f', 'now');");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CreditosAcumulados",
                table: "Solicitudes");

            migrationBuilder.DropColumn(
                name: "CreditosPlan",
                table: "Solicitudes");

            migrationBuilder.DropColumn(
                name: "MateriasAprobadas",
                table: "Solicitudes");

            migrationBuilder.DropColumn(
                name: "PromedioGeneral",
                table: "Solicitudes");

            migrationBuilder.DropColumn(
                name: "FechaActualizacion",
                table: "Calificaciones");
        }
    }
}
