using Inventory.Core.Enums;
using Inventory.Infrastructure.Persistence;
using Inventory.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Web.Pages.Scans;

public sealed class IndexModel(
    IDbContextFactory<InventoryDbContext> contextFactory)
    : PageModel
{
    private const int PageSize = 50;

    [BindProperty(SupportsGet = true)]
    public ScanRunStatus? StatusFilter { get; set; }

    [BindProperty(SupportsGet = true)]
    public int PageNumber { get; set; } = 1;

    public int TotalCount { get; private set; }

    public int TotalPages { get; private set; }

    public IReadOnlyList<ScanRunListItem> Items
    {
        get;
        private set;
    } = [];

    public async Task<IActionResult> OnGetAsync(
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest();
        }

        await using var context =
            await contextFactory.CreateDbContextAsync(
                cancellationToken);

        var query = context.ScanRuns.AsNoTracking();

        if (StatusFilter.HasValue)
        {
            query = query.Where(x =>
                x.Status == StatusFilter.Value);
        }

        TotalCount = await query.CountAsync(
            cancellationToken);

        TotalPages = Math.Max(
            1,
            (int)Math.Ceiling(
                TotalCount / (double)PageSize));

        PageNumber = Math.Clamp(
            PageNumber,
            1,
            TotalPages);

        Items = await query
            .OrderByDescending(x =>
                x.Status == ScanRunStatus.Running)
            .ThenByDescending(x =>
                x.Status == ScanRunStatus.Pending)
            .ThenByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Skip((PageNumber - 1) * PageSize)
            .Take(PageSize)
            .Select(x => new ScanRunListItem(
                x.Id,
                x.TriggerType,
                x.Status,
                x.Scope,
                x.RequestedBy,
                x.CreatedAt,
                x.StartedAt,
                x.CompletedAt,
                x.CancellationRequestedAt,
                x.Results.Count,
                x.Results.Count(r =>
                    r.Status != ScanResultStatus.Pending &&
                    r.Status != ScanResultStatus.Running)))
            .ToListAsync(cancellationToken);

        return Page();
    }
}