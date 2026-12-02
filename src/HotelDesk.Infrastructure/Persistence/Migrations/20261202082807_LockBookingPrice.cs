using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HotelDesk.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class LockBookingPrice : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "PricePerNight",
                table: "Bookings",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            // Điền giá cho các đơn đã có: đơn đã xuất hóa đơn lấy đúng giá trên hóa đơn,
            // các đơn còn lại lấy giá hiện tại của loại phòng (giá đang được dùng khi trả phòng trước bản này).
            migrationBuilder.Sql(
                """
                UPDATE Bookings b
                JOIN Rooms r ON r.Id = b.RoomId
                JOIN RoomTypes t ON t.Id = r.RoomTypeId
                SET b.PricePerNight = t.PricePerNight;
                """);
            migrationBuilder.Sql(
                """
                UPDATE Bookings b
                JOIN Invoices i ON i.BookingId = b.Id
                SET b.PricePerNight = i.PricePerNight;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PricePerNight",
                table: "Bookings");
        }
    }
}
