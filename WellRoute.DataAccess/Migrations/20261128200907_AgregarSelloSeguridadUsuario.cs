using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WellRoute.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AgregarSelloSeguridadUsuario : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SelloSeguridad",
                table: "Usuarios",
                type: "nvarchar(36)",
                maxLength: 36,
                nullable: false,
                defaultValueSql: "CONVERT(nvarchar(36), NEWID())");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SelloSeguridad",
                table: "Usuarios");
        }
    }
}
