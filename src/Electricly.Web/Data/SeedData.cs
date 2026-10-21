using Electricly.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Electricly.Web.Data;

public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await context.Database.MigrateAsync();

        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in new[] { "Admin", "Customer", "Company" })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        const string adminEmail = "admin@electricly.com";
        var adminUser = await userManager.FindByEmailAsync(adminEmail);
        if (adminUser is null)
        {
            adminUser = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                FirstName = "Admin",
                LastName = "Electricly",
                EmailConfirmed = true
            };
            await userManager.CreateAsync(adminUser, "Admin123!");
            await userManager.AddToRoleAsync(adminUser, "Admin");
        }

        if (!await context.Coupons.AnyAsync())
        {
            context.Coupons.Add(new Coupon { Code = "HOSGELDIN10", DiscountPercentage = 10, IsActive = true });
            await context.SaveChangesAsync();
        }

        if (!await context.PlatformSettings.AnyAsync())
        {
            context.PlatformSettings.Add(new PlatformSetting { DefaultCommissionRate = 10.00m });
            await context.SaveChangesAsync();
        }

        if (await context.Categories.AnyAsync())
        {
            return;
        }

        var kablo = new Category { Name = "Kablo ve Bağlantı Elemanları", Slug = "kablo-ve-baglanti-elemanlari" };
        var aydinlatma = new Category { Name = "Aydınlatma", Slug = "aydinlatma" };
        var anahtarPriz = new Category { Name = "Anahtar ve Priz", Slug = "anahtar-ve-priz" };
        var sigorta = new Category { Name = "Sigorta ve Şalt Malzemeleri", Slug = "sigorta-ve-salt-malzemeleri" };
        var elAletleri = new Category { Name = "El Aletleri", Slug = "el-aletleri" };
        var akuPil = new Category { Name = "Akü ve Pil", Slug = "aku-ve-pil" };

        context.Categories.AddRange(kablo, aydinlatma, anahtarPriz, sigorta, elAletleri, akuPil);

        context.Products.AddRange(
            new Product { Name = "NYM 3x2.5 mm² Antigron Kablo (100m)", Slug = "nym-3x2-5-antigron-kablo", Sku = "KBL-001", Brand = "Hes Kablo", Price = 3450.00m, StockQuantity = 40, Category = kablo, Description = "Ev ve iş yeri tesisatlarında kullanılan 3x2.5 mm² NYM antigron kablo, 100 metre." },
            new Product { Name = "H07V-K 1.5 mm² Tek Damarlı Kablo (100m)", Slug = "h07vk-1-5-tek-damarli-kablo", Sku = "KBL-002", Brand = "Öznur Kablo", Price = 980.00m, StockQuantity = 60, Category = kablo, Description = "Tesisat içi kullanım için tek damarlı esnek kablo, 100 metre." },
            new Product { Name = "UTP Cat6 Ağ Kablosu (305m)", Slug = "utp-cat6-ag-kablosu", Sku = "KBL-003", Brand = "Nexans", Price = 2150.00m, StockQuantity = 25, Category = kablo, Description = "Cat6 UTP ağ kablosu, 305 metre kutu." },

            new Product { Name = "LED Panel Armatür 60x60 40W", Slug = "led-panel-armatur-60x60-40w", Sku = "AYD-001", Brand = "Philips", Price = 890.00m, StockQuantity = 50, Category = aydinlatma, Description = "Ofis ve ticari alanlar için sıva üstü/altı LED panel armatür, 40W, 6500K." },
            new Product { Name = "E27 LED Ampul 12W Beyaz Işık", Slug = "e27-led-ampul-12w", Sku = "AYD-002", Brand = "Osram", Price = 65.00m, StockQuantity = 200, Category = aydinlatma, Description = "E27 duy uyumlu 12W LED ampul, 1200 lümen." },
            new Product { Name = "LED Sensörlü Dış Mekan Projektör 50W", Slug = "led-sensorlu-projektor-50w", Sku = "AYD-003", Brand = "Nordex", Price = 540.00m, StockQuantity = 35, Category = aydinlatma, Description = "Hareket sensörlü, IP65 su geçirmez dış mekan LED projektör, 50W." },

            new Product { Name = "Viko Karre Anahtar (Tekli)", Slug = "viko-karre-anahtar-tekli", Sku = "ANP-001", Brand = "Viko", Price = 145.00m, StockQuantity = 150, Category = anahtarPriz, Description = "Beyaz renk, tekli sıva altı anahtar." },
            new Product { Name = "Viko Karre Topraklı Priz (Tekli)", Slug = "viko-karre-topakli-priz", Sku = "ANP-002", Brand = "Viko", Price = 165.00m, StockQuantity = 150, Category = anahtarPriz, Description = "Beyaz renk, topraklı tekli priz, çocuk korumalı." },
            new Product { Name = "USB Şarj Girişli Priz", Slug = "usb-sarj-girisli-priz", Sku = "ANP-003", Brand = "Schneider Electric", Price = 420.00m, StockQuantity = 60, Category = anahtarPriz, Description = "Çift USB çıkışlı topraklı priz." },

            new Product { Name = "C16 Otomatik Sigorta (Tekli)", Slug = "c16-otomatik-sigorta", Sku = "SGT-001", Brand = "Schneider Electric", Price = 210.00m, StockQuantity = 100, Category = sigorta, Description = "16A C tipi otomatik sigorta, 1 kutuplu." },
            new Product { Name = "Kaçak Akım Rölesi 40A 30mA", Slug = "kacak-akim-rolesi-40a", Sku = "SGT-002", Brand = "Legrand", Price = 890.00m, StockQuantity = 40, Category = sigorta, Description = "40A 30mA 4 kutuplu kaçak akım koruma rölesi." },
            new Product { Name = "Sigorta Kutusu 12 Modül Sıva Altı", Slug = "sigorta-kutusu-12-modul", Sku = "SGT-003", Brand = "Hager", Price = 650.00m, StockQuantity = 30, Category = sigorta, Description = "12 modüllü sıva altı sigorta dağıtım kutusu." },

            new Product { Name = "Yalıtımlı Pense Seti (5 Parça)", Slug = "yalitimli-pense-seti", Sku = "ELT-001", Brand = "Bahco", Price = 1250.00m, StockQuantity = 20, Category = elAletleri, Description = "1000V yalıtımlı 5 parça pense ve tornavida seti." },
            new Product { Name = "Dijital Multimetre", Slug = "dijital-multimetre", Sku = "ELT-002", Brand = "Fluke", Price = 2450.00m, StockQuantity = 15, Category = elAletleri, Description = "AC/DC voltaj, akım ve direnç ölçümü yapabilen dijital multimetre." },
            new Product { Name = "Kablo Soyma ve Sıkma Pensesi", Slug = "kablo-soyma-sikma-pensesi", Sku = "ELT-003", Brand = "Knipex", Price = 780.00m, StockQuantity = 25, Category = elAletleri, Description = "Otomatik kablo soyma ve konnektör sıkma pensesi." },

            new Product { Name = "12V 7Ah Kuru Akü", Slug = "12v-7ah-kuru-aku", Sku = "AKU-001", Brand = "Mutlusan", Price = 480.00m, StockQuantity = 45, Category = akuPil, Description = "UPS ve alarm sistemleri için 12V 7Ah bakımsız kuru akü." },
            new Product { Name = "AA Şarjlı Pil Seti (4'lü)", Slug = "aa-sarjli-pil-seti", Sku = "AKU-002", Brand = "Panasonic", Price = 320.00m, StockQuantity = 80, Category = akuPil, Description = "2500mAh 4'lü AA şarj edilebilir pil seti." }
        );

        await context.SaveChangesAsync();
    }
}
