using System.Numerics;

namespace Renomaly.Caretaker;

public static partial class CaretakerSkits
{
    /// <summary>How long he thinks before the chimney comes up, and how long it stays once he knows, in seconds.</summary>
    internal const float ChimneyFrom = 0.35f, ChimneyStays = 1.3f;

    // The chimney's sides, how far off its middle is, how deep it is and how high a row of bricks is.
    private const float West = 0.95f, East = 1.85f, Off = -0.35f, Deep = 0.9f, Row = 0.235f, Joint = 0.045f;

    // How far the roof goes down for each step to the right.
    private const float Slope = 0.93f;

    // How tall an outfit may be for the chimney to stand beside it, like with a star at the top of the roof. A hat needs the room.
    private const float BesideTop = 1.2f;

    private const string Mortar = "#D2B597", Smoke = "#F3EEE6";

    // How long a puff of smoke lasts, and how many there are at once.
    private const float PuffSeconds = 2.38f;
    private const int Puffs = 4;

    private static readonly string[] Bricks = ["#AD6049", "#BC7055", "#A65A44"];

    /// <summary>How he stands while he thinks for longer: a hand at his chin, and his eyes up and down again.</summary>
    /// <param name="t">How long he has been thinking, in seconds.</param>
    internal static CaretakerPose Pondering(float t)
    {
        var up = (int)(t / 0.75f) % 2 == 1;
        return Rest with
        {
            HandL = At(-1.0f, -2.5f, 3.35f),
            ElbowL = At(-2.7f, -1.5f, 1.8f),
            Look = up ? new(0.15f, 0.26f) : new(-0.28f, 0.2f),
            Smile = 0.15f,
            Wide = 0.55f,
            Tilt = up ? 6 : -7,
            Turn = up ? 6 : -14,
            Nod = -3,
            Light = 1.3f,
        };
    }

    /// <summary>Builds the little chimney on his roof, with its smoke.</summary>
    /// <param name="t">How long it has been there, in seconds.</param>
    /// <param name="known">How long he has known the answer, in seconds. 0 while he still thinks.</param>
    internal static CaretakerProps? Chimney(float t, float known)
    {
        var size = Math.Min(Spring(t / 0.3f), 1 - Ease((known - ChimneyStays + 0.3f) / 0.3f));
        if (size < 0.02f)
        {
            return null;
        }

        var top = Roof(East) + ((5.2f - Roof(East)) * size);
        PropMesh mesh = new() { Layer = CaretakerLayer.Ridge, Smooth = true };
        var row = 0;
        for (var low = top - Row; low > Roof(East) - Row; low -= Row, row++)
        {
            // Every other row starts with a longer brick.
            var (even, joint, high) = (row % 2 == 0, low + Joint, low + Row);
            var middle = West + ((East - West) * (even ? 0.58f : 0.32f));
            Field(mesh, West, East, low, joint, Mortar);
            Side(mesh, low, joint, Mortar);
            Field(mesh, West, middle - (Joint / 2), joint, high, Bricks[row % 3]);
            Field(mesh, middle - (Joint / 2), middle + (Joint / 2), joint, high, Mortar);
            Field(mesh, middle + (Joint / 2), East, joint, high, Bricks[(row + 1) % 3]);
            Side(mesh, joint, high, Bricks[(row + 2) % 3], Bricks[(row + 1) % 3], even ? 0.4f : 0.65f);
        }

        const float Middle = (West + East) / 2;
        mesh.Layer = CaretakerLayer.FrontTrim;
        mesh.Box(At(Middle, Off, top + 0.07f), At(1.12f, 1.12f, 0.15f), "#E6D6BC");
        mesh.Layer = CaretakerLayer.Top;
        mesh.Bar(At(Middle, Off, top + 0.13f), At(Middle, Off, top + 0.5f), 0.27f, 0.23f, "#C98A62", 16)
            .Bar(At(Middle, Off, top + 0.45f), At(Middle, Off, top + 0.55f), 0.29f, "#D69A72", 16);
        for (var i = 0; i < Puffs; i++)
        {
            var part = ((t / PuffSeconds) + ((float)i / Puffs)) % 1;
            var born = t - (part * PuffSeconds);
            if (born < 0.2f)
            {
                continue;
            }

            // Those that come once he knows are larger.
            var puff = (0.13f + (0.3f * Ease(part / 0.45f))) * (1 - Ease((part - 0.62f) / 0.38f)) * size * (known > 0 && born > t - known ? 1.45f : 1);
            if (puff >= 0.02f)
            {
                var at = At(Middle + (0.12f * Sin((part * 7) + (i * 2))) + (0.75f * part * part), Off, top + 0.6f + (part * 2.1f));
                mesh.Ball(at, At(puff, puff, puff * 0.92f), Smoke, 0.45f, 18, 11)
                    .Ball(at + At(puff * 0.72f, -0.05f, puff * -0.22f), At(puff * 0.66f, puff * 0.66f, puff * 0.6f), Smoke, 0.45f, 16, 9)
                    .Ball(at + At(puff * -0.68f, -0.04f, puff * -0.12f), At(puff * 0.58f, puff * 0.58f, puff * 0.54f), Smoke, 0.45f, 16, 9);
            }
        }

        return new CaretakerProps(Head: mesh.Part()) { Beside = BesideTop };
    }

    private static float Roof(float x) => 4.70f - (Slope * x);

    // A field of the front, cut off where the roof is. They lie beside each other, so none is painted over another.
    private static void Field(PropMesh mesh, float from, float to, float low, float high, string ink)
    {
        const float Near = Off - (Deep / 2);
        var (left, right) = (Roof(from), Roof(to));
        if (right >= high)
        {
            return;
        }

        List<Vector3> corners = [];
        corners.Add(left >= high ? At(from + ((left - high) / Slope), Near, high) : At(from, Near, Math.Max(low, left)));
        if (left > low && right < low)
        {
            corners.Add(At(from + ((left - low) / Slope), Near, low));
        }

        corners.Add(At(to, Near, Math.Max(low, right)));
        corners.Add(At(to, Near, high));
        if (left < high)
        {
            corners.Add(At(from, Near, high));
        }

        if (corners.Count > 2)
        {
            mesh.Face(ink, [.. corners]);
        }
    }

    // A row on both of its sides: one colour, or two bricks with a joint between them.
    private static void Side(PropMesh mesh, float low, float high, string ink, string? next = null, float cut = 0)
    {
        const float Near = Off - (Deep / 2), Far = Off + (Deep / 2);
        foreach (var x in (ReadOnlySpan<float>)[East, West])
        {
            var foot = Math.Max(low, Roof(x));
            if (foot >= high)
            {
                continue;
            }

            void Half(float from, float to, string colour)
            {
                var (a, b) = x == East ? (from, to) : (to, from);
                mesh.Face(colour, At(x, a, foot), At(x, b, foot), At(x, b, high), At(x, a, high));
            }

            if (next is null)
            {
                Half(Near, Far, ink);
                continue;
            }

            var middle = Near + (Deep * cut);
            Half(Near, middle - (Joint / 2), ink);
            Half(middle - (Joint / 2), middle + (Joint / 2), Mortar);
            Half(middle + (Joint / 2), Far, next);
        }
    }
}
