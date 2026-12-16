using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EsraAtolye.Infrastructure.Common.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CatalogIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_products_category_id",
                schema: "catalog",
                table: "products");

            migrationBuilder.CreateIndex(
                name: "ix_products_category_id_price",
                schema: "catalog",
                table: "products",
                columns: new[] { "category_id", "price" });

            migrationBuilder.Sql(
                "CREATE INDEX ix_fabrics_lower_type_lower_color ON catalog.fabrics (lower(type), lower(color));");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "DROP INDEX IF EXISTS catalog.ix_fabrics_lower_type_lower_color;");

            migrationBuilder.DropIndex(
                name: "ix_products_category_id_price",
                schema: "catalog",
                table: "products");

            migrationBuilder.CreateIndex(
                name: "ix_products_category_id",
                schema: "catalog",
                table: "products",
                column: "category_id");
        }
    }
}
