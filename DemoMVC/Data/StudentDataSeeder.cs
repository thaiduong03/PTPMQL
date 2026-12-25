using System.Data;
using DemoMVC.Models;
using Microsoft.EntityFrameworkCore;

namespace DemoMVC.Data;

public static class StudentDataSeeder
{
    private const int SeedAcademicYear = 2026;
    private const int SeedStudentCount = 100;
    private const string SeedTrainingCode = "99";
    private const string SeedMajorCode = "99";

    public static async Task EnsureSeedBatchAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>()
            .CreateLogger(nameof(StudentDataSeeder));
        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var khoaIds = await context.Khoas
            .OrderBy(khoa => khoa.Id)
            .Select(khoa => khoa.Id)
            .ToArrayAsync();
        if (khoaIds.Length == 0)
        {
            throw new InvalidOperationException("Không thể tạo sinh viên mẫu vì cơ sở dữ liệu chưa có khoa.");
        }

        var prefix = $"{SeedAcademicYear % 100:00}{SeedTrainingCode}{SeedMajorCode}";
        var seedCodes = Enumerable.Range(1, SeedStudentCount)
            .Select(sequence => prefix + sequence.ToString("D4"))
            .ToArray();
        var existingCodes = (await context.SinhViens
            .Where(sinhVien => seedCodes.Contains(sinhVien.MaSinhVien))
            .Select(sinhVien => sinhVien.MaSinhVien)
            .ToListAsync())
            .ToHashSet(StringComparer.Ordinal);

        if (existingCodes.Count == SeedStudentCount)
        {
            await transaction.CommitAsync();
            logger.LogInformation("The automatic student seed batch is already present.");
            return;
        }

        var familyNames = new[]
        {
            "Nguyễn Văn", "Trần Thị", "Lê Văn", "Phạm Thị", "Hoàng Văn",
            "Phan Thị", "Vũ Văn", "Đặng Thị", "Bùi Văn", "Đỗ Thị"
        };
        var givenNames = new[]
        {
            "An", "Bình", "Chi", "Dũng", "Giang",
            "Hà", "Hùng", "Linh", "Minh", "Trang"
        };

        for (var index = 0; index < SeedStudentCount; index++)
        {
            var code = seedCodes[index];
            if (existingCodes.Contains(code))
            {
                continue;
            }

            context.SinhViens.Add(new SinhVien
            {
                MaSinhVien = code,
                HoTen = $"{familyNames[index % familyNames.Length]} {givenNames[index / familyNames.Length]}",
                NamNhapHoc = SeedAcademicYear,
                MaHeDaoTao = SeedTrainingCode,
                MaNganh = SeedMajorCode,
                KhoaId = khoaIds[index % khoaIds.Length]
            });
        }

        await context.SaveChangesAsync();
        await transaction.CommitAsync();
        logger.LogInformation("Added {Count} students in the automatic seed batch.", SeedStudentCount - existingCodes.Count);
    }
}
