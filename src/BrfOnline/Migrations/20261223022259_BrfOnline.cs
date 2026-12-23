using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrfOnline.Migrations
{
    /// <inheritdoc />
    public partial class BrfOnline : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "QuestionRatePriorities",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Question = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    PriorityPercentage = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuestionRatePriorities", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RatePriorities",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Rate = table.Column<int>(type: "int", nullable: false),
                    QuestionRatePriorityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BrfId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RatePriorities", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RatePriorities_Brfs_BrfId",
                        column: x => x.BrfId,
                        principalTable: "Brfs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_RatePriorities_QuestionRatePriorities_QuestionRatePriorityId",
                        column: x => x.QuestionRatePriorityId,
                        principalTable: "QuestionRatePriorities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_QuestionRatePriorities_Question",
                table: "QuestionRatePriorities",
                column: "Question",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RatePriorities_BrfId_QuestionRatePriorityId",
                table: "RatePriorities",
                columns: new[] { "BrfId", "QuestionRatePriorityId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RatePriorities_QuestionRatePriorityId",
                table: "RatePriorities",
                column: "QuestionRatePriorityId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RatePriorities");

            migrationBuilder.DropTable(
                name: "QuestionRatePriorities");
        }
    }
}
