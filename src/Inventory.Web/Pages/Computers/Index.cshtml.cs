using Inventory.Core.Entities;
using Inventory.Core.Enums;
using Inventory.Infrastructure.Persistence;
using Inventory.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Web.Pages.Computers;

public sealed class IndexModel(
    IDbContextFactory<InventoryDbContext> contextFactory)
    : PageModel
{
    private const int PageSize = 50;

    [BindProperty(SupportsGet = true)]
    public string? Search { get; set; }

    [BindProperty(SupportsGet = true)]
    public DirectoryStatus? DirectoryFilter { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? ScanFilter { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Sort { get; set; } = "hostname";

    [BindProperty(SupportsGet = true)]
    public int PageNumber { get; set; } = 1;

    public int TotalCount { get; private set; }

    public int TotalPages { get; private set; }

    public int FirstItem =>
        TotalCount == 0
            ? 0
            : (PageNumber - 1) * PageSize + 1;

    public int LastItem =>
        Math.Min(PageNumber * PageSize, TotalCount);

    public IReadOnlyList<ComputerListItem> Items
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
        Sort = string.IsNullOrWhiteSpace(Sort)
            ? "hostname"
            : Sort;
        Search = Search?.Trim();

        if (Search?.Length > 200)
        {
            return BadRequest();
        }
        if (ScanFilter is not (
    null or "" or "never" or
    "Success" or "Partial" or
    "Unreachable" or "Failed" or
    "Cancelled"))
        {
            return BadRequest();
        }
        await using var context =
            await contextFactory.CreateDbContextAsync(
                cancellationToken);

        var query = context.Computers.AsNoTracking();

        query = ApplyFilters(query);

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

        Items = await ApplySorting(query)
            .Skip((PageNumber - 1) * PageSize)
            .Take(PageSize)
            .Select(x => new ComputerListItem(
                x.Id,
                x.Hostname,
                x.Fqdn,
                x.Manufacturer,
                x.Model,
                x.SerialNumber,
                x.CurrentUser,
                x.DirectoryStatus,
                x.LastScanStatus,
                x.LastScanAt))
            .ToListAsync(cancellationToken);

        return Page();
    }

    private IQueryable<Computer> ApplyFilters(
        IQueryable<Computer> query)
    {
        if (!string.IsNullOrWhiteSpace(Search))
        {
            var escaped = Search
                .Replace("\\", "\\\\")
                .Replace("%", "\\%")
                .Replace("_", "\\_");

            var pattern = $"%{escaped}%";

            query = query.Where(x =>
                EF.Functions.ILike(
                    x.Hostname, pattern, "\\") ||
                (x.Fqdn != null &&
                    EF.Functions.ILike(
                        x.Fqdn, pattern, "\\")) ||
                (x.Manufacturer != null &&
                    EF.Functions.ILike(
                        x.Manufacturer, pattern, "\\")) ||
                (x.Model != null &&
                    EF.Functions.ILike(
                        x.Model, pattern, "\\")) ||
                (x.SerialNumber != null &&
                    EF.Functions.ILike(
                        x.SerialNumber, pattern, "\\")) ||
                (x.CurrentUser != null &&
                    EF.Functions.ILike(
                        x.CurrentUser, pattern, "\\")));
        }

        if (DirectoryFilter.HasValue)
        {
            query = query.Where(x =>
                x.DirectoryStatus == DirectoryFilter.Value);
        }

        if (ScanFilter == "never")
        {
            query = query.Where(x =>
                x.LastScanStatus == null);
        }
        else if (
            Enum.TryParse<ScanResultStatus>(
                ScanFilter,
                out var status) &&
            Enum.IsDefined(status))
        {
            query = query.Where(x =>
                x.LastScanStatus == status);
        }

        return query;
    }

    private IOrderedQueryable<Computer> ApplySorting(
        IQueryable<Computer> query)
    {
        return Sort switch
        {
            "hostname_desc" => query
                .OrderByDescending(x => x.Hostname)
                .ThenBy(x => x.Id),

            "model" => query
                .OrderBy(x => x.Model == null)
                .ThenBy(x => x.Model)
                .ThenBy(x => x.Hostname)
                .ThenBy(x => x.Id),

            "last_scan" => query
                .OrderBy(x => x.LastScanAt == null)
                .ThenByDescending(x => x.LastScanAt)
                .ThenBy(x => x.Hostname)
                .ThenBy(x => x.Id),

            _ => query
                .OrderBy(x => x.Hostname)
                .ThenBy(x => x.Id)
        };
    }
}