using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SecureCampus.API.Migrations
{
    /// <inheritdoc />
    public partial class NumerosDeControl : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "NumeroControl",
                table: "Usuarios",
                type: "TEXT",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Clave",
                table: "Carreras",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            // Asigna la clave a las carreras existentes antes de crear el indice unico.
            // Solo se manejan Sistemas, Industrial y Quimica; Gestion Empresarial
            // se convierte en Quimica (sus alumnos pasan a tener prefijo QUI).
            migrationBuilder.Sql(@"
                UPDATE ""Carreras"" SET ""Clave"" = 'SIS'
                WHERE ""Id"" = (SELECT MIN(""Id"") FROM ""Carreras"" WHERE ""Nombre"" LIKE '%Sistemas%');

                UPDATE ""Carreras"" SET ""Clave"" = 'IND'
                WHERE ""Id"" = (SELECT MIN(""Id"") FROM ""Carreras"" WHERE ""Nombre"" LIKE '%Industrial%');

                UPDATE ""Carreras"" SET ""Clave"" = 'QUI'
                WHERE ""Id"" = (SELECT MIN(""Id"") FROM ""Carreras"" WHERE ""Nombre"" LIKE '%Quimica%');

                UPDATE ""Carreras"" SET ""Nombre"" = 'Ingenieria Quimica', ""Clave"" = 'QUI'
                WHERE ""Id"" = (SELECT MIN(""Id"") FROM ""Carreras"" WHERE ""Nombre"" LIKE '%Gestion Empresarial%')
                  AND NOT EXISTS (SELECT 1 FROM ""Carreras"" WHERE ""Clave"" = 'QUI');

                -- Cualquier otra carrera recibe una clave temporal unica (X + Id)
                -- que el administrador puede reconocer y corregir.
                UPDATE ""Carreras"" SET ""Clave"" = 'X' || printf('%02d', ""Id"" % 100)
                WHERE ""Clave"" = '';
            ");

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_Correo",
                table: "Usuarios",
                column: "Correo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_NumeroControl",
                table: "Usuarios",
                column: "NumeroControl",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Carreras_Clave",
                table: "Carreras",
                column: "Clave",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Usuarios_Correo",
                table: "Usuarios");

            migrationBuilder.DropIndex(
                name: "IX_Usuarios_NumeroControl",
                table: "Usuarios");

            migrationBuilder.DropIndex(
                name: "IX_Carreras_Clave",
                table: "Carreras");

            migrationBuilder.DropColumn(
                name: "NumeroControl",
                table: "Usuarios");

            migrationBuilder.DropColumn(
                name: "Clave",
                table: "Carreras");
        }
    }
}
