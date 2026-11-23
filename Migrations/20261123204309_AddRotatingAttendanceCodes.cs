using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SADAssignment.Migrations
{
    /// <inheritdoc />
    public partial class AddRotatingAttendanceCodes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AttendanceCodeSecret",
                table: "Sessions",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsRegistrationOpen",
                table: "Sessions",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AttendanceCodeSecret",
                table: "Sessions");

            migrationBuilder.DropColumn(
                name: "IsRegistrationOpen",
                table: "Sessions");
        }
    }
}
