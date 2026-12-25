using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace DemoMVC.Migrations
{
    /// <inheritdoc />
    public partial class UpdateDanhSachKhoa : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Khoas",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "MoTa", "TenKhoa" },
                values: new object[] { "Đào tạo và nghiên cứu lĩnh vực dầu khí và năng lượng.", "Khoa Dầu khí và Năng lượng" });

            migrationBuilder.UpdateData(
                table: "Khoas",
                keyColumn: "Id",
                keyValue: 6,
                columns: new[] { "MoTa", "TenKhoa" },
                values: new object[] { "Đào tạo và nghiên cứu lĩnh vực khoa học và kỹ thuật địa chất.", "Khoa Khoa học và Kỹ thuật Địa chất" });

            migrationBuilder.InsertData(
                table: "Khoas",
                columns: new[] { "Id", "MaKhoa", "MoTa", "TenKhoa" },
                values: new object[,]
                {
                    { 9, "DXD", "Đào tạo và nghiên cứu lĩnh vực xây dựng.", "Khoa Xây dựng" },
                    { 10, "DCB", "Giảng dạy và nghiên cứu các môn khoa học cơ bản.", "Khoa Khoa học cơ bản" },
                    { 11, "DLL", "Giảng dạy và nghiên cứu các môn lý luận chính trị.", "Khoa Lý luận chính trị" },
                    { 12, "DQP", "Giảng dạy giáo dục quốc phòng và an ninh.", "Khoa Giáo dục Quốc phòng" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Khoas",
                keyColumn: "Id",
                keyValue: 9);

            migrationBuilder.DeleteData(
                table: "Khoas",
                keyColumn: "Id",
                keyValue: 10);

            migrationBuilder.DeleteData(
                table: "Khoas",
                keyColumn: "Id",
                keyValue: 11);

            migrationBuilder.DeleteData(
                table: "Khoas",
                keyColumn: "Id",
                keyValue: 12);

            migrationBuilder.UpdateData(
                table: "Khoas",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "MoTa", "TenKhoa" },
                values: new object[] { "Đào tạo và nghiên cứu lĩnh vực dầu khí.", "Khoa Dầu khí" });

            migrationBuilder.UpdateData(
                table: "Khoas",
                keyColumn: "Id",
                keyValue: 6,
                columns: new[] { "MoTa", "TenKhoa" },
                values: new object[] { "Đào tạo và nghiên cứu lĩnh vực địa chất.", "Khoa Địa chất" });
        }
    }
}
