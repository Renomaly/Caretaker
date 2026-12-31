using System.Numerics;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Renomaly.Caretaker;

/// <summary>
/// Reads and writes what plugins pass to each other. It's text, because Dalamud can't share a plugin's own types, and
/// another version of Caretaker may leave out a part, or send one that this version doesn't know. So nothing here fails
/// over a part that's missing or odd. It goes through no serializer that remembers types: .NET would keep every version of
/// a plugin in memory for those.
/// </summary>
public static class Parcel
{
    /// <summary>Reads a text, or gives null when it's nothing of Caretaker's.</summary>
    public static JsonObject? Open(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }

        try
        {
            return JsonNode.Parse(text) as JsonObject;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static string Text(this JsonObject from, string name) => from.Words(name) ?? string.Empty;

    public static string? Words(this JsonObject from, string name) => from[name] is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;

    public static bool Is(this JsonObject from, string name, bool otherwise = false) => from[name] is JsonValue value && value.TryGetValue<bool>(out var on) ? on : otherwise;

    public static double? Number(this JsonObject from, string name) => Number(from[name]);

    public static int Whole(this JsonObject from, string name, int otherwise = 0) => from.Number(name) is { } number and >= int.MinValue and <= int.MaxValue ? (int)number : otherwise;

    public static long Long(this JsonObject from, string name) => from[name] is JsonValue value && value.TryGetValue<long>(out var number) ? number : 0;

    public static Vector2? Point(this JsonObject from, string name) => from[name] is JsonArray { Count: 2 } two && Number(two[0]) is { } x && Number(two[1]) is { } y && double.IsFinite(x) && double.IsFinite(y) ? new Vector2((float)x, (float)y) : null;

    public static IReadOnlyList<string> List(this JsonObject from, string name) => from[name] is JsonArray all ? [.. all.OfType<JsonValue>().Select(v => v.TryGetValue<string>(out var text) ? text : null).OfType<string>()] : [];

    public static IEnumerable<JsonObject> Parts(this JsonObject from, string name) => from[name] is JsonArray all ? all.OfType<JsonObject>() : [];

    /// <summary>Gets one of an enum's values by its name, or null for one that this version doesn't have.</summary>
    public static T? One<T>(this JsonObject from, string name)
        where T : struct, Enum => from.Words(name) is { Length: > 0 } text && !char.IsAsciiDigit(text[0]) && text[0] != '-' && Enum.TryParse<T>(text, out var one) && Enum.IsDefined(one) ? one : null;

    public static JsonNode? Of(Vector2? point) => point is { } at ? new JsonArray(JsonValue.Create(at.X), JsonValue.Create(at.Y)) : null;

    public static JsonNode Of(IEnumerable<string> all) => new JsonArray([.. all.Select(t => (JsonNode)JsonValue.Create(t))]);

    /// <summary>Adds a part, unless there's nothing to say.</summary>
    public static JsonObject With(this JsonObject to, string name, JsonNode? value)
    {
        if (value is not null)
        {
            to[name] = value;
        }

        return to;
    }

    // A number read from text can be asked for as any kind. One that was put there is only of its own.
    private static double? Number(JsonNode? node) => node is not JsonValue value ? null
        : value.TryGetValue<double>(out var number) ? number
        : value.TryGetValue<float>(out var small) ? small
        : value.TryGetValue<int>(out var whole) ? whole
        : value.TryGetValue<long>(out var large) ? large : null;
}
