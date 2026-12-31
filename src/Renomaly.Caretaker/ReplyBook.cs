using System.Text.Json.Nodes;
using Dalamud.Interface;

namespace Renomaly.Caretaker;

/// <summary>
/// Passes answers between plugins. What a button does stays in the plugin that gave the answer: the other one gets a name
/// for it, and sends that name back when the player clicks. So a button always runs with its own plugin's checks.
/// </summary>
internal sealed class ReplyBook
{
    // He says one thing at a time. This leaves room for a reminder that's under way, and for answers that lead to others.
    private const int Keeps = 24;

    private readonly Dictionary<int, CaretakerReply> kept = [];
    private int last;

    /// <summary>What the plugin that gave an answer does for it.</summary>
    /// <param name="act">The name of what to do.</param>
    /// <param name="reply">Which answer.</param>
    /// <param name="words">What the player wrote, when he asked them something.</param>
    /// <returns>The next answer, or null for none.</returns>
    public delegate CaretakerReply? Doing(string act, int reply, string? words);

    /// <summary>Writes an answer down, and keeps what its buttons do.</summary>
    /// <param name="reply">The answer.</param>
    public JsonObject Write(CaretakerReply reply)
    {
        ArgumentNullException.ThrowIfNull(reply);
        var id = ++last;
        kept[id] = reply;
        kept.Remove(id - Keeps);
        return new JsonObject
        {
            ["id"] = id,
            ["text"] = reply.Says.Text,
            ["marks"] = new JsonArray([.. reply.Says.Marks.Select(m => (JsonNode)new JsonObject { ["start"] = m.Start, ["length"] = m.Length, ["keys"] = Parcel.Of(m.Keys) })]),
            ["rows"] = new JsonArray([.. reply.Rows.Select(r => (JsonNode)Write(r))]),
            ["chips"] = new JsonArray([.. reply.Chips.Select(c => (JsonNode)Write(c))]),
            ["looks"] = reply.Looks,
            ["unsure"] = reply.Unsure,
            ["glad"] = reply.Glad,
            ["patience"] = reply.Patience,
            ["once"] = reply.Once is not null,
            ["opens"] = reply.Opens is not null,
            ["hears"] = reply.Hears is not null,
        }
        .With("main", reply.Main is { } main ? Write(main) : null)
        .With("other", reply.Other is { } other ? Write(other) : null)
        .With("crop", reply.Crop)
        .With("hint", reply.Hint)
        .With("note", reply.Note)
        .With("mood", reply.Mood?.ToString())
        .With("job", reply.Job == 0 ? null : reply.Job);
    }

    /// <summary>Does what another plugin asks for by its name.</summary>
    /// <param name="act">The name.</param>
    /// <param name="id">Which answer it belongs to.</param>
    /// <param name="words">What the player wrote, or null.</param>
    /// <returns>The next answer, or null for none.</returns>
    /// <exception cref="InvalidOperationException">The answer isn't known any more.</exception>
    public CaretakerReply? Do(string act, int id, string? words)
    {
        ArgumentNullException.ThrowIfNull(act);
        if (!kept.TryGetValue(id, out var reply))
        {
            throw new InvalidOperationException("That answer is too long ago.");
        }

        var (name, number) = act.Split(':') is [var before, var after] && int.TryParse(after, out var parsed) ? (before, parsed) : (act, -1);
        switch (name)
        {
            case "once":
                return reply.Once?.Invoke();
            case "hears":
                return reply.Hears?.Invoke(words ?? string.Empty);
            case "opens":
                reply.Opens?.Invoke();
                return null;
            case "main":
                reply.Main?.Run();
                return null;
            case "other":
                reply.Other?.Run();
                return null;
            case "chip" when number >= 0 && number < reply.Chips.Count:
                reply.Chips[number].Run();
                return null;
            case "row" when number >= 0 && number < reply.Rows.Count:
                reply.Rows[number].Run?.Invoke();
                return null;
            default:
                throw new InvalidOperationException("That answer has no such button.");
        }
    }

    /// <summary>Gets an answer that was written down, or null when it's too long ago.</summary>
    /// <param name="id">Which one.</param>
    public CaretakerReply? Of(int id) => kept.GetValueOrDefault(id);

