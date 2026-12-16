using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WellRoute.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AgregarPaisesVisitados : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PaisesVisitados",
                columns: table => new
                {
                    UsuarioID = table.Column<int>(type: "int", nullable: false),
                    CodigoPais = table.Column<string>(type: "varchar(2)", unicode: false, maxLength: 2, nullable: false),
                    FechaRegistroUtc = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaisesVisitados", x => new { x.UsuarioID, x.CodigoPais });
                    table.ForeignKey(
                        name: "FK_PaisesVisitados_Usuarios_UsuarioID",
                        column: x => x.UsuarioID,
                        principalTable: "Usuarios",
                        principalColumn: "UsuarioID",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PaisesVisitados");
        }
    }
}
