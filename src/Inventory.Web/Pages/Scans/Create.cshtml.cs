using Inventory.Core.Entities;
using Inventory.Core.Enums;
using Inventory.Core.Models;
using Inventory.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Inventory.Web.Pages.Scans;

public sealed class CreateModel(
    IDbContextFactory<InventoryDbContext> contextFactory,
    ScanRunQueue scanRunQueue)
    : PageModel
{
    [BindProperty]
    [BindRequired]
    public ScanScopeType ScopeType { get; set; } =
        ScanScopeType.All;

    [BindProperty]
    public string? SearchBaseDn { get; set; }

    [BindProperty]
    public Guid[] ComputerIds { get; set; } = [];

    public string? DefaultSearchBaseDn
    {
        get;
        private set;
    }

    public async Task OnGetAsync(
        CancellationToken cancellationToken)
    {
        await LoadSettingsAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostAsync(
        CancellationToken cancellationToken)
    {
        await LoadSettingsAsync(cancellationToken);

        if (!ModelState.IsValid)
        {
            return Page();
        }

        SearchBaseDn = SearchBaseDn?.Trim();

        if (!Enum.IsDefined(ScopeType))
        {
            return BadRequest();
        }

        if (SearchBaseDn?.Length > 4096)
        {
            ModelState.AddModelError(
                nameof(SearchBaseDn),
                "Слишком длинное значение DN.");

            return Page();
        }

        var scope = ScopeType switch
        {
            ScanScopeType.All => new ScanScope
            {
                Type = ScanScopeType.All,
                SearchBaseDn = DefaultSearchBaseDn
            },

            ScanScopeType.OrganizationalUnit => new ScanScope
            {
                Type = ScanScopeType.OrganizationalUnit,
                SearchBaseDn = SearchBaseDn
            },

            ScanScopeType.SelectedComputers => new ScanScope
            {
                Type = ScanScopeType.SelectedComputers,
                ComputerIds = ComputerIds
            },

            ScanScopeType.SingleComputer => new ScanScope
            {
                Type = ScanScopeType.SingleComputer,
                ComputerIds = ComputerIds
            },

            _ => throw new InvalidOperationException()
        };

        if (!await ValidateScopeAsync(
                scope,
                cancellationToken))
        {
            return Page();
        }

        var scanRunId = await scanRunQueue.EnqueueAsync(
            ScanTriggerType.Manual,
            scope,
            User.Identity?.Name,
            cancellationToken);

        TempData["SuccessMessage"] =
            $"Задание {scanRunId} добавлено в очередь.";

        return RedirectToPage(
    "./Details",
    new { id = scanRunId });
    }

    private async Task LoadSettingsAsync(
        CancellationToken cancellationToken)
    {
        await using var context =
            await contextFactory.CreateDbContextAsync(
                cancellationToken);

        DefaultSearchBaseDn =
            await context.InventorySettings
                .AsNoTracking()
                .Where(x =>
                    x.Id == InventorySettings.SingletonId)
                .Select(x => x.SearchBaseDn)
                .SingleAsync(cancellationToken);
    }

    private async Task<bool> ValidateScopeAsync(
        ScanScope scope,
        CancellationToken cancellationToken)
    {
        if (scope.Type ==
                ScanScopeType.OrganizationalUnit &&
            string.IsNullOrWhiteSpace(scope.SearchBaseDn))
        {
            ModelState.AddModelError(
                nameof(SearchBaseDn),
                "Укажите Distinguished Name подразделения.");

            return false;
        }

        if (scope.Type is not (
            ScanScopeType.SelectedComputers or
            ScanScopeType.SingleComputer))
        {
            return true;
        }

        var ids = scope.ComputerIds;

        if (ids.Length == 0 ||
            ids.Any(x => x == Guid.Empty) ||
            ids.Distinct().Count() != ids.Length ||
            (scope.Type == ScanScopeType.SingleComputer &&
             ids.Length != 1))
        {
            ModelState.AddModelError(
                nameof(ComputerIds),
                "Некорректный список компьютеров.");

            return false;
        }

        await using var context =
            await contextFactory.CreateDbContextAsync(
                cancellationToken);

        var eligibleCount = await context.Computers
            .CountAsync(
                x => ids.Contains(x.Id) &&
                     x.DirectoryStatus ==
                         DirectoryStatus.Active &&
                     x.Fqdn != null &&
                     x.Fqdn.Trim() != "",
                cancellationToken);

        if (eligibleCount != ids.Length)
        {
            ModelState.AddModelError(
                nameof(ComputerIds),
                "Некоторые компьютеры отсутствуют " +
                "или недоступны для запуска инвентаризации.");

            return false;
        }

        return true;
    }
}