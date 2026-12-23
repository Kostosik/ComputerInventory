using Inventory.Core.Entities;
using Inventory.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Web.Pages.Computers;

public sealed class DetailsModel(
    IDbContextFactory<InventoryDbContext> contextFactory)
    : PageModel
{
    public Computer Computer { get; private set; } = null!;

    public ScanResult? LastResult { get; private set; }

    public async Task<IActionResult> OnGetAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        await using var context =
            await contextFactory.CreateDbContextAsync(
                cancellationToken);

        var computer = await context.Computers
            .AsNoTracking()
            .Include(x => x.DirectoryInfo)
            .Include(x => x.Motherboard)
            .Include(x => x.BiosInfo)
            .Include(x => x.OperatingSystem)
            .Include(x => x.Processors)
            .Include(x => x.MemoryModules)
            .Include(x => x.PhysicalDisks)
            .Include(x => x.LogicalDisks)
            .Include(x => x.VideoAdapters)
            .Include(x => x.Monitors)
            .Include(x => x.NetworkAdapters)
            .Include(x => x.InstalledApplications)
            .AsSplitQuery()
            .SingleOrDefaultAsync(
                x => x.Id == id,
                cancellationToken);

        if (computer is null)
        {
            return NotFound();
        }

        Computer = computer;

        LastResult = await context.ScanResults
            .AsNoTracking()
            .Where(x =>
                x.ComputerId == id &&
                x.CompletedAt != null)
            .OrderByDescending(x => x.CompletedAt)
            .ThenByDescending(x => x.Id)
            .FirstOrDefaultAsync(cancellationToken);

        return Page();
    }
}