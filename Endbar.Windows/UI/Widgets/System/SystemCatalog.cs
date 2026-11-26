namespace Endbar.UI.Widgets;

/// <summary>Registers the whole SYSTEM widget family (overrides the builtin placeholders).</summary>
public static partial class WidgetCatalog
{
    static partial void RegisterSystem(WidgetRegistry r)
    {
        // system monitors
        r.Register(() => new SysTopCpuWidget());
        r.Register(() => new SysTopRamWidget());
        r.Register(() => new SysCpuWidget());
        r.Register(() => new SysRamWidget());
        r.Register(() => new SysVramWidget());
        r.Register(() => new SysNetworkWidget());
        r.Register(() => new SysTemperatureWidget());
        r.Register(() => new SysStorageWidget());

        // battery family
        r.Register(() => new SysBatteryWidget());
        r.Register(() => new SysBatteryRingWidget());
        r.Register(() => new SysBatteryCoreWidget());
        r.Register(() => new SysBatteryDotsWidget());
        r.Register(() => new SysBatteryGaugeWidget());

        // tray / toggles
        r.Register(() => new SysQuickTogglesWidget());
        r.Register(() => new SysTrayWidget());
        r.Register(() => new SysLanguageWidget());
        r.Register(() => new SysThemeToggleWidget());
        r.Register(() => new SysBrightnessWidget());
        r.Register(() => new SysDndWidget());
        r.Register(() => new SysNotificationsWidget());
        r.Register(() => new SysShowDesktopWidget());
        r.Register(() => new SysKeyboardWidget());

        // progress
        r.Register(() => new SysMonthProgressWidget());
        r.Register(() => new SysDayProgressWidget());
        r.Register(() => new SysYearProgressWidget());
    }
}
