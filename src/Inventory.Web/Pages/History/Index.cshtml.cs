using Inventory.Core.Enums;
using Inventory.Infrastructure.Persistence;
using Inventory.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Web.Pages.History;

public sealed class IndexModel(
    IDbContextFactory<InventoryDbContext> contextFactory)
    : PageModel
{
    private const int PageSize = 50;

    [BindProperty(SupportsGet = true)]
    public Guid? ComputerId { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Search { get; set; }

    [BindProperty(SupportsGet = true)]
    public InventoryCategory? Category { get; set; }

    [BindProperty(SupportsGet = true)]
    public InventoryChangeType? ChangeType { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateOnly? From { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateOnly? To { get; set; }

    [BindProperty(SupportsGet = true)]
    public int PageNumber { get; set; } = 1;

    public string? ComputerName { get; private set; }

    public int TotalCount { get; private set; }

    public int TotalPages { get; private set; }

    public IReadOnlyList<InventoryChangeListItem> Items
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

        Search = Search?.Trim();

        if (Search?.Length > 200 ||
            (From.HasValue && To.HasValue &&
             From.Value > To.Value) ||
            To == DateOnly.MaxValue)
        {
            return BadRequest();
        }

        await using var context =
            await contextFactory.CreateDbContextAsync(
                cancellationToken);

        var query = context.InventoryChanges
            .AsNoTracking();

        if (ComputerId.HasValue)
        {
            ComputerName = await context.Computers
                .Where(x => x.Id == ComputerId.Value)
                .Select(x => x.Hostname)
                .SingleOrDefaultAsync(cancellationToken);

            if (ComputerName is null)
            {
                return NotFound();
            }

            query = query.Where(x =>
                x.ComputerId == ComputerId.Value);
        }

        if (!string.IsNullOrWhiteSpace(Search))
        {
            var escaped = Search
                .Replace("\\", "\\\\")
                .Replace("%", "\\%")
                .Replace("_", "\\_");

            var pattern = $"%{escaped}%";

            query = query.Where(x =>
                EF.Functions.ILike(
                    x.Computer.Hostname,
                    pattern,
                    "\\"));
        }

        if (Category.HasValue)
        {
            query = query.Where(x =>
                x.Category == Category.Value);
        }

        if (ChangeType.HasValue)
        {
            query = query.Where(x =>
                x.ChangeType == ChangeType.Value);
        }

        if (From.HasValue)
        {
            var fromUtc = new DateTimeOffset(
                From.Value.ToDateTime(TimeOnly.MinValue),
                TimeSpan.Zero);

            query = query.Where(x =>
                x.DetectedAt >= fromUtc);
        }

        if (To.HasValue)
        {
            var toUtc = new DateTimeOffset(
                To.Value.AddDays(1)
                    .ToDateTime(TimeOnly.MinValue),
                TimeSpan.Zero);

            query = query.Where(x =>
                x.DetectedAt < toUtc);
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
            .OrderByDescending(x => x.DetectedAt)
            .ThenByDescending(x => x.Id)
            .Skip((PageNumber - 1) * PageSize)
            .Take(PageSize)
            .Select(x => new InventoryChangeListItem(
                x.Id,
                x.ComputerId,
                x.Computer.Hostname,
                x.ScanResult.ScanRunId,
                x.DetectedAt,
                x.Category,
                x.ComponentKey,
                x.ComponentName,
                x.ChangeType,
                x.OldValues,
                x.NewValues))
            .ToListAsync(cancellationToken);

        return Page();
    }
}