using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EcommerceAnalytics.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddImmutableCalculationBatches : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ProductMetricSnapshots_ImportBatchId",
                table: "ProductMetricSnapshots");

            migrationBuilder.DropIndex(
                name: "IX_ProductMetricSnapshots_ShopId_ReportDate_ProductId",
                table: "ProductMetricSnapshots");

            migrationBuilder.AddColumn<bool>(
                name: "AutoIncludeNewProducts",
                table: "Shops",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "BatchCalculationSummaries",
                columns: table => new
                {
                    ImportBatchId = table.Column<Guid>(type: "TEXT", nullable: false),
                    RevenueOrdered = table.Column<string>(type: "TEXT", nullable: false),
                    ProductViews = table.Column<long>(type: "INTEGER", nullable: false),
                    ProductClicks = table.Column<long>(type: "INTEGER", nullable: false),
                    OrdersPlaced = table.Column<long>(type: "INTEGER", nullable: false),
                    SelectedProductCount = table.Column<int>(type: "INTEGER", nullable: false),
                    ProductWithDataCount = table.Column<int>(type: "INTEGER", nullable: false),
                    MissingProductCount = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BatchCalculationSummaries", x => x.ImportBatchId);
                    table.ForeignKey(
                        name: "FK_BatchCalculationSummaries_ImportBatches_ImportBatchId",
                        column: x => x.ImportBatchId,
                        principalTable: "ImportBatches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BatchProductCalculationDetails",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ImportBatchId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ProductId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ProductCode = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    ProductName = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: false),
                    RevenueOrdered = table.Column<string>(type: "TEXT", nullable: true),
                    ProductViews = table.Column<long>(type: "INTEGER", nullable: true),
                    ProductClicks = table.Column<long>(type: "INTEGER", nullable: true),
                    OrdersPlaced = table.Column<long>(type: "INTEGER", nullable: true),
                    HasData = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BatchProductCalculationDetails", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BatchProductCalculationDetails_ImportBatches_ImportBatchId",
                        column: x => x.ImportBatchId,
                        principalTable: "ImportBatches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProductMetricSnapshots_ImportBatchId_ProductId",
                table: "ProductMetricSnapshots",
                columns: new[] { "ImportBatchId", "ProductId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductMetricSnapshots_ShopId_ReportDate_ProductId",
                table: "ProductMetricSnapshots",
                columns: new[] { "ShopId", "ReportDate", "ProductId" });

            migrationBuilder.CreateIndex(
                name: "IX_BatchProductCalculationDetails_ImportBatchId_ProductId",
                table: "BatchProductCalculationDetails",
                columns: new[] { "ImportBatchId", "ProductId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BatchCalculationSummaries");

            migrationBuilder.DropTable(
                name: "BatchProductCalculationDetails");

            migrationBuilder.DropIndex(
                name: "IX_ProductMetricSnapshots_ImportBatchId_ProductId",
                table: "ProductMetricSnapshots");

            migrationBuilder.DropIndex(
                name: "IX_ProductMetricSnapshots_ShopId_ReportDate_ProductId",
                table: "ProductMetricSnapshots");

            migrationBuilder.DropColumn(
                name: "AutoIncludeNewProducts",
                table: "Shops");

            migrationBuilder.CreateIndex(
                name: "IX_ProductMetricSnapshots_ImportBatchId",
                table: "ProductMetricSnapshots",
                column: "ImportBatchId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductMetricSnapshots_ShopId_ReportDate_ProductId",
                table: "ProductMetricSnapshots",
                columns: new[] { "ShopId", "ReportDate", "ProductId" },
                unique: true);
        }
    }
}
