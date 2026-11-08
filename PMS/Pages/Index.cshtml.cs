
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PMS.Data;

namespace PMS.Pages;

public class IndexModel : PageModel
{
    private readonly PmsDbContext _db;

    public IndexModel(PmsDbContext db)
    {
        _db = db;
    }

    public int PositionCount { get; set; }

    public int GoalCount { get; set; }

    public int TargetCount { get; set; }

    public async Task OnGetAsync()
    {
        PositionCount = await _db.Positions.CountAsync();

        GoalCount = await _db.PerformanceGoals.CountAsync();

        TargetCount = await _db.PerformanceTargets.CountAsync();
    }
}
