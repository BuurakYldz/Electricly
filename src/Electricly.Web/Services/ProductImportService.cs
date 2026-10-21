using System.Globalization;
using ClosedXML.Excel;
using Electricly.Web.Data;
using Electricly.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Electricly.Web.Services;

public class ProductImportService(ApplicationDbContext context) : IProductImportService
{
    private static readonly string[] RequiredColumns = ["Name", "Sku", "Price", "CategoryName"];

    public async Task<ProductImportResult> ImportAsync(Stream fileStream, string fileName)
    {
        var result = new ProductImportResult();
        var extension = Path.GetExtension(fileName).ToLowerInvariant();

        List<Dictionary<string, string>> rows;
        try
        {
            rows = extension switch
            {
                ".xlsx" => ReadExcelRows(fileStream),
                ".csv" => ReadCsvRows(fileStream),
                _ => throw new InvalidOperationException("Desteklenmeyen dosya türü. Lütfen .csv veya .xlsx dosyası yükleyin.")
            };
        }
        catch (InvalidOperationException ex)
        {
            result.Errors.Add(ex.Message);
            return result;
        }

        if (rows.Count == 0)
        {
            result.Errors.Add("Dosyada işlenecek satır bulunamadı.");
            return result;
        }

        var missingColumns = RequiredColumns.Where(c => !rows[0].ContainsKey(c)).ToList();
        if (missingColumns.Count > 0)
        {
            result.Errors.Add($"Eksik zorunlu sütun(lar): {string.Join(", ", missingColumns)}");
            return result;
        }

        var categories = await context.Categories.ToListAsync();
        var existingProducts = await context.Products.ToDictionaryAsync(p => p.Sku, StringComparer.OrdinalIgnoreCase);
        var usedSkus = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < rows.Count; i++)
        {
            var rowNumber = i + 2; // 1-indexed + header row
            var row = rows[i];

            var name = row.GetValueOrDefault("Name", "").Trim();
            var sku = row.GetValueOrDefault("Sku", "").Trim();
            var categoryName = row.GetValueOrDefault("CategoryName", "").Trim();
            var priceRaw = row.GetValueOrDefault("Price", "").Trim();

            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(sku) || string.IsNullOrWhiteSpace(categoryName) || string.IsNullOrWhiteSpace(priceRaw))
            {
                result.Errors.Add($"Satır {rowNumber}: Name, Sku, Price ve CategoryName zorunludur.");
                continue;
            }

            if (!decimal.TryParse(priceRaw, NumberStyles.Number, CultureInfo.InvariantCulture, out var price) || price <= 0)
            {
                result.Errors.Add($"Satır {rowNumber}: Geçersiz fiyat '{priceRaw}'.");
                continue;
            }

            var category = categories.FirstOrDefault(c => string.Equals(c.Name, categoryName, StringComparison.OrdinalIgnoreCase));
            if (category is null)
            {
                result.Errors.Add($"Satır {rowNumber}: '{categoryName}' adında kategori bulunamadı.");
                continue;
            }

            if (!usedSkus.Add(sku))
            {
                result.Errors.Add($"Satır {rowNumber}: '{sku}' SKU'su dosya içinde tekrarlanıyor.");
                continue;
            }

            var stockQuantity = ParseIntOrDefault(row.GetValueOrDefault("StockQuantity", ""), 0);
            var lowStockThreshold = ParseIntOrDefault(row.GetValueOrDefault("LowStockThreshold", ""), 10);
            var isActive = ParseBoolOrDefault(row.GetValueOrDefault("IsActive", ""), true);
            var slug = row.GetValueOrDefault("Slug", "").Trim();
            if (string.IsNullOrWhiteSpace(slug))
            {
                slug = Slugify(name);
            }