    /// <summary>Forgets every answer.</summary>
    public void Clear() => kept.Clear();

    /// <summary>Reads another plugin's answer.</summary>
    /// <param name="from">What it wrote.</param>
    /// <param name="plugin">Its internal name.</param>
    /// <param name="does">Asks it to do something.</param>
    /// <param name="says">Says what comes of a button, when that's an answer.</param>
    public static CaretakerReply Read(JsonObject from, string plugin, Doing does, Action<CaretakerReply> says)
    {
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(does);
        ArgumentNullException.ThrowIfNull(says);
        var id = from.Whole("id");
        var text = from.Text("text");
        return new CaretakerReply(new Speech(text, [.. from.Parts("marks").Select(m => new SpeechMark(m.Whole("start"), m.Whole("length"), Keys(m))).Where(m => m.Start >= 0 && m.Length >= 0 && m.Start <= text.Length - m.Length)]))
        {
            From = plugin,
            Number = id,
            Looks = from.Is("looks", true),
            Unsure = from.Is("unsure"),
            Glad = from.Is("glad"),
            Mood = from.One<CaretakerAct>("mood"),
            Job = from.Number("job") is null ? 0 : from.Whole("job"),
            Crop = from.Number("crop") is null ? null : from.Whole("crop"),
            Hint = from.Words("hint"),
            Note = from.Words("note"),
            Patience = (float)Math.Clamp(from.Number("patience") ?? 6, 0, 60),
            Once = from.Is("once") ? () => does("once", id, null) : null,
            Hears = from.Is("hears") ? words => does("hears", id, words) : null,
            Opens = from.Is("opens") ? Runs("opens") : null,
            Main = from["main"] is JsonObject main ? Button(main, "main") : null,
            Other = from["other"] is JsonObject other ? Button(other, "other") : null,
            Chips = [.. from.Parts("chips").Select((c, i) => Button(c, $"chip:{i}"))],
            Rows = [.. from.Parts("rows").Select((r, i) => Row(r, $"row:{i}"))],
        };

        Action Runs(string act) => () =>
        {
            if (does(act, id, null) is { } next)
            {
                says(next);
            }
        };

        CaretakerButton Button(JsonObject one, string act) => new(one.Text("words"), Icon(one), Runs(act), one.Words("id")) { Ends = one.Is("ends") };

        CaretakerRow Row(JsonObject one, string act) => new(one.Text("title"), Icon(one))
        {
            Picture = one.Whole("picture") is > 0 and var picture ? (uint)picture : null,
            Note = one.Words("note"),
            Whole = one.Is("whole"),
            Value = one.Words("value"),
            Tone = one.One<Tone>("tone") ?? Tone.Plain,
            Ink = one.One<Tone>("ink"),
            Run = one.Is("runs") ? Runs(act) : null,
            Keys = Keys(one),
        };

        IReadOnlyList<string> Keys(JsonObject one) => [.. one.List("keys").Select(k => FarKey.Of(plugin, k))];

        static FontAwesomeIcon Icon(JsonObject one) => (FontAwesomeIcon)one.Whole("icon");
    }

    private static JsonObject Write(CaretakerButton button) => new JsonObject { ["words"] = button.Words, ["icon"] = (int)button.Icon, ["ends"] = button.Ends }.With("id", button.Id);

    private static JsonObject Write(CaretakerRow row) => new JsonObject
    {
        ["title"] = row.Title,
        ["icon"] = (int)row.Icon,
        ["whole"] = row.Whole,
        ["tone"] = row.Tone.ToString(),
        ["runs"] = row.Run is not null,
        ["keys"] = Parcel.Of(row.Keys),
    }
    .With("picture", row.Picture)
    .With("note", row.Note)
    .With("value", row.Value)
    .With("ink", row.Ink?.ToString());
}

/// <summary>What another plugin's page calls a thing, so that nothing with the same name lights up on this one's.</summary>
internal static class FarKey
{
    private const char Between = '\n';

    public static string Of(string plugin, string key) => plugin + Between + key;

    /// <summary>Gets the plugin and what it calls the thing, or null for something of this plugin's.</summary>
    public static (string Plugin, string Key)? Read(string? key) => key?.IndexOf(Between) is >= 0 and var at ? (key[..at], key[(at + 1)..]) : null;
}
