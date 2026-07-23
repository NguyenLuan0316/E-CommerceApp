using ClosedXML.Excel;
using EcommerceAnalytics.Application;
using EcommerceAnalytics.Domain;
using EcommerceAnalytics.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace EcommerceAnalytics.Infrastructure.Tests;

public sealed class ProductCatalogImporterTests
{
    [Fact]
    public async Task MinimalWorkbook_UpsertsProductsAndPreservesExistingConfiguration()
    {
        await using var fixture = await DatabaseFixture.CreateAsync();
        await using (var db = await fixture.Factory.CreateDbContextAsync())
        {
            db.Products.Add(new Product
            {
                ShopId = fixture.ShopId,
                ExternalProductCode = "001",
                ImportedName = "Tên cũ",
                DisplayNameOverride = "Tên hiển thị riêng",
                Note = "Giữ ghi chú",
                IsIncludedInCalculation = true,
                IsArchived = true
            });
            await db.SaveChangesAsync();
        }

        var path = CreateWorkbook(sheet =>
        {
            sheet.Cell(1, 1).Value = "Mã sản phẩm";
            sheet.Cell(1, 2).Value = "Sản phẩm";
            sheet.Cell(2, 1).Value = "001";
            sheet.Cell(2, 2).Value = "Tên mới";
            sheet.Cell(3, 1).Value = "002";
            sheet.Cell(3, 2).Value = "Sản phẩm mới";
            sheet.Cell(4, 1).Value = "002";
            sheet.Cell(4, 2).Value = "Dòng trùng";
            sheet.Cell(5, 2).Value = "Thiếu mã";
        });

        try
        {
            var importer = new ProductCatalogImporter(fixture.Factory, NullLogger<ProductCatalogImporter>.Instance);
            var result = await importer.ImportAsync(fixture.ShopId, path, new(AutoIncludeNewProducts: true));

            Assert.Equal("Danh mục", result.SourceSheetName);
            Assert.Equal(4, result.SourceRowCount);
            Assert.Equal(2, result.ValidProductCount);
            Assert.Equal(1, result.ProductsCreated);
            Assert.Equal(1, result.ProductsUpdated);
            Assert.Equal(0, result.ProductsUnchanged);
            Assert.Equal(1, result.DuplicateRowsSkipped);
            Assert.Equal(0, result.VariantRowsSkipped);
            Assert.Equal(1, result.InvalidRowsSkipped);

            var repeated = await importer.ImportAsync(fixture.ShopId, path, new(AutoIncludeNewProducts: true));
            Assert.Equal(0, repeated.ProductsCreated);
            Assert.Equal(0, repeated.ProductsUpdated);
            Assert.Equal(2, repeated.ProductsUnchanged);

            await using var db = await fixture.Factory.CreateDbContextAsync();
            var products = await db.Products.OrderBy(x => x.ExternalProductCode).ToListAsync();
            Assert.Equal(2, products.Count);
            Assert.Equal("Tên mới", products[0].ImportedName);
            Assert.Equal("Tên hiển thị riêng", products[0].DisplayNameOverride);
            Assert.Equal("Giữ ghi chú", products[0].Note);
            Assert.True(products[0].IsIncludedInCalculation);
            Assert.True(products[0].IsArchived);
            Assert.Equal("002", products[1].ExternalProductCode);
            Assert.Equal("Sản phẩm mới", products[1].ImportedName);
            Assert.True(products[1].IsIncludedInCalculation);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task ReportWorkbook_ImportsOnlyCanonicalProductsFromPreferredSheet()
    {
        await using var fixture = await DatabaseFixture.CreateAsync();
        var result = await new ProductCatalogImporter(fixture.Factory, NullLogger<ProductCatalogImporter>.Instance)
            .ImportAsync(fixture.ShopId, FindSample(), new());

        Assert.Equal("Sản Phẩm Hiệu Quả Tốt", result.SourceSheetName);
        Assert.Equal(334, result.SourceRowCount);
        Assert.Equal(117, result.ValidProductCount);
        Assert.Equal(117, result.ProductsCreated);
        Assert.Equal(217, result.VariantRowsSkipped);
        Assert.Equal(0, result.InvalidRowsSkipped);
        await using var db = await fixture.Factory.CreateDbContextAsync();
        Assert.Equal(117, await db.Products.CountAsync());
    }

    [Fact]
    public async Task WorkbookWithoutRequiredColumns_IsRejectedWithoutWritingDatabase()
    {
        await using var fixture = await DatabaseFixture.CreateAsync();
        var path = CreateWorkbook(sheet =>
        {
            sheet.Cell(1, 1).Value = "Mã sản phẩm";
            sheet.Cell(2, 1).Value = "001";
        });

        try
        {
            var importer = new ProductCatalogImporter(fixture.Factory, NullLogger<ProductCatalogImporter>.Instance);
            var error = await Assert.ThrowsAsync<InvalidDataException>(() => importer.ImportAsync(fixture.ShopId, path, new()));
            Assert.Contains("Mã sản phẩm", error.Message);
            Assert.Contains("Sản phẩm", error.Message);
            await using var db = await fixture.Factory.CreateDbContextAsync();
            Assert.Empty(await db.Products.ToListAsync());
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static string CreateWorkbook(Action<IXLWorksheet> configure)
    {
        var path = Path.Combine(Path.GetTempPath(), $"product-catalog-{Guid.NewGuid():N}.xlsx");
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Danh mục");
        configure(sheet);
        workbook.SaveAs(path);
        return path;
    }

    private static string FindSample()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "samples", "parentskudetail.20260722_20260722.xlsx");
            if (File.Exists(candidate)) return candidate;
            directory = directory.Parent;
        }
        throw new FileNotFoundException("Thiếu file golden sample.");
    }

    private sealed class DatabaseFixture(SqliteConnection connection, TestFactory factory, Guid shopId) : IAsyncDisposable
    {
        public TestFactory Factory { get; } = factory;
        public Guid ShopId { get; } = shopId;

        public static async Task<DatabaseFixture> CreateAsync()
        {
            var connection = new SqliteConnection("Data Source=:memory:");
            await connection.OpenAsync();
            var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
            var factory = new TestFactory(options);
            await using var db = await factory.CreateDbContextAsync();
            await db.Database.EnsureCreatedAsync();
            var shop = new Shop { Name = "Test" };
            db.Shops.Add(shop);
            await db.SaveChangesAsync();
            return new(connection, factory, shop.Id);
        }

        public async ValueTask DisposeAsync() => await connection.DisposeAsync();
    }

    private sealed class TestFactory(DbContextOptions<AppDbContext> options) : IDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext() => new(options);
        public Task<AppDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default) => Task.FromResult(CreateDbContext());
    }
}
