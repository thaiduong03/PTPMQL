namespace DemoMVC.Services.Import;

public enum ImportMode
{
    /// <summary>Chỉ thêm dòng mới, bỏ qua dòng trùng với dữ liệu đã có.</summary>
    BoSung = 0,

    /// <summary>Thêm dòng mới và ghi đè dữ liệu đã có khi trùng khóa.</summary>
    GhiDe = 1
}

public sealed record ImportRowError(int RowNumber, string? Column, string Message);

public sealed record ImportColumn(string Header, bool Required, string Description, string Example, bool IsText = false);

/// <summary>Một dòng đã qua validate: dữ liệu ghi được và có trùng với bản ghi đã có hay không.</summary>
public sealed record AnalyzedRow<TRow>(int RowNumber, TRow Data, bool IsDuplicate);

public sealed class ImportAnalysis<TRow>
{
    public int TotalRows { get; init; }
    public IReadOnlyList<AnalyzedRow<TRow>> ValidRows { get; init; } = Array.Empty<AnalyzedRow<TRow>>();
    public IReadOnlyList<ImportRowError> Errors { get; init; } = Array.Empty<ImportRowError>();

    public int NewCount => ValidRows.Count(r => !r.IsDuplicate);
    public int DuplicateCount => ValidRows.Count(r => r.IsDuplicate);
    public int ErrorRowCount => Errors.Select(e => e.RowNumber).Distinct().Count();
}

public sealed class ImportPreviewViewModel
{
    public string ControllerName { get; init; } = "";
    public string EntityName { get; init; } = "";
    public string Token { get; init; } = "";
    public string FileName { get; init; } = "";
    public ImportMode Mode { get; init; }
    public int TotalRows { get; init; }
    public int NewCount { get; init; }
    public int DuplicateCount { get; init; }
    public int ErrorRowCount { get; init; }
    public IReadOnlyList<ImportRowError> Errors { get; init; } = Array.Empty<ImportRowError>();

    public int WritableCount => Mode == ImportMode.GhiDe ? NewCount + DuplicateCount : NewCount;
}

public sealed class ImportFormViewModel
{
    public string ControllerName { get; init; } = "";
    public string EntityName { get; init; } = "";
    public ImportMode Mode { get; init; } = ImportMode.BoSung;
    public string? ErrorMessage { get; init; }
}

public sealed record ImportResult(int Added, int Updated, int SkippedDuplicates, int SkippedErrors);
