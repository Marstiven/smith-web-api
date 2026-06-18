using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InventoryAPI.Migrations
{
    /// <inheritdoc />
    public partial class FixCatalogAndServiceRelationships : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Category",
                table: "Products");

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "Services",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "id_category",
                table: "Services",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "Products",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "id_product_category",
                table: "Products",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_Services_id_category",
                table: "Services",
                column: "id_category");

            migrationBuilder.CreateIndex(
                name: "IX_Products_id_product_category",
                table: "Products",
                column: "id_product_category");

            migrationBuilder.AddForeignKey(
                name: "FK_Products_ProductsCategories_id_product_category",
                table: "Products",
                column: "id_product_category",
                principalTable: "ProductsCategories",
                principalColumn: "Id_category",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Services_ServicesCategories_id_category",
                table: "Services",
                column: "id_category",
                principalTable: "ServicesCategories",
                principalColumn: "Id_category",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Products_ProductsCategories_id_product_category",
                table: "Products");

            migrationBuilder.DropForeignKey(
                name: "FK_Services_ServicesCategories_id_category",
                table: "Services");

            migrationBuilder.DropIndex(
                name: "IX_Services_id_category",
                table: "Services");

            migrationBuilder.DropIndex(
                name: "IX_Products_id_product_category",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "Services");

            migrationBuilder.DropColumn(
                name: "id_category",
                table: "Services");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "id_product_category",
                table: "Products");

            migrationBuilder.AddColumn<string>(
                name: "Category",
                table: "Products",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }
    }
}
