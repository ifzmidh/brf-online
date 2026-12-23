using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrfOnline.Migrations
{
    /// <inheritdoc />
    public partial class AddUsersAuthOtpExpiresAt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "OtpExpiresAt",
                table: "UsersAuth",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OtpExpiresAt",
                table: "UsersAuth");
        }
    }
}
