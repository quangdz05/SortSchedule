using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SortSchedule.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddStudentGroupYear : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Year",
                table: "StudentGroups",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsAutoPlaceFailed",
                table: "Lessons",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Year",
                table: "StudentGroups");

            migrationBuilder.DropColumn(
                name: "IsAutoPlaceFailed",
                table: "Lessons");
        }
    }
}
