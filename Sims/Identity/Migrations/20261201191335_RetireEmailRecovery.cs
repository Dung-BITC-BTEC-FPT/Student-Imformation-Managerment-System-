using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sims.Identity.Migrations
{
    /// <inheritdoc />
    public partial class RetireEmailRecovery : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Retire the column from the EF model while preserving existing databases
            // and compatibility with application builds that still map it.
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The previous model can still use the physically retained column.
        }
    }
}
