using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PersonalAssistant.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBriefKind : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_MorningBriefs_PhoneNumber_Date",
                table: "MorningBriefs");

            migrationBuilder.AddColumn<int>(
                name: "Kind",
                table: "MorningBriefs",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_MorningBriefs_PhoneNumber_Date_Kind",
                table: "MorningBriefs",
                columns: new[] { "PhoneNumber", "Date", "Kind" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_MorningBriefs_PhoneNumber_Date_Kind",
                table: "MorningBriefs");

            migrationBuilder.DropColumn(
                name: "Kind",
                table: "MorningBriefs");

            migrationBuilder.CreateIndex(
                name: "IX_MorningBriefs_PhoneNumber_Date",
                table: "MorningBriefs",
                columns: new[] { "PhoneNumber", "Date" },
                unique: true);
        }
    }
}
