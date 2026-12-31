using System.Numerics;

namespace Renomaly.Caretaker;

/// <summary>What Caretaker holds or has beside him for a moment.</summary>
/// <param name="Hand">What the free hand holds, seen from that hand.</param>
/// <param name="Head">What's on the roof, seen from the neck.</param>
/// <param name="Ground">What stands beside him.</param>
public sealed record CaretakerProps(CaretakerPart? Hand = null, CaretakerPart? Head = null, CaretakerPart? Ground = null)
{
    /// <summary>Gets how much taller it makes him, so that his bubble makes room for it.</summary>
    public float Taller { get; init; }

    /// <summary>Gets how tall an outfit may be for what's on the roof to fit beside it. It's left out with a taller one.</summary>
    public float Beside { get; init; }
}

/// <summary>
/// Builds small things out of simple shapes, as a part the figure can draw. They're made again for each picture, so every
/// piece can move by itself. Lengths are in the model's units.
/// </summary>
internal sealed class PropMesh
{
    // The strip of the surface's picture that colours are laid over, so that everything has the same grain.
    private const float StripFrom = 0.81f, StripHigh = 0.18f;

    // A white place in that picture, for what has no grain.
    private static readonly Vector2 White = new(0.9961f, 0.7969f);

    private readonly List<Vector3> points = [];
    private readonly List<Vector3> normals = [];
    private readonly List<Vector4> colours = [];
    private readonly List<bool> smooth = [];
    private readonly List<(int A, int B, int C, CaretakerLayer Layer)> triangles = [];

    /// <summary>Gets or sets the layer of what's added next. Within one, what's further off is painted first.</summary>
    public CaretakerLayer Layer { get; set; } = CaretakerLayer.Base;

    /// <summary>Gets or sets a value indicating whether what's added next has no grain, like smoke.</summary>
    public bool Smooth { get; set; }

    /// <summary>Gets or sets where what's added next is put.</summary>
    public Matrix4x4 Place { get; set; } = Matrix4x4.Identity;

    /// <summary>Adds things while they're put somewhere else, seen from where it adds now.</summary>
    public void Within(Matrix4x4 place, Action adds)
    {
        var before = Place;
        Place = place * before;
        adds();
        Place = before;
    }

    /// <summary>Adds one flat face. Its corners go against the clock, seen from outside.</summary>
    public PropMesh Face(string ink, params ReadOnlySpan<Vector3> corners)
    {
        Flat(Ink(ink, 0), corners);
        return this;
    }

    /// <summary>Adds a box.</summary>
    /// <param name="middle">Its middle.</param>
    /// <param name="size">How large it is.</param>
    /// <param name="ink">Its colour, such as "#F2BE55".</param>
    /// <param name="glow">How much it shines by itself, 0 to 1.</param>
    public PropMesh Box(Vector3 middle, Vector3 size, string ink, float glow = 0)
    {
        var colour = Ink(ink, glow);
        Vector3 At(int x, int y, int z) => middle + (new Vector3(x, y, z) * size / 2);
        Flat(colour, At(-1, -1, -1), At(1, -1, -1), At(1, -1, 1), At(-1, -1, 1));
        Flat(colour, At(1, 1, -1), At(-1, 1, -1), At(-1, 1, 1), At(1, 1, 1));
        Flat(colour, At(1, -1, -1), At(1, 1, -1), At(1, 1, 1), At(1, -1, 1));
        Flat(colour, At(-1, 1, -1), At(-1, -1, -1), At(-1, -1, 1), At(-1, 1, 1));
        Flat(colour, At(-1, -1, 1), At(1, -1, 1), At(1, 1, 1), At(-1, 1, 1));
        Flat(colour, At(-1, 1, -1), At(1, 1, -1), At(1, -1, -1), At(-1, -1, -1));
        return this;
    }

