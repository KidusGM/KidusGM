
using ClosedXML.Excel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PMS.Data;

namespace PMS.Pages.Export;

public class IndexModel : PageModel
{
    private readonly PmsDbContext _db;

    public IndexModel(PmsDbContext db)
    {
        _db = db;
    }

    public List<ExportRow> Rows { get; set; } = new();

    public List<ExportColumn> Columns { get; set; } = new();

    [BindProperty]
    public List<int> SelectedRows { get; set; } = new();

    [BindProperty]
    public List<int> SelectedColumns { get; set; } = new();

    public async Task<IActionResult> OnGetAsync()
    {
        await LoadDataAsync();

        return Page();
    }

    public async Task<IActionResult> OnPostExportAsync()
    {
        await LoadDataAsync();

        if (SelectedRows.Count == 0)
        {
            ModelState.AddModelError(
                string.Empty,
                "Please select at least one row.");

            return Page();
        }

        if (SelectedColumns.Count == 0)
        {
            ModelState.AddModelError(
                string.Empty,
                "Please select at least one column.");

            return Page();
        }

        var selectedRows = Rows
            .Where(x => SelectedRows.Contains(x.RowNumber))
            .OrderBy(x => x.RowNumber)
            .ToList();

        var selectedColumns = Columns
            .Where(x => SelectedColumns.Contains(x.Number))
            .OrderBy(x => x.Number)
            .ToList();

        if (selectedRows.Count == 0)
        {
            ModelState.AddModelError(
                string.Empty,
                "The selected rows were not found.");

            return Page();
        }

        if (selectedColumns.Count == 0)
        {
            ModelState.AddModelError(
                string.Empty,
                "The selected columns were not found.");

            return Page();
        }

        using var workbook = new XLWorkbook();

        var worksheet = workbook.Worksheets.Add("PMS Export");

        // Header row
        for (var columnIndex = 0;
             columnIndex < selectedColumns.Count;
             columnIndex++)
        {
            var column = selectedColumns[columnIndex];

            worksheet.Cell(1, columnIndex + 1).Value =
                column.Name;
        }

        // Data rows
        for (var rowIndex = 0;
             rowIndex < selectedRows.Count;
             rowIndex++)
        {
            var sourceRow = selectedRows[rowIndex];

            for (var columnIndex = 0;
                 columnIndex < selectedColumns.Count;
                 columnIndex++)
            {
                var sourceColumn = selectedColumns[columnIndex];

                var value = GetCellValue(
                    sourceRow,
                    sourceColumn.Number);

                var cell = worksheet.Cell(
                    rowIndex + 2,
                    columnIndex + 1);

                SetCellValue(cell, value);
            }
        }

        // Header formatting
        var headerRange = worksheet.Range(
            1,
            1,
            1,
            selectedColumns.Count);

        headerRange.Style.Font.Bold = true;

        headerRange.Style.Alignment.Horizontal =
            XLAlignmentHorizontalValues.Center;

        headerRange.Style.Alignment.Vertical =
            XLAlignmentVerticalValues.Center;

        // Borders
        var usedRange = worksheet.RangeUsed();

        if (usedRange != null)
        {
            usedRange.Style.Border.OutsideBorder =
                XLBorderStyleValues.Thin;

            usedRange.Style.Border.InsideBorder =
                XLBorderStyleValues.Thin;
        }

        // Make columns readable
        worksheet.Columns().AdjustToContents();

        for (var columnNumber = 1;
             columnNumber <= selectedColumns.Count;
             columnNumber++)
        {
            if (worksheet.Column(columnNumber).Width > 50)
            {
                worksheet.Column(columnNumber).Width = 50;
            }
        }

        // Freeze header
        worksheet.SheetView.FreezeRows(1);

        // Filter
        if (selectedRows.Count > 0)
        {
            worksheet.Range(
                1,
                1,
                selectedRows.Count + 1,
                selectedColumns.Count)
                .SetAutoFilter();
        }

        using var stream = new MemoryStream();

        workbook.SaveAs(stream);

        stream.Position = 0;

        var fileName =
            $"PMS_Export_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";

        return File(
            stream.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            fileName);
    }

