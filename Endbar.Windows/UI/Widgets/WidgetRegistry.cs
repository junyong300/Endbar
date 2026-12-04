using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Endbar.Core;

namespace Endbar.UI.Widgets;

public sealed class WidgetMeta
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Category { get; init; }
    public required double Aspect { get; init; }
    public bool HasCard { get; init; }
}

public sealed class WidgetRegistry
{
    private readonly Dictionary<string, Func<WidgetBase>> _factories = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, WidgetMeta> _meta = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<WidgetMeta> _order = new();

    public void Register(Func<WidgetBase> factory)
    {
        Console.WriteLine("[reg] start");
        WidgetBase probe;
        try { probe = factory(); } catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine("widget factory failed: " + ex.Message);
            return;
        }
        bool existed = _factories.ContainsKey(probe.Id);
        _factories[probe.Id] = factory;
        Console.WriteLine("[reg] made " + probe.Id);
        bool hasCard = false;
        try { hasCard = probe.CreateCard() != null; }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine("widget card failed: " + probe.Id + " " + ex.Message); }
        var meta = new WidgetMeta
        {
            Id = probe.Id,
            Name = probe.DisplayName,
            Category = probe.Category,
            Aspect = probe.Aspect,
            HasCard = hasCard
        };
        Console.WriteLine("[reg] done " + probe.Id);
        _meta[probe.Id] = meta;
        if (!existed) _order.Add(meta);
        else
        {
            int i = _order.FindIndex(m => m.Id == probe.Id);
            if (i >= 0) _order[i] = meta;
        }
    }

    public WidgetBase? Create(string id) =>
        _factories.TryGetValue(id, out var f) ? f() : null;

    public WidgetMeta? Meta(string id) => _meta.TryGetValue(id, out var m) ? m : null;

    public IReadOnlyList<WidgetMeta> All => _order;

    public IEnumerable<IGrouping<string, WidgetMeta>> ByCategory() => _order.GroupBy(m => m.Category);

    public double AspectOf(string id) => _meta.TryGetValue(id, out var m) ? m.Aspect : 2.0;
}

/// <summary>
/// Every widget family adds its widgets through a partial method so families can be
/// developed in separate files without touching this one.
/// </summary>
public static partial class WidgetCatalog
{
    private static WidgetRegistry? _registry;

    public static WidgetRegistry Registry => _registry ??= Create();

    public static WidgetRegistry Create()
    {
        var r = new WidgetRegistry();
        RegisterBuiltin(r);
        RegisterAi(r);
        // Provider tiles backed only by fabricated metrics are excluded from the release.
        RegisterProductivity(r);
        RegisterClocks(r);
        // Weather visuals still contain synthetic fallback conditions and stay hidden.
        // Market tiles stay hidden until they have a live quote source.
        RegisterSystem(r);
        RegisterMedia(r);
        RegisterFiles(r);
        return r;
    }

    static partial void RegisterBuiltin(WidgetRegistry r);
    static partial void RegisterAi(WidgetRegistry r);
    static partial void RegisterFinance(WidgetRegistry r);
    static partial void RegisterAnalytics(WidgetRegistry r);
    static partial void RegisterDeveloper(WidgetRegistry r);
    static partial void RegisterSocial(WidgetRegistry r);
    static partial void RegisterProductivity(WidgetRegistry r);
    static partial void RegisterClocks(WidgetRegistry r);
    static partial void RegisterWeather(WidgetRegistry r);
    static partial void RegisterStocks(WidgetRegistry r);
    static partial void RegisterSystem(WidgetRegistry r);
    static partial void RegisterMedia(WidgetRegistry r);
    static partial void RegisterFiles(WidgetRegistry r);
}

public static class WidgetCategories
{
    public static readonly (string Id, string Name)[] All =
    {
        ("ai", "AI"),
        ("productivity", "Productivity"),
        ("system", "System"),
        ("apps", "Apps & Files"),
        ("media", "Media & Audio"),
        ("analytics", "Analytics"),
        ("social", "Social"),
        ("stocks", "Stocks"),
        ("finance", "Finance"),
        ("weather", "Weather"),
        ("online", "Online & Mail"),
        ("clocks", "Clocks")
    };

    public static string NameOf(string id) =>
        All.FirstOrDefault(c => c.Id == id).Name ?? id;
}