    /// <summary>Adds a round bar that can get thinner towards its end.</summary>
    /// <param name="from">Where it starts.</param>
    /// <param name="to">Where it ends.</param>
    /// <param name="thick">Its radius at the start.</param>
    /// <param name="end">Its radius at the end.</param>
    /// <param name="ink">Its colour.</param>
    /// <param name="sides">How many sides it has.</param>
    /// <param name="glow">How much it shines by itself.</param>
    public PropMesh Bar(Vector3 from, Vector3 to, float thick, float end, string ink, int sides = 9, float glow = 0)
    {
        var colour = Ink(ink, glow);
        var along = Vector3.Normalize(to - from);
        var across = Vector3.Normalize(Vector3.Cross(along, MathF.Abs(along.Y) < 0.9f ? Vector3.UnitY : Vector3.UnitX));
        var up = Vector3.Cross(along, across);
        var first = points.Count;
        Vector3 Out(int side)
        {
            var (sin, cos) = MathF.SinCos(side * MathF.Tau / sides);
            return (across * cos) + (up * sin);
        }

        for (var i = 0; i < sides; i++)
        {
            Point(from + (Out(i) * thick), Out(i), colour);
            Point(to + (Out(i) * end), Out(i), colour);
        }

        for (var i = 0; i < sides; i++)
        {
            var next = (i + 1) % sides;
            Triangle(first + (i * 2), first + (next * 2), first + (next * 2) + 1);
            Triangle(first + (i * 2), first + (next * 2) + 1, first + (i * 2) + 1);
        }

        // An end that thin has no face.
        const float Sharp = 0.02f;
        if (end > Sharp)
        {
            Flat(colour, [.. Enumerable.Range(0, sides).Select(i => to + (Out(i) * end))]);
        }

        if (thick > Sharp)
        {
            Flat(colour, [.. Enumerable.Range(0, sides).Select(i => from + (Out(sides - 1 - i) * thick))]);
        }

        return this;
    }

    /// <summary>Adds a round bar as thick at both ends.</summary>
    public PropMesh Bar(Vector3 from, Vector3 to, float thick, string ink, int sides = 9, float glow = 0) => Bar(from, to, thick, thick, ink, sides, glow);

    /// <summary>Adds bars from point to point.</summary>
    public PropMesh Path(string ink, float thick, params ReadOnlySpan<Vector3> over)
    {
        for (var i = 0; i < over.Length - 1; i++)
        {
            Bar(over[i], over[i + 1], thick, ink, 7);
        }

        return this;
    }

    /// <summary>Adds a ball or an egg.</summary>
    /// <param name="middle">Its middle.</param>
    /// <param name="reach">How far it reaches each way.</param>
    /// <param name="ink">Its colour.</param>
    /// <param name="glow">How much it shines by itself.</param>
    /// <param name="sides">How many sides it has.</param>
    /// <param name="rows">How many rows, from the bottom to the top.</param>
    public PropMesh Ball(Vector3 middle, Vector3 reach, string ink, float glow = 0, int sides = 10, int rows = 6)
    {
        if (MathF.Min(reach.X, MathF.Min(reach.Y, reach.Z)) < 0.002f)
        {
            return this;
        }

        var colour = Ink(ink, glow);
        var first = points.Count;
        for (var i = 0; i <= rows; i++)
        {
            var (high, across) = MathF.SinCos((MathF.PI * i / rows) - (MathF.PI / 2));
            for (var j = 0; j < sides; j++)
            {
                var (sin, cos) = MathF.SinCos(j * MathF.Tau / sides);
                var way = new Vector3(across * cos, across * sin, high);
                Point(middle + (way * reach), way / reach, colour);
            }
        }

        for (var i = 0; i < rows; i++)
        {
            for (var j = 0; j < sides; j++)
            {
                var (a, b) = (first + (i * sides) + j, first + (i * sides) + ((j + 1) % sides));
                if (i > 0)
                {
                    Triangle(a, b, b + sides);
                }

                if (i < rows - 1)
                {
                    Triangle(a, b + sides, a + sides);
                }
            }
        }

        return this;
    }

    /// <summary>Adds a ball.</summary>
    public PropMesh Ball(Vector3 middle, float reach, string ink, float glow = 0) => Ball(middle, new Vector3(reach), ink, glow);

