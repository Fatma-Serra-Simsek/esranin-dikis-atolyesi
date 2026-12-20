using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EsraAtolye.Infrastructure.Common.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TailoringTemplates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "tailoring");

            migrationBuilder.CreateTable(
                name: "garment_templates",
                schema: "tailoring",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(21)", maxLength: 21, nullable: false),
                    name = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_garment_templates", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "template_measurements",
                schema: "tailoring",
                columns: table => new
                {
                    template_id = table.Column<Guid>(type: "uuid", nullable: false),
                    measurement_code = table.Column<string>(type: "text", nullable: false),
                    is_required = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_template_measurements", x => new { x.template_id, x.measurement_code });
                    table.ForeignKey(
                        name: "fk_template_measurements_garment_templates_template_id",
                        column: x => x.template_id,
                        principalSchema: "tailoring",
                        principalTable: "garment_templates",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "template_options",
                schema: "tailoring",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    template_id = table.Column<Guid>(type: "uuid", nullable: false),
                    option_group = table.Column<string>(type: "text", nullable: false),
                    code = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_template_options", x => x.id);
                    table.ForeignKey(
                        name: "fk_template_options_garment_templates_template_id",
                        column: x => x.template_id,
                        principalSchema: "tailoring",
                        principalTable: "garment_templates",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_garment_templates_code",
                schema: "tailoring",
                table: "garment_templates",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_template_options_template_id_option_group_code",
                schema: "tailoring",
                table: "template_options",
                columns: new[] { "template_id", "option_group", "code" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "template_measurements",
                schema: "tailoring");

            migrationBuilder.DropTable(
                name: "template_options",
                schema: "tailoring");

            migrationBuilder.DropTable(
                name: "garment_templates",
                schema: "tailoring");
        }
    }
}
