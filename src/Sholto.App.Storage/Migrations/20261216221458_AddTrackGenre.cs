using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sholto.App.Storage.Migrations
{
    /// <inheritdoc />
    public partial class AddTrackGenre : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Genre",
                table: "Tracks",
                type: "TEXT",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Genre",
                table: "Tracks");
        }
    }
}
