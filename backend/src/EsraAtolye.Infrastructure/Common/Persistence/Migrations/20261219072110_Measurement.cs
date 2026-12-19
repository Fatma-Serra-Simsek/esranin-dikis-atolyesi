using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EsraAtolye.Infrastructure.Common.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Measurement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "measurement");

            migrationBuilder.CreateTable(
                name: "measurement_profiles",
                schema: "measurement",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_measurement_profiles", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "measurement_values",
                schema: "measurement",
                columns: table => new
                {
                    profile_id = table.Column<Guid>(type: "uuid", nullable: false),
                    measurement_code = table.Column<string>(type: "text", nullable: false),
                    value_cm = table.Column<decimal>(type: "numeric(5,1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_measurement_values", x => new { x.profile_id, x.measurement_code });
                    table.ForeignKey(
                        name: "fk_measurement_values_measurement_profiles_profile_id",
                        column: x => x.profile_id,
                        principalSchema: "measurement",
                        principalTable: "measurement_profiles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_measurement_profiles_user_id",
                schema: "measurement",
                table: "measurement_profiles",
                column: "user_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "measurement_values",
                schema: "measurement");

            migrationBuilder.DropTable(
                name: "measurement_profiles",
                schema: "measurement");
        }
    }
}