    /// <summary>Adds a flat piece, cut along an outline.</summary>
    /// <param name="outline">Its outline, seen from the front: right and up.</param>
    /// <param name="away">How far off its middle is.</param>
    /// <param name="thick">How thick it is.</param>
    /// <param name="ink">Its colour.</param>
    /// <param name="edge">The colour of its edge, or null for the same.</param>
    /// <param name="glow">How much it shines by itself.</param>
    public PropMesh Plate(Vector2[] outline, float away, float thick, string ink, string? edge = null, float glow = 0)
    {
        var (colour, side) = (Ink(ink, glow), Ink(edge ?? ink, glow));
        var area = 0f;
        for (var i = 0; i < outline.Length; i++)
        {
            area += Cross(outline[i], outline[(i + 1) % outline.Length]);
        }

        if (MathF.Abs(area) < 1e-5f)
        {
            return this;
        }

        if (area < 0)
        {
            outline = [.. outline.Reverse()];
        }

        Vector3 Front(Vector2 at) => new(at.X, away - (thick / 2), at.Y);
        Vector3 Behind(Vector2 at) => new(at.X, away + (thick / 2), at.Y);
        var front = Array.ConvertAll(outline, at => Point(Front(at), -Vector3.UnitY, colour));
        var behind = Array.ConvertAll(outline, at => Point(Behind(at), Vector3.UnitY, colour));
        foreach (var (a, b, c) in Cut(outline))
        {
            Triangle(front[a], front[b], front[c]);
            Triangle(behind[c], behind[b], behind[a]);
        }

        for (var i = 0; i < outline.Length; i++)
        {
            var (a, b) = (outline[i], outline[(i + 1) % outline.Length]);
            Flat(side, Behind(a), Behind(b), Front(b), Front(a));
        }

        return this;
    }

    /// <summary>Adds a ring that stands upright, or a part of one.</summary>
    /// <param name="middle">Its middle.</param>
    /// <param name="reach">Its radius.</param>
    /// <param name="thick">How thick it is.</param>
    /// <param name="ink">Its colour.</param>
    /// <param name="from">The angle it starts at.</param>
    /// <param name="to">The angle it ends at.</param>
    /// <param name="pieces">How many pieces it's made of.</param>
    /// <param name="glow">How much it shines by itself.</param>
    /// <param name="wide">How wide it is for its height.</param>
    public PropMesh Ring(Vector3 middle, float reach, float thick, string ink, float from = 0, float to = MathF.Tau, int pieces = 20, float glow = 0, float wide = 1)
    {
        Vector3 At(float angle) => middle + new Vector3(reach * wide * MathF.Cos(angle), 0, reach * MathF.Sin(angle));
        for (var i = 0; i < pieces; i++)
        {
            Bar(At(from + ((to - from) * i / pieces)), At(from + ((to - from) * (i + 1) / pieces)), thick, ink, 6, glow);
        }

        return this;
    }

    /// <summary>Makes the part.</summary>
    /// <param name="grows">Where all of it is put, such as while it gets larger, or null for as it is.</param>
    public CaretakerPart Part(Matrix4x4? grows = null)
    {
        var layers = new (int First, int Count)[Enum.GetValues<CaretakerLayer>().Length];
        var sorted = triangles.OrderBy(t => t.Layer).ToList();
        var corners = new ushort[sorted.Count * 3];
        for (var i = 0; i < sorted.Count; i++)
        {
            var (a, b, c, layer) = sorted[i];
            (corners[i * 3], corners[(i * 3) + 1], corners[(i * 3) + 2]) = (checked((ushort)a), checked((ushort)b), checked((ushort)c));
            ref var one = ref layers[(int)layer];
            one = (one.Count == 0 ? i : one.First, one.Count + 1);
        }

        var by = grows ?? Matrix4x4.Identity;
        Vector3[] placed = [.. points.Select(p => Vector3.Transform(p, by))];
        Vector2[] skin = [.. points.Select((p, i) => smooth[i] ? White : new Vector2(0.05f + (0.9f * MathF.Abs(((p.X * 0.11f) + (p.Y * 0.07f) + 0.3f) % 1)), StripFrom + (StripHigh * MathF.Abs(((p.Z * 0.09f) + 0.4f) % 1))))];
        return new CaretakerPart(placed, [.. normals], skin, corners, layers, Beside(corners), [], [.. colours]);
    }

