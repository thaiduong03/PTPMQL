using DemoMVC.Controllers;
using Microsoft.AspNetCore.Mvc;

namespace DemoMVC.Services.Import;

/// <summary>
/// Luồng import dùng chung cho các controller: tải file mẫu, chọn file, xem trước
/// (validate và báo lỗi theo dòng) rồi xác nhận ghi.
/// </summary>
public class ImportWorkflow
{
    private const string ExcelContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private readonly ImportFileStore _fileStore;
    private readonly ILogger<ImportWorkflow> _logger;

    public ImportWorkflow(ImportFileStore fileStore, ILogger<ImportWorkflow> logger)
    {
        _fileStore = fileStore;
        _logger = logger;
    }

    public async Task<IActionResult> TemplateAsync(Controller controller, IExcelImporter importer) =>
        controller.File(await importer.CreateTemplateAsync(), ExcelContentType, importer.TemplateFileName);

    public IActionResult Form(Controller controller, IExcelImporter importer) =>
        Render(controller, importer, "_ImportModal", CreateForm(importer, ImportMode.BoSung), $"Nhập {importer.EntityName} từ Excel");

    public async Task<IActionResult> PreviewAsync(Controller controller, IExcelImporter importer, IFormFile? file, ImportMode mode)
    {
        mode = Enum.IsDefined(mode) ? mode : ImportMode.BoSung;
        var error = ValidateUpload(file);
        if (error != null)
        {
            return Render(controller, importer, "_ImportModal", CreateForm(importer, mode, error), $"Nhập {importer.EntityName} từ Excel");
        }

        var token = await _fileStore.SaveAsync(file!);
        ImportPreviewViewModel preview;
        await using (var stream = _fileStore.Open(token)!)
        {
            preview = await importer.PreviewAsync(stream, mode);
        }

        var model = new ImportPreviewViewModel
        {
            ControllerName = preview.ControllerName,
            EntityName = preview.EntityName,
            Token = token,
            FileName = Path.GetFileName(file!.FileName),
            Mode = mode,
            TotalRows = preview.TotalRows,
            NewCount = preview.NewCount,
            DuplicateCount = preview.DuplicateCount,
            ErrorRowCount = preview.ErrorRowCount,
            Errors = preview.Errors
        };
        if (model.WritableCount == 0)
        {
            _fileStore.Delete(token);
        }

        return Render(controller, importer, "_ImportPreview", model, $"Xem trước dữ liệu {importer.EntityName}");
    }

    public async Task<IActionResult> ConfirmAsync(Controller controller, IExcelImporter importer, string? token, ImportMode mode)
    {
        mode = Enum.IsDefined(mode) ? mode : ImportMode.BoSung;
        ImportResult result;
        await using (var stream = _fileStore.Open(token))
        {
            if (stream == null)
            {
                return Fail(controller, importer, "File đã hết hạn hoặc không tồn tại. Vui lòng tải file lên lại.");
            }

            try
            {
                result = await importer.ImportAsync(stream, mode);
            }
            catch (ImportWriteException exception)
            {
                _logger.LogWarning(exception, "Import into {Controller} failed.", importer.ControllerName);
                return Fail(controller, importer, exception.Message);
            }
        }

        _fileStore.Delete(token);

        var parts = new List<string> { $"thêm mới {result.Added}" };
        if (mode == ImportMode.GhiDe) parts.Add($"ghi đè {result.Updated}");
        if (result.SkippedDuplicates > 0) parts.Add($"bỏ qua {result.SkippedDuplicates} dòng trùng");
        if (result.SkippedErrors > 0) parts.Add($"bỏ qua {result.SkippedErrors} dòng lỗi");
        var message = $"Đã nhập {importer.EntityName} từ Excel: {string.Join(", ", parts)}.";

        controller.TempData["SuccessMessage"] = message;
        if (controller.Request.IsAjaxRequest())
            return controller.Json(new { success = true, message });

        return controller.RedirectToAction(importer.ListAction);
    }

    private IActionResult Fail(Controller controller, IExcelImporter importer, string message)
    {
        if (controller.Request.IsAjaxRequest())
            return new ConflictObjectResult(new { message });

        controller.TempData["ErrorMessage"] = message;
        return controller.RedirectToAction(importer.ListAction);
    }

    private static string? ValidateUpload(IFormFile? file)
    {
        if (file == null || file.Length == 0)
            return "Vui lòng chọn file Excel (.xlsx).";
        if (!string.Equals(Path.GetExtension(file.FileName), ".xlsx", StringComparison.OrdinalIgnoreCase))
            return "Chỉ hỗ trợ file Excel định dạng .xlsx.";
        if (file.Length > ImportFileStore.MaxFileSize)
            return $"File vượt quá {ImportFileStore.MaxFileSize / 1024 / 1024} MB.";
        return null;
    }

    private static ImportFormViewModel CreateForm(IExcelImporter importer, ImportMode mode, string? error = null) =>
        new()
        {
            ControllerName = importer.ControllerName,
            EntityName = importer.EntityName,
            Mode = mode,
            ErrorMessage = error
        };

    private static IActionResult Render(Controller controller, IExcelImporter importer, string partialName, object model, string title)
    {
        if (controller.Request.IsAjaxRequest())
            return controller.PartialView(partialName, model);

        controller.ViewData["Title"] = title;
        controller.ViewData["FormPartial"] = partialName;
        controller.ViewData["BackAction"] = importer.ListAction;
        return controller.View("_StandaloneForm", model);
    }
}
