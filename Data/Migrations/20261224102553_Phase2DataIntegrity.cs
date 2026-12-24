using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LamsatBeauty.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class Phase2DataIntegrity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Customers_Phone",
                table: "Customers");

            migrationBuilder.AlterColumn<string>(
                name: "TokenHash",
                table: "RefreshTokens",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AddCheckConstraint(
                name: "CK_StoreSettings_DeliveryFee",
                table: "StoreSettings",
                sql: "\"DefaultDeliveryFee\" BETWEEN 0 AND 100000");

            migrationBuilder.AddCheckConstraint(
                name: "CK_StoreSettings_DepositPercentage",
                table: "StoreSettings",
                sql: "\"DefaultDepositPercentage\" BETWEEN 0 AND 100");

            migrationBuilder.AddCheckConstraint(
                name: "CK_StoreSettings_SingletonId",
                table: "StoreSettings",
                sql: "\"Id\" = '11111111-1111-1111-1111-111111111111'");

            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokens_FamilyId_RevokedAt",
                table: "RefreshTokens",
                columns: new[] { "FamilyId", "RevokedAt" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_RefreshTokens_Expiry",
                table: "RefreshTokens",
                sql: "\"ExpiresAt\" > \"CreatedAt\"");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Products_DepositRange",
                table: "Products",
                sql: "\"DepositAmount\" IS NULL OR (\"DepositAmount\" >= 0 AND \"DepositAmount\" <= \"Price\")");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Products_PriceRange",
                table: "Products",
                sql: "\"Price\" >= 0 AND \"Price\" <= 1000000");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Products_SlugCanonical",
                table: "Products",
                sql: "\"Slug\" <> '' AND \"Slug\" = lower(\"Slug\")");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Products_Status",
                table: "Products",
                sql: "\"Status\" IN (1, 2, 3)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Payments_Amount",
                table: "Payments",
                sql: "\"Amount\" BETWEEN 0.01 AND 1000000");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Payments_Kind",
                table: "Payments",
                sql: "\"Kind\" IN (1, 2, 3)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Payments_Method",
                table: "Payments",
                sql: "\"Method\" IN (1, 2, 3, 4)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Payments_Status",
                table: "Payments",
                sql: "\"Status\" IN (1, 2, 3)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Orders_Amounts",
                table: "Orders",
                sql: "\"TotalPrice\" BETWEEN 0 AND 1000000 AND \"DepositAmount\" BETWEEN 0 AND \"TotalPrice\" AND \"DeliveryFee\" BETWEEN 0 AND 100000");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Orders_Status",
                table: "Orders",
                sql: "\"Status\" IN (1, 2, 3, 4, 5, 6)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Orders_Type",
                table: "Orders",
                sql: "\"Type\" IN (1, 2)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrderNumberCounters_Values",
                table: "OrderNumberCounters",
                sql: "\"Year\" BETWEEN 1 AND 9999 AND \"LastNumber\" >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CustomRequests_QuoteAmounts",
                table: "CustomRequests",
                sql: "(\"QuotedPrice\" IS NULL OR \"QuotedPrice\" BETWEEN 0.01 AND 1000000) AND (\"QuotedDepositAmount\" IS NULL OR (\"QuotedPrice\" IS NOT NULL AND (\"QuotedDepositAmount\" BETWEEN 0 AND 1000000 AND \"QuotedDepositAmount\" <= \"QuotedPrice\")))");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CustomRequests_Status",
                table: "CustomRequests",
                sql: "\"Status\" IN (1, 2, 3, 4, 5, 6)");

            migrationBuilder.CreateIndex(
                name: "IX_Customers_Phone",
                table: "Customers",
                column: "Phone",
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Customers_PhoneFormat",
                table: "Customers",
                sql: "\"Phone\" ~ '^01[0125][0-9]{8}$'");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Categories_SlugCanonical",
                table: "Categories",
                sql: "\"Slug\" <> '' AND \"Slug\" = lower(\"Slug\")");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_StoreSettings_DeliveryFee",
                table: "StoreSettings");

            migrationBuilder.DropCheckConstraint(
                name: "CK_StoreSettings_DepositPercentage",
                table: "StoreSettings");

            migrationBuilder.DropCheckConstraint(
                name: "CK_StoreSettings_SingletonId",
                table: "StoreSettings");

            migrationBuilder.DropIndex(
                name: "IX_RefreshTokens_FamilyId_RevokedAt",
                table: "RefreshTokens");

            migrationBuilder.DropCheckConstraint(
                name: "CK_RefreshTokens_Expiry",
                table: "RefreshTokens");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Products_DepositRange",
                table: "Products");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Products_PriceRange",
                table: "Products");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Products_SlugCanonical",
                table: "Products");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Products_Status",
                table: "Products");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Payments_Amount",
                table: "Payments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Payments_Kind",
                table: "Payments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Payments_Method",
                table: "Payments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Payments_Status",
                table: "Payments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Orders_Amounts",
                table: "Orders");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Orders_Status",
                table: "Orders");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Orders_Type",
                table: "Orders");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OrderNumberCounters_Values",
                table: "OrderNumberCounters");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CustomRequests_QuoteAmounts",
                table: "CustomRequests");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CustomRequests_Status",
                table: "CustomRequests");

            migrationBuilder.DropIndex(
                name: "IX_Customers_Phone",
                table: "Customers");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Customers_PhoneFormat",
                table: "Customers");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Categories_SlugCanonical",
                table: "Categories");

            migrationBuilder.AlterColumn<string>(
                name: "TokenHash",
                table: "RefreshTokens",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(64)",
                oldMaxLength: 64);

            migrationBuilder.CreateIndex(
                name: "IX_Customers_Phone",
                table: "Customers",
                column: "Phone");
        }
    }
}
