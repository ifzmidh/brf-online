using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrfOnline.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Brfs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DocumentNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    RequestType = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Department = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Facilitator = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FillDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Description_BusinessNeed = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Description_BusinessValue = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Description_PainPointAndOpportunity = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Description_ImpactIfNotFulfilled = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Description_Owner_Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Description_Owner_Level = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Description_Pic_Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Description_Pic_Email = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Description_Pic_Phone = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Description_ProposedTarget = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Description_BusinessProcessIds = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Description_AlignedWithRkWpb_Answer = table.Column<bool>(type: "bit", nullable: true),
                    Description_AlignedWithRkWpb_Remark = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Description_SystemScope = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Description_UsageFrequency = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CrossFunction_UserCountRange = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Estimation_TargetQuarter = table.Column<int>(type: "int", nullable: true),
                    Estimation_TargetYear = table.Column<int>(type: "int", nullable: true),
                    Estimation_AvailableBudget = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    AdditionalComments = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FilledBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Conclusion_Category = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Conclusion_CategoryNote = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Conclusion_Recommendation = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TotalScore = table.Column<decimal>(type: "decimal(18,2)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Brfs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Departements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Departements", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Roles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Roles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "BrfHistoryItem",
                columns: table => new
                {
                    BrfId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Timestamp = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Actor = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Action = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BrfHistoryItem", x => new { x.BrfId, x.Id });
                    table.ForeignKey(
                        name: "FK_BrfHistoryItem_Brfs_BrfId",
                        column: x => x.BrfId,
                        principalTable: "Brfs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Brfs_BusinessAnalysis",
                columns: table => new
                {
                    BrfId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Key = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Answer = table.Column<bool>(type: "bit", nullable: true),
                    Remark = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Brfs_BusinessAnalysis", x => new { x.BrfId, x.Id });
                    table.ForeignKey(
                        name: "FK_Brfs_BusinessAnalysis_Brfs_BrfId",
                        column: x => x.BrfId,
                        principalTable: "Brfs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Brfs_Items",
                columns: table => new
                {
                    CrossFunctionBrfId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Key = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Answer = table.Column<bool>(type: "bit", nullable: true),
                    Remark = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Brfs_Items", x => new { x.CrossFunctionBrfId, x.Id });
                    table.ForeignKey(
                        name: "FK_Brfs_Items_Brfs_CrossFunctionBrfId",
                        column: x => x.CrossFunctionBrfId,
                        principalTable: "Brfs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Brfs_SupportingData",
                columns: table => new
                {
                    BrfId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Key = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Answer = table.Column<bool>(type: "bit", nullable: true),
                    Remark = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Brfs_SupportingData", x => new { x.BrfId, x.Id });
                    table.ForeignKey(
                        name: "FK_Brfs_SupportingData_Brfs_BrfId",
                        column: x => x.BrfId,
                        principalTable: "Brfs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FullName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DepartmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Users_Departements_DepartmentId",
                        column: x => x.DepartmentId,
                        principalTable: "Departements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Users_Roles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "Roles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "UsersAuth",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Email = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Otp = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UsersAuth", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UsersAuth_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Users_DepartmentId",
                table: "Users",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_Users_RoleId",
                table: "Users",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "IX_UsersAuth_Email",
                table: "UsersAuth",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UsersAuth_UserId",
                table: "UsersAuth",
                column: "UserId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BrfHistoryItem");

            migrationBuilder.DropTable(
                name: "Brfs_BusinessAnalysis");

            migrationBuilder.DropTable(
                name: "Brfs_Items");

            migrationBuilder.DropTable(
                name: "Brfs_SupportingData");

            migrationBuilder.DropTable(
                name: "UsersAuth");

            migrationBuilder.DropTable(
                name: "Brfs");

            migrationBuilder.DropTable(
                name: "Users");

            migrationBuilder.DropTable(
                name: "Departements");

            migrationBuilder.DropTable(
                name: "Roles");
        }
    }
}
