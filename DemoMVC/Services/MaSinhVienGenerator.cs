using DemoMVC.Data;
using Microsoft.EntityFrameworkCore;

namespace DemoMVC.Services;

/// <summary>
/// Sinh mã sinh viên 10 chữ số: 2 số cuối năm nhập học + mã hệ đào tạo (2 số)
/// + mã ngành (2 số) + số thứ tự 4 chữ số (lớn nhất hiện có + 1).
/// Dùng chung cho chức năng thêm sinh viên và import Excel.
/// </summary>
public class MaSinhVienGenerator
{
    public const int MaxSequence = 9999;

    private readonly ApplicationDbContext _context;

    // Số thứ tự đã cấp trong phạm vi một request (một lần import có thể cấp nhiều mã cùng prefix).
    private readonly Dictionary<string, int> _lastSequences = new(StringComparer.Ordinal);

    public MaSinhVienGenerator(ApplicationDbContext context) => _context = context;

    public static string BuildPrefix(int namNhapHoc, string maHeDaoTao, string maNganh) =>
        $"{namNhapHoc % 100:00}{maHeDaoTao}{maNganh}";

    /// <summary>
    /// Cấp mã tiếp theo cho tổ hợp năm/hệ/ngành, hoặc null nếu đã hết số thứ tự.
    /// Các lần gọi tiếp theo với cùng prefix trong cùng request sẽ cấp mã kế tiếp.
    /// </summary>
    public async Task<string?> NextAsync(int namNhapHoc, string maHeDaoTao, string maNganh)
    {
        var prefix = BuildPrefix(namNhapHoc, maHeDaoTao, maNganh);
        if (!_lastSequences.TryGetValue(prefix, out var lastSequence))
        {
            lastSequence = await LoadLastSequenceAsync(prefix);
        }

        var next = lastSequence + 1;
        if (next > MaxSequence)
        {
            return null;
        }

        _lastSequences[prefix] = next;
        return prefix + next.ToString("D4");
    }

    /// <summary>Quên các số thứ tự đã cấp, để lần gọi sau đọc lại từ database.</summary>
    public void Reset() => _lastSequences.Clear();

    private async Task<int> LoadLastSequenceAsync(string prefix)
    {
        var existingCodes = await _context.SinhViens
            .Where(s => s.MaSinhVien.StartsWith(prefix))
            .Select(s => s.MaSinhVien)
            .ToListAsync();

        var lastSequence = 0;
        foreach (var existingCode in existingCodes)
        {
            if (existingCode.Length == 10 &&
                existingCode.AsSpan(prefix.Length, 4).ToString().All(char.IsAsciiDigit) &&
                int.TryParse(existingCode.AsSpan(prefix.Length, 4), out var sequence))
            {
                lastSequence = Math.Max(lastSequence, sequence);
            }
        }

        return lastSequence;
    }
}
