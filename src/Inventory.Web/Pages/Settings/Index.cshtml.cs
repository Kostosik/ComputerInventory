using Inventory.Core.Entities;
using Inventory.Infrastructure.Persistence;
using Inventory.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Web.Pages.Settings;

public sealed class IndexModel(
    IDbContextFactory<InventoryDbContext> contextFactory)
    : PageModel
{
    [BindProperty]
    public InventorySettingsInput Input { get; set; } = new();

    public IReadOnlyList<SelectListItem> TimeZones
    {
        get;
        private set;
    } = [];

    public IReadOnlyList<SelectListItem> Days { get; } =
    [
        new("Понедельник", nameof(DayOfWeek.Monday)),
        new("Вторник", nameof(DayOfWeek.Tuesday)),
        new("Среда", nameof(DayOfWeek.Wednesday)),
        new("Четверг", nameof(DayOfWeek.Thursday)),
        new("Пятница", nameof(DayOfWeek.Friday)),
        new("Суббота", nameof(DayOfWeek.Saturday)),
        new("Воскресенье", nameof(DayOfWeek.Sunday))
    ];

    public async Task OnGetAsync(
        CancellationToken cancellationToken)
    {
        await using var context =
            await contextFactory.CreateDbContextAsync(
                cancellationToken);

        var settings = await context.InventorySettings
            .AsNoTracking()
            .SingleAsync(
                x => x.Id == InventorySettings.SingletonId,
                cancellationToken);

        Input = new InventorySettingsInput
        {
            SearchBaseDn = settings.SearchBaseDn,

            ScheduleEnabled = settings.ScheduleEnabled,

            ScheduleDay = settings.ScheduleDay,

            ScheduleTime = settings.ScheduleTime,

            TimeZone = settings.TimeZone,

            MaxConcurrency = settings.MaxConcurrency,

            ConnectionTimeout = settings.ConnectionTimeout,

            QueryTimeout = settings.QueryTimeout,

            ComputerTimeout = settings.ComputerTimeout
        };

        LoadTimeZones();
    }

    public async Task<IActionResult> OnPostAsync(
        CancellationToken cancellationToken)
    {
        Input.SearchBaseDn = Input.SearchBaseDn?.Trim();

        Input.TimeZone = Input.TimeZone?.Trim() ?? "";

        LoadTimeZones();

        ValidateSettings();

        if (!ModelState.IsValid)
        {
            return Page();
        }

        await using var context =
            await contextFactory.CreateDbContextAsync(
                cancellationToken);

        var settings = await context.InventorySettings
            .SingleAsync(
                x => x.Id == InventorySettings.SingletonId,
                cancellationToken);

        settings.SearchBaseDn =
            string.IsNullOrWhiteSpace(Input.SearchBaseDn)
                ? null
                : Input.SearchBaseDn;

        settings.ScheduleEnabled =
            Input.ScheduleEnabled;

        settings.ScheduleDay =
            Input.ScheduleDay;

        settings.ScheduleTime = new TimeOnly(
            Input.ScheduleTime.Hour,
            Input.ScheduleTime.Minute);

        settings.TimeZone =
            Input.TimeZone;

        settings.MaxConcurrency =
            Input.MaxConcurrency;

        settings.ConnectionTimeout =
            Input.ConnectionTimeout;

        settings.QueryTimeout =
            Input.QueryTimeout;

        settings.ComputerTimeout =
            Input.ComputerTimeout;

        await context.SaveChangesAsync(cancellationToken);

        TempData["SuccessMessage"] =
            "Настройки сохранены.";

        return RedirectToPage();
    }

    private void LoadTimeZones()
    {
        TimeZones = TimeZoneInfo
            .GetSystemTimeZones()
            .Select(x => new SelectListItem(
                x.DisplayName,
                x.Id))
            .ToArray();
    }

    private void ValidateSettings()
    {
        if (!Enum.IsDefined(Input.ScheduleDay))
        {
            ModelState.AddModelError(
                "Input.ScheduleDay",
                "Некорректный день недели.");
        }

        if (Input.ComputerTimeout <
                Input.ConnectionTimeout ||
            Input.ComputerTimeout <
                Input.QueryTimeout)
        {
            ModelState.AddModelError(
                "Input.ComputerTimeout",
                "Тайм-аут компьютера не должен быть меньше " +
                "тайм-аутов подключения и запроса.");
        }

        if (!TimeZones.Any(x =>
                string.Equals(
                    x.Value,
                    Input.TimeZone,
                    StringComparison.Ordinal)))
        {
            ModelState.AddModelError(
                "Input.TimeZone",
                "Выберите доступный часовой пояс.");
        }
    }
}