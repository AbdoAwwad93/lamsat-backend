using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LamsatBeauty.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class MultiItemOrders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Orders_Amounts",
                table: "Orders");

            migrationBuilder.CreateTable(
                name: "OrderItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: true),
                    ProductSlug = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    ProductName = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Color = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Quantity = table.Column<int>(type: "integer", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    LineTotal = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    DepositAmount = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderItems", x => x.Id);
                    table.CheckConstraint("CK_OrderItems_Amounts", "\"UnitPrice\" BETWEEN 0 AND 1000000 AND \"LineTotal\" BETWEEN 0 AND 10000000 AND \"DepositAmount\" BETWEEN 0 AND \"LineTotal\"");
                    table.CheckConstraint("CK_OrderItems_Quantity", "\"Quantity\" BETWEEN 1 AND 20");
                    table.ForeignKey(
                        name: "FK_OrderItems_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_OrderItems_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            // Backfill one line per existing order from its legacy
            // single-product snapshot columns, which stay in place.
            migrationBuilder.Sql("""
                INSERT INTO "OrderItems"
                    ("Id", "OrderId", "ProductId", "ProductSlug", "ProductName", "Color",
                     "Quantity", "UnitPrice", "LineTotal", "DepositAmount", "CreatedAt")
                SELECT gen_random_uuid(), o."Id", o."ProductId", p."Slug",
                       o."ItemDescription", o."ChosenColor",
                       1, o."TotalPrice", o."TotalPrice", o."DepositAmount", o."CreatedAt"
                FROM "Orders" o
                LEFT JOIN "Products" p ON p."Id" = o."ProductId"
                WHERE NOT EXISTS (
                    SELECT 1 FROM "OrderItems" i WHERE i."OrderId" = o."Id");
                """);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Orders_Amounts",
                table: "Orders",
                sql: "\"TotalPrice\" BETWEEN 0 AND 10000000 AND \"DepositAmount\" BETWEEN 0 AND \"TotalPrice\" AND \"DeliveryFee\" BETWEEN 0 AND 100000");

            migrationBuilder.CreateIndex(
                name: "IX_OrderItems_OrderId",
                table: "OrderItems",
                column: "OrderId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderItems_ProductId",
                table: "OrderItems",
                column: "ProductId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OrderItems");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Orders_Amounts",
                table: "Orders");

            // Backfill one line per existing order from its legacy
            // single-product snapshot columns, which stay in place.
            migrationBuilder.Sql("""
                INSERT INTO "OrderItems"
                    ("Id", "OrderId", "ProductId", "ProductSlug", "ProductName", "Color",
                     "Quantity", "UnitPrice", "LineTotal", "DepositAmount", "CreatedAt")
                SELECT gen_random_uuid(), o."Id", o."ProductId", p."Slug",
                       o."ItemDescription", o."ChosenColor",
                       1, o."TotalPrice", o."TotalPrice", o."DepositAmount", o."CreatedAt"
                FROM "Orders" o
                LEFT JOIN "Products" p ON p."Id" = o."ProductId"
                WHERE NOT EXISTS (
                    SELECT 1 FROM "OrderItems" i WHERE i."OrderId" = o."Id");
                """);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Orders_Amounts",
                table: "Orders",
                sql: "\"TotalPrice\" BETWEEN 0 AND 1000000 AND \"DepositAmount\" BETWEEN 0 AND \"TotalPrice\" AND \"DeliveryFee\" BETWEEN 0 AND 100000");
        }
    }
}
