using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EsraAtolye.Infrastructure.Common.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PaymentsProviderToken : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "provider_token",
                schema: "payments",
                table: "payments",
                type: "text",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_payments_provider_token",
                schema: "payments",
                table: "payments",
                column: "provider_token");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_payments_provider_token",
                schema: "payments",
                table: "payments");

            migrationBuilder.DropColumn(
                name: "provider_token",
                schema: "payments",
                table: "payments");
        }
    }
}