    // Which triangle is on the other side of each edge, so that only the outline is softened. Corners in one place count as one.
    private int[] Beside(ushort[] corners)
    {
        Dictionary<(int, int, int), int> places = new(points.Count);
        var same = new int[points.Count];
        for (var i = 0; i < same.Length; i++)
        {
            var at = points[i] * 500;
            var key = ((int)MathF.Round(at.X), (int)MathF.Round(at.Y), (int)MathF.Round(at.Z));
            if (!places.TryGetValue(key, out same[i]))
            {
                places[key] = same[i] = places.Count;
            }
        }

        var beside = new int[corners.Length];
        Array.Fill(beside, -1);
        Dictionary<(int, int), int> open = new(corners.Length);
        for (var i = 0; i < corners.Length; i++)
        {
            var (a, b) = (same[corners[i]], same[corners[i % 3 == 2 ? i - 2 : i + 1]]);
            if (open.Remove((b, a), out var other))
            {
                (beside[i], beside[other]) = (other / 3, i / 3);
            }
            else
            {
                open[(a, b)] = i;
            }
        }

        return beside;
    }

    /// <summary>Cuts an outline into triangles, one corner at a time.</summary>
    private static List<(int A, int B, int C)> Cut(Vector2[] outline)
    {
        List<(int, int, int)> cut = [];
        var left = Enumerable.Range(0, outline.Length).ToList();
        for (var i = 0; left.Count > 3 && i < left.Count;)
        {
            var (a, b, c) = (left[(i + left.Count - 1) % left.Count], left[i], left[(i + 1) % left.Count]);
            if (Turn(outline[a], outline[b], outline[c]) > 1e-7f && !left.Any(p => p != a && p != b && p != c && Inside(outline[p], outline[a], outline[b], outline[c])))
            {
                cut.Add((a, b, c));
                left.RemoveAt(i);
                i = 0;
            }
            else
            {
                i++;
            }
        }

        for (var i = 1; i < left.Count - 1; i++)
        {
            cut.Add((left[0], left[i], left[i + 1]));
        }

        return cut;
    }

    private static bool Inside(Vector2 at, Vector2 a, Vector2 b, Vector2 c) => Turn(a, b, at) >= 0 && Turn(b, c, at) >= 0 && Turn(c, a, at) >= 0;

    private static float Turn(Vector2 a, Vector2 b, Vector2 c) => Cross(b - a, c - a);

    private static float Cross(Vector2 a, Vector2 b) => (a.X * b.Y) - (a.Y * b.X);

    private static Vector4 Ink(string ink, float glow)
    {
        var all = Convert.ToInt32(ink[1..], 16);
        return new Vector4(((all >> 16) & 255) / 255f, ((all >> 8) & 255) / 255f, (all & 255) / 255f, glow);
    }

    // A little lighter and darker from place to place, as if it were painted.
    private int Point(Vector3 at, Vector3 normal, Vector4 colour)
    {
        var shade = Smooth ? 1 : 0.99f + (0.05f * MathF.Sin((at.X * 7) + (at.Z * 5) + (at.Y * 9)));
        smooth.Add(Smooth);
        points.Add(Vector3.Transform(at, Place));
        normals.Add(Vector3.Normalize(Vector3.TransformNormal(normal, Place)));
        colours.Add(new Vector4(Vector3.Min(colour.AsVector3() * shade, Vector3.One), colour.W));
        return points.Count - 1;
    }

    private void Triangle(int a, int b, int c) => triangles.Add((a, b, c, Layer));

    // Its corners go against the clock, seen from outside.
    private void Flat(Vector4 colour, params ReadOnlySpan<Vector3> corners)
    {
        var normal = Vector3.Normalize(Vector3.Cross(corners[1] - corners[0], corners[2] - corners[0]));
        var first = points.Count;
        foreach (var corner in corners)
        {
            Point(corner, normal, colour);
        }

        for (var i = 1; i < corners.Length - 1; i++)
        {
            Triangle(first, first + i, first + i + 1);
        }
    }
}