    private async Task LoadDataAsync()
    {
        var data = await _db.PerformanceTargets
            .Include(t => t.Goal)
                .ThenInclude(g => g.Position)
            .OrderBy(t => t.Goal.Position.Name)
            .ThenBy(t => t.Goal.Id)
            .ThenBy(t => t.Id)
            .ToListAsync();

        Columns = new List<ExportColumn>
        {
            new() { Number = 1, Name = "Position" },
            new() { Number = 2, Name = "Goal/Objective" },
            new() { Number = 3, Name = "Target Period" },
            new() { Number = 4, Name = "Budget Year" },
            new() { Number = 5, Name = "Target" },
            new() { Number = 6, Name = "Target Definition" },
            new() { Number = 7, Name = "KPI" },
            new() { Number = 8, Name = "Weight" },
            new() { Number = 9, Name = "Target Rule" },
            new() { Number = 10, Name = "Actual Value" },
            new() { Number = 11, Name = "Achievement %" },
            new() { Number = 12, Name = "Score" }
        };

        Rows = data
            .Select((target, index) => new ExportRow
            {
                RowNumber = index + 1,

                Position =
                    target.Goal.Position.Name,

                GoalObjective =
                    target.Goal.GoalObjective,

                TargetPeriod =
                    target.Goal.TargetPeriod ?? string.Empty,

                BudgetYear =
                    target.Goal.BudgetYear ?? string.Empty,

                Target =
                    target.Target ?? string.Empty,

                TargetDefinition =
                    target.TargetDefinition ?? string.Empty,

                KPI =
                    target.KPI ?? string.Empty,

                Weight =
                    target.Weight,

                TargetRule =
                    target.TargetRule,

                ActualValue =
                    target.ActualValue,

                AchievementPercent =
                    target.AchievementPercent,

                Score =
                    target.Score
            })
            .ToList();

        // Select everything by default.
        if (SelectedRows.Count == 0)
        {
            SelectedRows = Rows
                .Select(x => x.RowNumber)
                .ToList();
        }

        if (SelectedColumns.Count == 0)
        {
            SelectedColumns = Columns
                .Select(x => x.Number)
                .ToList();
        }
    }

    private object? GetCellValue(
        ExportRow row,
        int columnNumber)
    {
        return columnNumber switch
        {
            1 => row.Position,
            2 => row.GoalObjective,
            3 => row.TargetPeriod,
            4 => row.BudgetYear,
            5 => row.Target,
            6 => row.TargetDefinition,
            7 => row.KPI,
            8 => row.Weight,
            9 => row.TargetRule,
            10 => row.ActualValue,
            11 => row.AchievementPercent,
            12 => row.Score,
            _ => null
        };
    }

    private static void SetCellValue(
        IXLCell cell,
        object? value)
    {
        if (value == null)
        {
            cell.Value = string.Empty;
            return;
        }

        switch (value)
        {
            case decimal decimalValue:
                cell.Value = decimalValue;
                break;

            case double doubleValue:
                cell.Value = doubleValue;
                break;

            case int intValue:
                cell.Value = intValue;
                break;

            default:
                cell.Value = value.ToString() ?? string.Empty;
                break;
        }
    }

    public class ExportColumn
    {
        public int Number { get; set; }

        public string Name { get; set; } = string.Empty;
    }

    public class ExportRow
    {
        public int RowNumber { get; set; }

        public string Position { get; set; } = string.Empty;

        public string GoalObjective { get; set; } = string.Empty;

        public string TargetPeriod { get; set; } = string.Empty;

        public string BudgetYear { get; set; } = string.Empty;

        public string Target { get; set; } = string.Empty;

        public string TargetDefinition { get; set; } = string.Empty;

        public string KPI { get; set; } = string.Empty;

        public decimal Weight { get; set; }

        public string TargetRule { get; set; } = string.Empty;

        public decimal? ActualValue { get; set; }

        public decimal? AchievementPercent { get; set; }

        public decimal? Score { get; set; }
    }
}
