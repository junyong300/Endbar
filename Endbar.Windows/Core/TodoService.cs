using System.IO;
using System.Text.Json;

namespace Endbar.Core;

public sealed class TodoItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("n");
    public string Text { get; set; } = "";
    public bool Done { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime? Due { get; set; }
    public string? Source { get; set; }
}

public sealed class TodoService
{
    private readonly string _path = Path.Combine(
        Endbar.Core.AppPaths.DataDir, "todos.json");

    public List<TodoItem> Items { get; private set; } = new();
    public event Action? Changed;

    public TodoService() => Load();

    public void Load()
    {
        try
        {
            if (File.Exists(_path))
                Items = JsonSerializer.Deserialize<List<TodoItem>>(File.ReadAllText(_path)) ?? new();
        }
        catch { Items = new(); }
        if (Items.Count == 0)
        {
            Items.Add(new TodoItem { Text = "Ship the 0.1.11 update" });
            Items.Add(new TodoItem { Text = "Reply to feedback" });
        }
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            File.WriteAllText(_path, JsonSerializer.Serialize(Items, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch { }
        Changed?.Invoke();
    }

    public TodoItem Add(string text)
    {
        var t = new TodoItem { Text = text };
        Items.Add(t);
        Save();
        return t;
    }

    public void Toggle(string id)
    {
        var t = Items.FirstOrDefault(x => x.Id == id);
        if (t == null) return;
        t.Done = !t.Done;
        Save();
    }

    public void Remove(string id)
    {
        Items.RemoveAll(x => x.Id == id);
        Save();
    }

    public int OpenCount => Items.Count(i => !i.Done);
    public TodoItem? Next => Items.Where(i => !i.Done).OrderBy(i => i.CreatedAt).FirstOrDefault();
    public double Progress => Items.Count == 0 ? 0 : Items.Count(i => i.Done) * 100.0 / Items.Count;
}
