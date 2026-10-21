using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Electricly.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddCompanyPaymentFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Iban",
                table: "Companies",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SubMerchantKey",
                table: "Companies",
                type: "text",
                nullable: true);

            // Ödeme adımı olmadan oluşturulmuş mevcut siparişler ödenmiş sayılır; böylece
            // hakediş ve satıcı ekranlarına PaymentStatus == Paid koşulu eklendiğinde kaybolmazlar
            migrationBuilder.Sql("""
                UPDATE "Orders" SET "PaymentStatus" = 1 WHERE "PaymentStatus" = 0;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Iban",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "SubMerchantKey",
                table: "Companies");
        }
    }
}