            if (existingProducts.TryGetValue(sku, out var existing))
            {
                existing.Name = name;
                existing.Slug = slug;
                existing.Brand = NullIfEmpty(row.GetValueOrDefault("Brand", ""));
                existing.Description = NullIfEmpty(row.GetValueOrDefault("Description", ""));
                existing.Price = price;
                existing.StockQuantity = stockQuantity;
                existing.LowStockThreshold = lowStockThreshold;
                existing.ImageUrl = NullIfEmpty(row.GetValueOrDefault("ImageUrl", ""));
                existing.IsActive = isActive;
                existing.CategoryId = category.Id;
                result.Updated++;
            }
            else
            {
                var product = new Product
                {
                    Name = name,
                    Sku = sku,
                    Slug = slug,
                    Brand = NullIfEmpty(row.GetValueOrDefault("Brand", "")),
                    Description = NullIfEmpty(row.GetValueOrDefault("Description", "")),
                    Price = price,
                    StockQuantity = stockQuantity,
                    LowStockThreshold = lowStockThreshold,
                    ImageUrl = NullIfEmpty(row.GetValueOrDefault("ImageUrl", "")),
                    IsActive = isActive,
                    CategoryId = category.Id
                };
                context.Products.Add(product);
                existingProducts[sku] = product;
                result.Created++;
            }
        }

        if (result.Created > 0 || result.Updated > 0)
        {
            await context.SaveChangesAsync();
        }

        return result;
    }

    private static List<Dictionary<string, string>> ReadCsvRows(Stream stream)
    {
        using var reader = new StreamReader(stream);
        var lines = new List<List<string>>();
        while (!reader.EndOfStream)
        {
            var line = reader.ReadLine();
            if (line is null)
            {
                break;
            }

            if (lines.Count == 0 && line.Length > 0 && line[0] == '﻿')
            {
                line = line[1..];
            }

            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            lines.Add(ParseCsvLine(line));
        }

        if (lines.Count == 0)
        {
            return new List<Dictionary<string, string>>();
        }

        var headers = lines[0].Select(h => h.Trim()).ToList();
        var rows = new List<Dictionary<string, string>>();
        for (var i = 1; i < lines.Count; i++)
        {
            var dict = new Dictionary<string, string>();
            for (var col = 0; col < headers.Count && col < lines[i].Count; col++)
            {
                dict[headers[col]] = lines[i][col];
            }

            rows.Add(dict);
        }

        return rows;
    }

    private static List<string> ParseCsvLine(string line)
    {
        var fields = new List<string>();
        var current = new System.Text.StringBuilder();
        var inQuotes = false;

        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < line.Length && line[i + 1] == '"')
                    {
                        current.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    current.Append(c);
                }
            }
            else if (c == '"')
            {
                inQuotes = true;
            }
            else if (c == ',')
            {
                fields.Add(current.ToString());
                current.Clear();
            }
            else
            {
                current.Append(c);
            }
        }

        fields.Add(current.ToString());
        return fields;
    }

    private static List<Dictionary<string, string>> ReadExcelRows(Stream stream)
    {
        using var workbook = new XLWorkbook(stream);
        var worksheet = workbook.Worksheets.First();
        var usedRange = worksheet.RangeUsed();
        if (usedRange is null)
        {
            return new List<Dictionary<string, string>>();
        }

        var headerRow = usedRange.FirstRow();
        var headers = headerRow.Cells().Select(c => c.GetString().Trim()).ToList();

        var rows = new List<Dictionary<string, string>>();
        foreach (var row in usedRange.RowsUsed().Skip(1))
        {
            var dict = new Dictionary<string, string>();
            for (var col = 0; col < headers.Count; col++)
            {
                dict[headers[col]] = row.Cell(col + 1).GetString().Trim();
            }

            rows.Add(dict);
        }

        return rows;
    }

    private static int ParseIntOrDefault(string value, int defaultValue) =>
        int.TryParse(value.Trim(), out var result) ? result : defaultValue;

    private static bool ParseBoolOrDefault(string value, bool defaultValue)
    {
        value = value.Trim();
        if (string.IsNullOrEmpty(value))
        {
            return defaultValue;
        }

        return value.Equals("true", StringComparison.OrdinalIgnoreCase) ||
               value.Equals("1", StringComparison.OrdinalIgnoreCase) ||
               value.Equals("evet", StringComparison.OrdinalIgnoreCase);
    }

    private static string? NullIfEmpty(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string Slugify(string value)
    {
        var map = new Dictionary<char, char>
        {
            ['ı'] = 'i', ['İ'] = 'i', ['ş'] = 's', ['Ş'] = 's', ['ğ'] = 'g', ['Ğ'] = 'g',
            ['ü'] = 'u', ['Ü'] = 'u', ['ö'] = 'o', ['Ö'] = 'o', ['ç'] = 'c', ['Ç'] = 'c'
        };

        var chars = value.ToLowerInvariant().Select(c => map.TryGetValue(c, out var replacement) ? replacement : c);
        var slug = new string(chars.ToArray());
        slug = System.Text.RegularExpressions.Regex.Replace(slug, "[^a-z0-9]+", "-").Trim('-');
        return slug;
    }
}
