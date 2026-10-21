using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Electricly.Web.Data;
using Electricly.Web.Models;
using Electricly.Web.Services;

// Sunucunun işletim sistemi kültüründen bağımsız, öngörülebilir sayı ayrıştırma/biçimlendirme için sabitlenir.
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<ApplicationUser>(options => options.SignIn.RequireConfirmedAccount = false)
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();
builder.Services.AddControllersWithViews();

builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<ICartService, CartService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IReviewService, ReviewService>();
builder.Services.AddScoped<IWishlistService, WishlistService>();
builder.Services.AddScoped<ICouponService, CouponService>();
builder.Services.AddScoped<IProductImportService, ProductImportService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<ICompanyDashboardService, CompanyDashboardService>();
builder.Services.AddScoped<ICommissionReportService, CommissionReportService>();
builder.Services.AddScoped<IPayoutService, PayoutService>();
builder.Services.AddScoped<IStockService, StockService>();
builder.Services.AddScoped<IRefundService, RefundService>();
builder.Services.AddHostedService<AbandonedOrderCleanupService>();

// Ödeme sağlayıcısı: Payment:Provider = "Iyzico" ise gerçek adaptör, aksi halde simülasyon.
// iyzico anahtarları user-secrets'ta tutulur (Payment:Iyzico:ApiKey / SecretKey).
builder.Services.AddHttpContextAccessor();
builder.Services.Configure<Electricly.Web.Services.Payments.IyzicoOptions>(
    builder.Configuration.GetSection(Electricly.Web.Services.Payments.IyzicoOptions.SectionName));
if (string.Equals(builder.Configuration["Payment:Provider"], "Iyzico", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddScoped<Electricly.Web.Services.Payments.IPaymentGateway, Electricly.Web.Services.Payments.IyzicoPaymentGateway>();
}
else
{
    builder.Services.AddScoped<Electricly.Web.Services.Payments.IPaymentGateway, Electricly.Web.Services.Payments.FakePaymentGateway>();
}
builder.Services.AddScoped<IProductImageService, ProductImageService>();

var app = builder.Build();

await SeedData.InitializeAsync(app.Services);

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Products}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

app.Run();
