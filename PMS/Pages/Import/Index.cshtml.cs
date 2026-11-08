
using ClosedXML.Excel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PMS.Data;
using PMS.Models;
using IOPath = System.IO.Path;

namespace PMS.Pages.Import;

public class IndexModel : PageModel
{
    private readonly IWebHostEnvironment _environment;
    private readonly PmsDbContext _db;

    public IndexModel(
        IWebHostEnvironment environment,
        PmsDbContext db)
    {
        _environment = environment;
        _db = db;
    }

    [BindProperty]
    public IFormFile? ExcelFile { get; set; }

    [BindProperty]
    public int PositionId { get; set; }

    public List<PMS.Models.Position> Positions { get; set; } = new();

    public List<string> Sheets { get; set; } = new();

    [BindProperty]
    public string? SelectedSheet { get; set; }

    public List<ImportColumn> Columns { get; set; } = new();

    public List<ImportRow> PreviewRows { get; set; } = new();

    [BindProperty]
    public List<int> SelectedRows { get; set; } = new();

    [BindProperty]
    public List<int> SelectedColumns { get; set; } = new();

    public async Task<IActionResult> OnGetAsync()
    {
        await LoadPositionsAsync();

        return Page();
    }

    public async Task<IActionResult> OnPostUploadAsync()
    {
        await LoadPositionsAsync();

        if (ExcelFile == null || ExcelFile.Length == 0)
        {
            ModelState.AddModelError(
                nameof(ExcelFile),
                "Please select an Excel file.");

            return Page();
        }

        if (!string.Equals(
                IOPath.GetExtension(ExcelFile.FileName),
                ".xlsx",
                StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(
                nameof(ExcelFile),
                "Please upload an .xlsx Excel file.");

            return Page();
        }

        var filePath = GetUploadedFilePath();

        Directory.CreateDirectory(
            IOPath.GetDirectoryName(filePath)!);

        await using (var fileStream = new FileStream(
            filePath,
            FileMode.Create,
            FileAccess.Write))
        {
            await ExcelFile.CopyToAsync(fileStream);
        }

        using var workbook = new XLWorkbook(filePath);

        Sheets = workbook.Worksheets
            .Select(x => x.Name)
            .ToList();

        var firstSheet = workbook.Worksheets.FirstOrDefault();

        if (firstSheet != null)
        {
            SelectedSheet = firstSheet.Name;

            ReadWorksheet(firstSheet);
        }

        return Page();
    }

    public async Task<IActionResult> OnPostPreviewAsync()
    {
        await LoadPositionsAsync();

        var filePath = GetUploadedFilePath();

        if (!System.IO.File.Exists(filePath))
        {
            ModelState.AddModelError(
                string.Empty,
                "The uploaded Excel file was not found. Please upload it again.");

            return Page();
        }

        using var workbook = new XLWorkbook(filePath);

        Sheets = workbook.Worksheets
            .Select(x => x.Name)
            .ToList();

        if (string.IsNullOrWhiteSpace(SelectedSheet))
        {
            SelectedSheet = Sheets.FirstOrDefault();
        }

        if (!string.IsNullOrWhiteSpace(SelectedSheet))
        {
            var worksheet = workbook.Worksheets
                .FirstOrDefault(x => x.Name == SelectedSheet);

            if (worksheet != null)
            {
                ReadWorksheet(worksheet);
            }
        }

        return Page();
    }

    public async Task<IActionResult> OnPostImportAsync()
    {
        await LoadPositionsAsync();

        if (PositionId <= 0)
        {
            ModelState.AddModelError(
                nameof(PositionId),
                "Please select a position.");

            await ReloadPreviewAsync();

            return Page();
        }

        var position = await _db.Positions
            .FirstOrDefaultAsync(x => x.Id == PositionId);

        if (position == null)
        {
            ModelState.AddModelError(
                nameof(PositionId),
                "Selected position was not found.");

            await ReloadPreviewAsync();

            return Page();
        }

        var filePath = GetUploadedFilePath();

        if (!System.IO.File.Exists(filePath))
        {
            ModelState.AddModelError(
                string.Empty,
                "The uploaded Excel file was not found. Please upload it again.");

            return Page();
        }

        if (string.IsNullOrWhiteSpace(SelectedSheet))
        {
            ModelState.AddModelError(
                string.Empty,
                "Please select an Excel sheet.");

            await ReloadPreviewAsync();

            return Page();
        }

        // Required PMS columns:
        // B = Goal
        // C = Target Period
        // D = Budget Year
        // E = Target
        // F = Target Definition
        // G = KPI
        // H = Weight
        // I = Target Rule
        SelectedColumns = SelectedColumns
            .Union(new[] { 2, 3, 4, 5, 6, 7, 8, 9 })
            .Distinct()
            .ToList();

        if (SelectedRows.Count == 0)
        {
            ModelState.AddModelError(
                string.Empty,
                "Please select at least one row to import.");

            await ReloadPreviewAsync();

            return Page();
        }

        if (SelectedColumns.Count == 0)
        {
            ModelState.AddModelError(
                string.Empty,
                "Please select at least one column to import.");

            await ReloadPreviewAsync();

            return Page();
        }

        using var workbook = new XLWorkbook(filePath);

        var worksheet = workbook.Worksheets
            .FirstOrDefault(x => x.Name == SelectedSheet);

        if (worksheet == null)
        {
            ModelState.AddModelError(
                string.Empty,
                "Selected sheet was not found.");

            await ReloadPreviewAsync();

            return Page();
        }

        var usedRange = worksheet.RangeUsed();

        if (usedRange == null)
        {
            ModelState.AddModelError(
                string.Empty,
                "The selected sheet is empty.");

            await ReloadPreviewAsync();

            return Page();
        }

        var firstColumn = usedRange.FirstColumn().ColumnNumber();
        var lastColumn = usedRange.LastColumn().ColumnNumber();

        var firstRow = usedRange.FirstRow().RowNumber();
        var lastRow = usedRange.LastRow().RowNumber();

        var importedRows = 0;
        var skippedRows = 0;

        foreach (var rowNumber in SelectedRows.OrderBy(x => x))
        {
            if (rowNumber <= firstRow || rowNumber > lastRow)
            {
                skippedRows++;
                continue;
            }

            var row = worksheet.Row(rowNumber);

            // Never import workbook instruction/remark rows.
            var rowValues = new List<string>();

            for (var columnNumber = firstColumn;
                 columnNumber <= lastColumn;
                 columnNumber++)
            {
                rowValues.Add(
                    worksheet
                        .Cell(rowNumber, columnNumber)
                        .GetString()
                        .Trim());
            }

            var previewRow = new ImportRow
            {
                RowNumber = rowNumber,
                Values = rowValues
            };

            if (IsInstructionRow(previewRow))
            {
                skippedRows++;
                continue;
            }

            var goalObjective = GetSelectedCell(
                row,
                2,
                SelectedColumns);

            var targetPeriod = GetSelectedCell(
                row,
                3,
                SelectedColumns);

            var budgetYearText = GetSelectedCell(
                row,
                4,
                SelectedColumns);

            var target = GetSelectedCell(
                row,
                5,
                SelectedColumns);

            var targetDefinition = GetSelectedCell(
                row,
                6,
                SelectedColumns);

            var kpi = GetSelectedCell(
                row,
                7,
                SelectedColumns);

            var weightText = GetSelectedCell(
                row,
                8,
                SelectedColumns);

            var targetRuleText = GetSelectedCell(
                row,
                9,
                SelectedColumns);

            if (string.IsNullOrWhiteSpace(goalObjective))
            {
                skippedRows++;
                continue;
            }

            if (string.IsNullOrWhiteSpace(targetRuleText))
            {
                skippedRows++;
                continue;
            }

            var targetRule = NormalizeTargetRule(targetRuleText);

            string? budgetYear = null;

            if (!string.IsNullOrWhiteSpace(budgetYearText))
            {
                budgetYear = budgetYearText.Trim();
            }

            var goal = await _db.PerformanceGoals
                .FirstOrDefaultAsync(x =>
                    x.PositionId == position.Id &&
                    x.GoalObjective == goalObjective &&
                    x.TargetPeriod == targetPeriod &&
                    x.BudgetYear == budgetYear);

            if (goal == null)
            {
                goal = new PerformanceGoal
                {
                    PositionId = position.Id,
                    GoalObjective = goalObjective,
                    TargetPeriod = targetPeriod,
                    BudgetYear = budgetYear
                };

                _db.PerformanceGoals.Add(goal);

                await _db.SaveChangesAsync();
            }

            decimal weight = 0;

            if (!string.IsNullOrWhiteSpace(weightText))
            {
                decimal.TryParse(
                    weightText.Replace("%", "").Trim(),
                    out weight);
            }

            var existingTarget = await _db.PerformanceTargets
                .FirstOrDefaultAsync(x =>
                    x.GoalId == goal.Id &&
                    x.Target == target &&
                    x.KPI == kpi &&
                    x.Weight == weight &&
                    x.TargetRule == targetRule);

            if (existingTarget != null)
            {
                skippedRows++;
                continue;
            }

            var performanceTarget = new PerformanceTarget
            {
                GoalId = goal.Id,

                Target = string.IsNullOrWhiteSpace(target)
                    ? null
                    : target,

                TargetDefinition =
                    string.IsNullOrWhiteSpace(targetDefinition)
                        ? null
                        : targetDefinition,

                KPI = string.IsNullOrWhiteSpace(kpi)
                    ? null
                    : kpi,

                Weight = weight,

                TargetRule = targetRule
            };

            _db.PerformanceTargets.Add(performanceTarget);

            importedRows++;
        }

        await _db.SaveChangesAsync();

        TempData["ImportSuccess"] =
            $"Import completed. {importedRows} target(s) imported. {skippedRows} row(s) skipped.";

        return RedirectToPage();
    }

    private async Task ReloadPreviewAsync()
    {
        await LoadPositionsAsync();

        var filePath = GetUploadedFilePath();

        if (!System.IO.File.Exists(filePath))
        {
            return;
        }

        using var workbook = new XLWorkbook(filePath);

        Sheets = workbook.Worksheets
            .Select(x => x.Name)
            .ToList();

        if (string.IsNullOrWhiteSpace(SelectedSheet))
        {
            SelectedSheet = Sheets.FirstOrDefault();
        }

        if (!string.IsNullOrWhiteSpace(SelectedSheet))
        {
            var worksheet = workbook.Worksheets
                .FirstOrDefault(x => x.Name == SelectedSheet);

            if (worksheet != null)
            {
                ReadWorksheet(worksheet);
            }
        }
    }

    private async Task LoadPositionsAsync()
    {
        Positions = await _db.Positions
            .OrderBy(x => x.Name)
            .ToListAsync();
    }

    private string GetUploadedFilePath()
    {
        return IOPath.Combine(
            _environment.ContentRootPath,
            "App_Data",
            "Uploads",
            "current-import.xlsx");
    }

    private void ReadWorksheet(IXLWorksheet worksheet)
    {
        Columns.Clear();
        PreviewRows.Clear();

        var usedRange = worksheet.RangeUsed();

        if (usedRange == null)
        {
            return;
        }

        var firstRow = usedRange.FirstRow().RowNumber();
        var lastRow = usedRange.LastRow().RowNumber();

        var firstColumn = usedRange.FirstColumn().ColumnNumber();
        var lastColumn = usedRange.LastColumn().ColumnNumber();

        for (var columnNumber = firstColumn;
             columnNumber <= lastColumn;
             columnNumber++)
        {
            var header = worksheet
                .Cell(firstRow, columnNumber)
                .GetString()
                .Trim();

            if (string.IsNullOrWhiteSpace(header))
            {
                header = $"Column {columnNumber}";
            }

            Columns.Add(new ImportColumn
            {
                Number = columnNumber,
                Name = header,

                IsRequired = IsRequiredColumn(columnNumber),

                IsSelected =
                    IsRequiredColumn(columnNumber) ||
                    SelectedColumns.Contains(columnNumber)
            });
        }

        var previewLastRow = Math.Min(
            lastRow,
            firstRow + 100);

        for (var rowNumber = firstRow + 1;
             rowNumber <= previewLastRow;
             rowNumber++)
        {
            var values = new List<string>();

            for (var columnNumber = firstColumn;
                 columnNumber <= lastColumn;
                 columnNumber++)
            {
                values.Add(
                    worksheet
                        .Cell(rowNumber, columnNumber)
                        .GetString()
                        .Trim());
            }

            PreviewRows.Add(new ImportRow
            {
                RowNumber = rowNumber,
                Values = values,

                IsSelected =
                    SelectedRows.Contains(rowNumber)
            });
        }

        if (SelectedRows.Count == 0)
        {
            SelectedRows = PreviewRows
                .Where(x => !IsInstructionRow(x))
                .Select(x => x.RowNumber)
                .ToList();
        }

        if (SelectedColumns.Count == 0)
        {
            SelectedColumns = Columns
                .Where(x => x.IsSelected)
                .Select(x => x.Number)
                .ToList();
        }
    }

    private static bool IsRequiredColumn(int columnNumber)
    {
        return columnNumber is 2 or 3 or 4 or 5 or 6 or 7 or 8 or 9;
    }

    private static bool IsInstructionRow(ImportRow row)
    {
        var firstValue =
            row.Values.FirstOrDefault() ?? string.Empty;

        var combinedText =
            string.Join(
                " ",
                row.Values);

        return combinedText.Contains(
                   "This template is used to migrate",
                   StringComparison.OrdinalIgnoreCase)
               ||
               firstValue.Contains(
                   "This template",
                   StringComparison.OrdinalIgnoreCase);
    }

    private static string GetSelectedCell(
        IXLRow row,
        int columnNumber,
        List<int> selectedColumns)
    {
        if (!selectedColumns.Contains(columnNumber))
        {
            return string.Empty;
        }

        return row.Cell(columnNumber)
            .GetString()
            .Trim();
    }

    private static string NormalizeTargetRule(string targetRule)
    {
        if (string.Equals(
                targetRule,
                "CannotExceed",
                StringComparison.OrdinalIgnoreCase))
        {
            return "CannotExceed";
        }

        return "CanExceed";
    }

    public class ImportColumn
    {
        public int Number { get; set; }

        public string Name { get; set; } = string.Empty;

        public bool IsRequired { get; set; }

        public bool IsSelected { get; set; }
    }

    public class ImportRow
    {
        public int RowNumber { get; set; }

        public List<string> Values { get; set; } = new();

        public bool IsSelected { get; set; }
    }
}
