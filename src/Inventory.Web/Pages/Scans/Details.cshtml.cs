using Inventory.Core.Entities;
using Inventory.Core.Enums;
using Inventory.Infrastructure.Persistence;
using Inventory.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Web.Pages.Scans;

public sealed class DetailsModel(
    IDbContextFactory<InventoryDbContext> contextFactory,
    ScanRunQueue scanRunQueue)
    : PageModel
{
    public ScanRun Run { get; private set; } = null!;

    public IReadOnlyList<ScanComputerResultItem> Results
    {
        get;
        private set;
    } = [];

    public IReadOnlyDictionary<ScanResultStatus, int> Counts
    {
        get;
        private set;
    } = new Dictionary<ScanResultStatus, int>();

    public int TotalCount => Results.Count;

    public int FinishedCount =>
        TotalCount -
        GetCount(ScanResultStatus.Pending) -
        GetCount(ScanResultStatus.Running);

    public int ProgressPercent =>
        TotalCount == 0
            ? 0
            : (int)(FinishedCount * 100L / TotalCount);

    public bool IsActive =>
        Run.Status is
            ScanRunStatus.Pending or
            ScanRunStatus.Running;

    public bool CanCancel =>
        IsActive &&
        Run.CancellationRequestedAt == null;

    public int GetCount(ScanResultStatus status)
    {
        return Counts.GetValueOrDefault(status);
    }

    public async Task<IActionResult> OnGetAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        await using var context =
            await contextFactory.CreateDbContextAsync(
                cancellationToken);

        var run = await context.ScanRuns
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.Id == id,
                cancellationToken);

        if (run is null)
        {
            return NotFound();
        }

        Run = run;

        Results = await context.ScanResults
            .AsNoTracking()
            .Where(x => x.ScanRunId == id)
            .OrderBy(x => x.Computer.Hostname)
            .ThenBy(x => x.ComputerId)
            .Select(x => new ScanComputerResultItem(
                x.ComputerId,
                x.Computer.Hostname,
                x.Computer.Fqdn,
                x.Status,
                x.StartedAt,
                x.CompletedAt,
                x.ErrorMessage,
                x.CategoryResults))
            .ToListAsync(cancellationToken);

        Counts = Results
            .GroupBy(x => x.Status)
            .ToDictionary(
                x => x.Key,
                x => x.Count());

        return Page();
    }

    public async Task<IActionResult> OnPostCancelAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var requested =
            await scanRunQueue.RequestCancellationAsync(
                id,
                cancellationToken);

        TempData["ScanMessage"] = requested
            ? "Запрос отмены отправлен."
            : "Задание уже завершено или отмена ранее запрошена.";

        return RedirectToPage(
            "./Details",
            new { id });
    }
}