using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Electricly.Web.Migrations
{
    /// <inheritdoc />
    public partial class BackfillLegacyOrderCompany : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Sipariş bölme özelliğinden önce oluşmuş siparişlerde Order.CompanyId boş kalmıştı.
            // Tüm kalemleri tek firmaya ait olan eski siparişlerin CompanyId'sini doldur ki
            // hakediş hesabına ve satıcı paneline dahil olsunlar.
            migrationBuilder.Sql("""
                UPDATE "Orders" o
                SET "CompanyId" = sub.company_id
                FROM (
                    SELECT oi."OrderId" AS order_id, MIN(oi."CompanyId") AS company_id
                    FROM "OrderItems" oi
                    GROUP BY oi."OrderId"
                    HAVING COUNT(DISTINCT oi."CompanyId") = 1
                       AND COUNT(*) FILTER (WHERE oi."CompanyId" IS NULL) = 0
                ) sub
                WHERE o."Id" = sub.order_id
                  AND o."CompanyId" IS NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
