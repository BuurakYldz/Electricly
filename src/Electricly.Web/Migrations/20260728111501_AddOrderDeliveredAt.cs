using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Electricly.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderDeliveredAt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DeliveredAt",
                table: "Orders",
                type: "timestamp with time zone",
                nullable: true);

            // Teslim edilmiş mevcut siparişlerde gerçek teslim anı bilinmiyor; sipariş tarihi
            // en yakın bilinen değer olarak kullanılır (cayma süresi hesabı için)
            migrationBuilder.Sql("""
                UPDATE "Orders" SET "DeliveredAt" = "OrderDate" WHERE "Status" = 3;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DeliveredAt",
                table: "Orders");
        }
    }
}
