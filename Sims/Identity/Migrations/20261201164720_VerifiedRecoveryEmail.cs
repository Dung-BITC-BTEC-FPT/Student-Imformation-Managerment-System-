using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sims.Identity.Migrations
{
    /// <inheritdoc />
    public partial class VerifiedRecoveryEmail : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "VerifiedRecoveryEmail",
                table: "AspNetUsers",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "VerifiedRecoveryEmail",
                table: "AspNetUsers");
        }
    }
}
