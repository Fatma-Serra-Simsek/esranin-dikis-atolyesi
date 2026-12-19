using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EsraAtolye.Infrastructure.Common.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TailoringCustomOrders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence(
                name: "custom_order_no_seq",
                schema: "tailoring");

            migrationBuilder.CreateTable(
                name: "custom_designs",
                schema: "tailoring",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    template_id = table.Column<Guid>(type: "uuid", nullable: false),
                    fabric_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_custom_designs", x => x.id);
                    table.ForeignKey(
                        name: "fk_custom_designs_garment_template_template_id",
                        column: x => x.template_id,
                        principalSchema: "tailoring",
                        principalTable: "garment_templates",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "custom_design_selections",
                schema: "tailoring",
                columns: table => new
                {
                    design_id = table.Column<Guid>(type: "uuid", nullable: false),
                    option_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_custom_design_selections", x => new { x.design_id, x.option_id });
                    table.ForeignKey(
                        name: "fk_custom_design_selections_custom_designs_design_id",
                        column: x => x.design_id,
                        principalSchema: "tailoring",
                        principalTable: "custom_designs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_custom_design_selections_template_option_option_id",
                        column: x => x.option_id,
                        principalSchema: "tailoring",
                        principalTable: "template_options",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "custom_orders",
                schema: "tailoring",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    order_no = table.Column<string>(type: "text", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    design_id = table.Column<Guid>(type: "uuid", nullable: false),
                    measurements = table.Column<string>(type: "jsonb", nullable: false),
                    shipping_address = table.Column<string>(type: "jsonb", nullable: false),
                    tracking_no = table.Column<string>(type: "text", nullable: true),
                    status = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_custom_orders", x => x.id);
                    table.ForeignKey(
                        name: "fk_custom_orders_custom_designs_design_id",
                        column: x => x.design_id,
                        principalSchema: "tailoring",
                        principalTable: "custom_designs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "custom_order_status_history",
                schema: "tailoring",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    custom_order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    from_status = table.Column<string>(type: "text", nullable: true),
                    to_status = table.Column<string>(type: "text", nullable: false),
                    changed_by = table.Column<Guid>(type: "uuid", nullable: false),
                    changed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_custom_order_status_history", x => x.id);
                    table.ForeignKey(
                        name: "fk_custom_order_status_history_custom_orders_custom_order_id",
                        column: x => x.custom_order_id,
                        principalSchema: "tailoring",
                        principalTable: "custom_orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "quotes",
                schema: "tailoring",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    custom_order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    price = table.Column<decimal>(type: "numeric(10,2)", nullable: false),
                    delivery_days = table.Column<int>(type: "integer", nullable: false),
                    note = table.Column<string>(type: "text", nullable: true),
                    valid_until = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_quotes", x => x.id);
                    table.ForeignKey(
                        name: "fk_quotes_custom_orders_custom_order_id",
                        column: x => x.custom_order_id,
                        principalSchema: "tailoring",
                        principalTable: "custom_orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_custom_design_selections_option_id",
                schema: "tailoring",
                table: "custom_design_selections",
                column: "option_id");

            migrationBuilder.CreateIndex(
                name: "ix_custom_designs_template_id",
                schema: "tailoring",
                table: "custom_designs",
                column: "template_id");

            migrationBuilder.CreateIndex(
                name: "ix_custom_order_status_history_custom_order_id",
                schema: "tailoring",
                table: "custom_order_status_history",
                column: "custom_order_id");

            migrationBuilder.CreateIndex(
                name: "ix_custom_orders_design_id",
                schema: "tailoring",
                table: "custom_orders",
                column: "design_id");

            migrationBuilder.CreateIndex(
                name: "ix_custom_orders_order_no",
                schema: "tailoring",
                table: "custom_orders",
                column: "order_no",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_custom_orders_user_id_created_at",
                schema: "tailoring",
                table: "custom_orders",
                columns: new[] { "user_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_quotes_custom_order_id",
                schema: "tailoring",
                table: "quotes",
                column: "custom_order_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "custom_design_selections",
                schema: "tailoring");

            migrationBuilder.DropTable(
                name: "custom_order_status_history",
                schema: "tailoring");

            migrationBuilder.DropTable(
                name: "quotes",
                schema: "tailoring");

            migrationBuilder.DropTable(
                name: "custom_orders",
                schema: "tailoring");

            migrationBuilder.DropTable(
                name: "custom_designs",
                schema: "tailoring");

            migrationBuilder.DropSequence(
                name: "custom_order_no_seq",
                schema: "tailoring");
        }
    }
}
