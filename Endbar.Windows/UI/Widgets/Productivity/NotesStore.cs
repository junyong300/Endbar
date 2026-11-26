using System.IO;
using System.Text.Json;

namespace Endbar.UI.Widgets;

public sealed class Note
{
    public string Id { get; set; } = Guid.NewGuid().ToString("n");
    public string Title { get; set; } = "Untitled note";
    public string Body { get; set; } = "";
    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    public string Preview
    {
        get
        {
            var text = string.IsNullOrWhiteSpace(Body) ? "" : Body.Replace("\r", " ").Replace("\n", " ");
            return text.Length <= 44 ? text : text[..44] + "…";
        }
    }
}

/// <summary>Notes for the Notes tile, stored as JSON in %AppData%\endbar\notes.json.</summary>
public sealed class NotesStore
{
    private static NotesStore? _i;
    public static NotesStore I => _i ??= new NotesStore();

    private readonly string _path = Path.Combine(
        Endbar.Core.AppPaths.DataDir, "notes.json");

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public List<Note> Notes { get; private set; } = new();

    private NotesStore() => Load();

    public Note? Latest => Notes.Count == 0 ? null : Notes.OrderByDescending(n => n.UpdatedAt).First();

    public void Load()
    {
        try
        {
            if (File.Exists(_path))
                Notes = JsonSerializer.Deserialize<List<Note>>(File.ReadAllText(_path)) ?? new();
        }
        catch { Notes = new(); }

        if (Notes.Count == 0)
        {
            Notes.Add(new Note
            {
                Title = "Meeting notes",
                Body = "Discuss launch timeline and assign the 0.1.11 release to the team.",
                UpdatedAt = DateTime.Now.AddHours(-2)
            });
            Notes.Add(new Note
            {
                Title = "Widget ideas",
                Body = "World clocks for NYC / LON / TYO, a currency tile for the checkout page.",
                UpdatedAt = DateTime.Now.AddDays(-1)
            });
        }
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            File.WriteAllText(_path, JsonSerializer.Serialize(Notes, Json));
        }
        catch { }
        Changed?.Invoke();
    }

    public event Action? Changed;

    public Note Create(string title = "Untitled note")
    {
        var n = new Note { Title = title, UpdatedAt = DateTime.Now };
        Notes.Insert(0, n);
        Save();
        return n;
    }

    public void Touch(Note n)
    {
        n.UpdatedAt = DateTime.Now;
        Notes.Remove(n);
        Notes.Insert(0, n);
        Save();
    }

    public void Delete(Note n)
    {
        Notes.Remove(n);
        Save();
    }
}
