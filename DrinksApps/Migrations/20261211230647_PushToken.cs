using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DrinksApps.Migrations
{
    /// <inheritdoc />
    public partial class PushToken : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PushToken",
                table: "Usuarios",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PushToken",
                table: "Usuarios");
        }
    }
}
