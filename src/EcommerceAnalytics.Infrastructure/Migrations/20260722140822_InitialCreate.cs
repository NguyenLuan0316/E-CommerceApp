using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EcommerceAnalytics.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ComparisonRules",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    IsEnabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    RuleType = table.Column<int>(type: "INTEGER", nullable: false),
                    DayOfMonth = table.Column<int>(type: "INTEGER", nullable: true),
                    ExactMonth = table.Column<int>(type: "INTEGER", nullable: true),
                    ExactDay = table.Column<int>(type: "INTEGER", nullable: true),
                    ComparisonMode = table.Column<int>(type: "INTEGER", nullable: false),
                    Priority = table.Column<int>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ComparisonRules", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Shops",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Marketplace = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Shops", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ImportBatches",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ShopId = table.Column<Guid>(type: "TEXT", nullable: false),
                    FileName = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    FileHashSha256 = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    PeriodStart = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    PeriodEnd = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    SourceSheetName = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    ImportedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    TotalSheetCount = table.Column<int>(type: "INTEGER", nullable: false),
                    TotalRawRows = table.Column<long>(type: "INTEGER", nullable: false),
                    CanonicalRowCount = table.Column<int>(type: "INTEGER", nullable: false),
                    VariantRowCount = table.Column<int>(type: "INTEGER", nullable: false),
                    WarningCount = table.Column<int>(type: "INTEGER", nullable: false),
                    ErrorMessage = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImportBatches", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ImportBatches_Shops_ShopId",
                        column: x => x.ShopId,
                        principalTable: "Shops",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Products",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ShopId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ExternalProductCode = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    ImportedName = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: false),
                    DisplayNameOverride = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                    IsIncludedInCalculation = table.Column<bool>(type: "INTEGER", nullable: false),
                    IsArchived = table.Column<bool>(type: "INTEGER", nullable: false),
                    Note = table.Column<string>(type: "TEXT", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Products", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Products_Shops_ShopId",
                        column: x => x.ShopId,
                        principalTable: "Shops",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RawImportRows",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ImportBatchId = table.Column<Guid>(type: "TEXT", nullable: false),
                    SheetName = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    RowNumber = table.Column<int>(type: "INTEGER", nullable: false),
                    ProductCode = table.Column<string>(type: "TEXT", nullable: true),
                    VariantCode = table.Column<string>(type: "TEXT", nullable: true),
                    IsCanonicalProductRow = table.Column<bool>(type: "INTEGER", nullable: false),
                    RawColumnsJson = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RawImportRows", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RawImportRows_ImportBatches_ImportBatchId",
                        column: x => x.ImportBatchId,
                        principalTable: "ImportBatches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProductMetricSnapshots",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ImportBatchId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ShopId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ProductId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ReportDate = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    RevenueOrdered = table.Column<string>(type: "TEXT", nullable: true),
                    ProductViews = table.Column<long>(type: "INTEGER", nullable: true),
                    ProductClicks = table.Column<long>(type: "INTEGER", nullable: true),
                    OrdersPlaced = table.Column<long>(type: "INTEGER", nullable: true),
                    SourceSheetName = table.Column<string>(type: "TEXT", nullable: false),
                    SourceRowNumber = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductMetricSnapshots", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProductMetricSnapshots_ImportBatches_ImportBatchId",
                        column: x => x.ImportBatchId,
                        principalTable: "ImportBatches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProductMetricSnapshots_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ImportBatches_ShopId_FileHashSha256",
                table: "ImportBatches",
                columns: new[] { "ShopId", "FileHashSha256" });

            migrationBuilder.CreateIndex(
                name: "IX_ImportBatches_ShopId_PeriodStart_PeriodEnd_Status",
                table: "ImportBatches",
                columns: new[] { "ShopId", "PeriodStart", "PeriodEnd", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductMetricSnapshots_ImportBatchId",
                table: "ProductMetricSnapshots",
                column: "ImportBatchId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductMetricSnapshots_ProductId",
                table: "ProductMetricSnapshots",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductMetricSnapshots_ShopId_ReportDate_ProductId",
                table: "ProductMetricSnapshots",
                columns: new[] { "ShopId", "ReportDate", "ProductId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Products_ShopId_ExternalProductCode",
                table: "Products",
                columns: new[] { "ShopId", "ExternalProductCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RawImportRows_ImportBatchId_SheetName_RowNumber",
                table: "RawImportRows",
                columns: new[] { "ImportBatchId", "SheetName", "RowNumber" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ComparisonRules");

            migrationBuilder.DropTable(
                name: "ProductMetricSnapshots");

            migrationBuilder.DropTable(
                name: "RawImportRows");

            migrationBuilder.DropTable(
                name: "Products");

            migrationBuilder.DropTable(
                name: "ImportBatches");

            migrationBuilder.DropTable(
                name: "Shops");
        }
    }
}
