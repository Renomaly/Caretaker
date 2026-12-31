using System.Numerics;

namespace Renomaly.Caretaker;

/// <summary>A little act of Caretaker's, from its first moment to its last.</summary>
/// <param name="Seconds">How long it takes.</param>
/// <param name="Pose">How he stands so many seconds into it. He gets there softly, as always.</param>
/// <param name="Props">What he has in his hand, on his roof or beside him then, or null for nothing.</param>
internal sealed record CaretakerSkit(float Seconds, Func<float, CaretakerPose> Pose, Func<float, CaretakerProps?>? Props = null);

/// <summary>Caretaker's little acts. Renomaly approved each of them as a moving picture (2026-12-31).</summary>
public static partial class CaretakerSkits
{
    /// <summary>How long he twirls when he comes out as a new job, and when that starts, in seconds.</summary>
    internal const float TwirlFrom = 0.12f,
        TwirlSeconds = 0.62f;

    private static readonly CaretakerPose Rest = new();

    private static readonly Dictionary<CaretakerAct, CaretakerSkit> Acts = new()
    {
        [CaretakerAct.Lantern] = Lantern(),
        [CaretakerAct.Peekaboo] = Peekaboo(),
        [CaretakerAct.Shy] = Shy(),
        [CaretakerAct.Dizzy] = Dizzy(),
        [CaretakerAct.Sneeze] = Sneeze(),
        [CaretakerAct.Inspect] = Inspect(),
        [CaretakerAct.Star] = Star(),
        [CaretakerAct.Water] = Water(),
        [CaretakerAct.Sold] = Sold(),
        [CaretakerAct.Wave] = Wave(),
    };

    // A class strikes its job's pose.
    private static readonly Dictionary<int, int> JobOf = new()
    {
        [1] = 19,
        [2] = 20,
        [3] = 21,
        [4] = 22,
        [5] = 23,
        [6] = 24,
        [7] = 25,
        [26] = 27,
        [29] = 30,
    };

    /// <summary>Gets the jobs that have a pose of their own, by the game's numbers.</summary>
    public static IReadOnlyCollection<int> KnownJobs => Jobs.Keys;

    /// <summary>Gets how long an act takes, in seconds, or null when it isn't one of these.</summary>
    /// <param name="act">What he does.</param>
    /// <param name="job">The game's number for the job, for <see cref="CaretakerAct.Job"/>.</param>
    public static float? Seconds(CaretakerAct act, int job = 0) => Of(act, job)?.Seconds;

    internal static CaretakerSkit? Of(CaretakerAct act, int job) => act == CaretakerAct.Job ? OfJob(job) : Acts.GetValueOrDefault(act);

    private static CaretakerSkit? OfJob(int job) => Jobs.TryGetValue(JobOf.GetValueOrDefault(job, job), out var skit) ? Whole(skit) : null;

    // He blows on his lantern: the flame dips, flares up again, and he is relieved.
    private static CaretakerSkit Lantern()
    {
        var near = Rest with { HandR = At(2.55f, -2.3f, 6.0f), ElbowR = At(3.0f, -1.4f, 3.6f), Spin = 4, Turn = 16, Look = new(0.25f, -0.05f) };
        static float Flame(float t) =>
            t < 1.5f ? 1
            : t < 2.3f ? 1 - 0.78f * Ease((t - 1.5f) / 0.7f) + 0.08f * Sin(t * 40)
            : t < 3.0f ? 0.2f + 0.05f * Sin(t * 25)
            : t < 4.6f ? 0.2f + 1.15f * Spring((t - 3) / 0.35f) - 0.35f * Ease((t - 3.7f) / 0.6f)
            : 1;
        return new(5.4f, t =>
            (
                t < 0.6f ? Rest
                : t < 1.4f ? near with { Nod = -6, Say = 0.35f, Wide = 0.4f, Open = 0.9f }
                : t < 2.3f ? near with { Nod = 8, Say = 0.3f, Wide = 0.1f, Open = 0.35f, Light = 0 }
                : t < 3.0f ? near with { Open = 1.15f, Say = 0.55f, Wide = 0.8f, Smile = -0.6f, Light = 0, Nod = -3 }
                : t < 4.3f ? near with { Light = 2.6f, Happy = true, Smile = 1.4f, Tilt = 8, HandR = At(2.9f, -2, 5.2f) }
                : Rest with { Smile = 1.3f }
            ) with
            {
                Flame = Flame(t),
            }
        );
    }

    // His roof goes down over his eyes, and he peeks out.
    private static CaretakerSkit Peekaboo()
    {
        var grab = Rest with { Hold = 1, ElbowL = At(-3.7f, -1.3f, 3.6f) };
        return new(5.6f, t =>
            t < 0.5f ? Rest
            : t < 0.9f ? grab with { Smile = 1.3f }
            : t < 2.3f ? grab with { Cap = 27, Lift = -0.25f, Smile = 1.5f, Nod = 3, Tilt = Sin(t * 7) * 3, Stretch = 0.96f }
            : t < 3.1f ? grab with { Cap = 9, Smile = 1.2f, Look = new(-0.1f, -0.12f), Tilt = 7, Nod = 3 }
            : t < 3.7f ? grab with { Cap = 27, Lift = -0.25f, Smile = 1.5f, Nod = 4, Stretch = 0.94f }
            : t < 4.8f
                ? Rest with
                {
                    Lift = 0.55f,
                    Happy = true,
                    Say = 0.7f,
                    Smile = 1.6f,
                    Wide = 1.15f,
                    HandL = At(-3.1f, -1, 5.1f),
                    ElbowL = At(-2.8f, -0.6f, 3.4f),
                    HandR = At(3.5f, -1.4f, 4.6f),
                    Light = 2,
                    Up = 0.35f,
                }
            : Rest with { Smile = 1.3f }
        );
    }

    // He hides behind his lantern, and peers round it.
    private static CaretakerSkit Shy()
    {
        var hide = Rest with
        {
            HandR = At(0.75f, -2.9f, 6.35f),
            ElbowR = At(2.9f, -2.1f, 3.9f),
            HandL = At(-1.5f, -2.2f, 2.6f),
            ElbowL = At(-2.8f, -1.1f, 1.8f),
            Nod = 8,
            Look = new(-0.1f, -0.2f),
            Open = 0.7f,
            Smile = 1.2f,
            Stretch = 0.93f,
            Light = 1.8f,
        };
        return new(6, t =>
            t < 0.5f ? Rest
            : t < 0.95f ? Rest with { Open = 1.12f, Say = 0.4f, Wide = 0.6f, Nod = -4, Up = 0.1f }
            : t < 2.5f ? hide with { Spin = -10 + Sin(t * 5) * 7 }
            : t < 3.7f ? hide with { HandR = At(2.0f, -2.7f, 6.1f), Tilt = -13, Turn = -6, Look = new(0.05f, 0.05f), Open = 1, Aside = -0.35f }
            : t < 4.4f ? hide
            : t < 5.3f ? hide with { HandR = At(2.7f, -2.2f, 4.9f), Happy = true, Tilt = 7, Smile = 1.5f }
            : Rest with { Smile = 1.3f }
        );
    }

    // He was shaken while he was carried, and wobbles.
    private static CaretakerSkit Dizzy()
    {
        return new(4, t =>
            t < 0.15f ? Rest with { Stretch = 0.84f, Nod = 8, Open = 0.4f }
            : t < 3
                ? Rest with
                {
                    Tilt = Sin(t * 5.2f) * 15 * (1 - Ease((t - 1.6f) / 1.5f)),
                    Nod = MathF.Cos(t * 5.2f) * 8 * (1 - Ease((t - 1.6f) / 1.5f)),
                    Aside = Sin(t * 2.6f) * 0.75f * (1 - Ease((t - 1.6f) / 1.5f)),
                    Smile = -0.4f,
                    Wide = 0.6f,
                    Look = new(Sin(t * 9) * 0.3f, MathF.Cos(t * 9) * 0.24f),
                    Open = 0.8f,
                    HandL = At(-3.2f, -1, 2.7f + Sin(t * 6) * 0.5f),
                    ElbowL = At(-2.7f, -0.5f, 2),
                }
            : t < 3.5f ? Rest with { Tilt = Sin(t * 28) * 6, Open = 0.1f, Smile = 0.2f }
            : Rest with { Smile = 1.1f }
        );
    }

    // A sneeze has his roof jump, and he straightens it.
    private static CaretakerSkit Sneeze()
    {
        return new(5.6f, t =>
            t < 0.5f ? Rest
            : t < 1.7f
                ? Rest with
                {
                    Nod = -5 - 7 * Ease((t - 0.5f) / 1.1f),
                    Open = 1 - 0.85f * Ease((t - 0.5f) / 1),
                    Say = 0.2f + 0.5f * Ease((t - 0.5f) / 1.1f),
                    Wide = 0.6f,
                    Stretch = 1.05f,
                    HandL = At(-2.9f, -1.3f, 3),
                    ElbowL = At(-2.8f, -0.6f, 2),
                }
            : t < 1.95f
                ? Rest with
                {
                    Nod = 17,
                    Open = 0.1f,
                    Say = 0.85f,
                    Wide = 0.9f,
                    Stretch = 0.84f,
                    Lift = 1.7f,
                    Askew = -6,
                    HandL = At(-3.3f, -0.9f, 2.6f),
                    ElbowL = At(-2.8f, -0.5f, 2),
                }
            : t < 2.9f ? Rest with { Askew = 9, Lift = 0.12f, Open = 1.12f, Say = 0.3f, Wide = 0.5f, Nod = -2, Look = new(0, 0.22f) }
            : t < 3.5f ? Rest with { Askew = 9, Lift = 0.12f, Hold = 1, ElbowL = At(-3.7f, -1.3f, 3.6f), Smile = -0.2f, Look = new(-0.2f, 0.15f) }
            : t < 4.1f ? Rest with { Hold = 1, ElbowL = At(-3.7f, -1.3f, 3.6f), Smile = 0.6f, Look = new(-0.2f, 0.15f) }
            : Rest with { Smile = 1.3f, Stretch = t < 4.4f ? 1.04f : 1 }
        );
    }

    // He leans in, looks it up and down, and nods.
    private static CaretakerSkit Inspect()
    {
        var look = Rest with
        {
            HandL = At(-1.0f, -2.5f, 3.35f),
            ElbowL = At(-2.7f, -1.5f, 1.8f),
            HandR = At(3.3f, -2.2f, 4.6f),
            ElbowR = At(2.8f, -1.1f, 2.9f),
            Smile = 0,
            Wide = 0.6f,
            Light = 2.2f,
        };
        return new(6.2f, t =>
            t < 0.4f ? Rest
            : t < 1.5f ? look with { Nod = -3, Look = new(0, 0.3f), Open = 0.6f, Tilt = -7, Stretch = 1.05f, Turn = -8 }
            : t < 2.6f ? look with { Nod = 15, Look = new(0, -0.3f), Open = 0.6f, Tilt = 8, Stretch = 0.93f, Turn = 8 }
            : t < 3.5f ? look with { Nod = 9, Tilt = -10, Open = 0.35f, Turn = -4, Look = new(-0.15f, 0) }
            : t < 5.1f ? look with { Nod = (t % 0.8f) < 0.4f ? 16 : -2, Open = 0.12f, Smile = -0.3f }
            : Rest with { Smile = 1.3f, Nod = 0 }
        );
    }

    // He takes out his star, polishes it, and tucks it away.
    private static CaretakerSkit Star()
    {
        return new(
            6,
            t =>
                t < 0.4f ? Rest
                : t < 1.1f ? Rest with { HandL = At(-2.2f, -2.3f, 1.4f), ElbowL = At(-2.9f, -1, 1.5f), Look = new(-0.25f, -0.25f), Nod = 8, Turn = -12 }
                : t < 3.1f
                    ? Rest with
                    {
                        HandL = At(-1.75f + Sin(t * 16) * 0.28f, -2.5f, 2.75f + Sin(t * 16) * 0.12f),
                        ElbowL = At(-2.95f, -1.3f, 1.9f),
                        Look = new(-0.22f, -0.2f),
                        Nod = 9,
                        Turn = -10,
                        Open = 0.75f,
                        Smile = 1.2f,
                    }
                : t < 4.7f
                    ? Rest with
                    {
                        HandL = At(-3.8f, -1.4f, 4.7f),
                        ElbowL = At(-3f, -0.7f, 3.1f),
                        Look = new(-0.28f, 0.26f),
                        Turn = -16,
                        Nod = -6,
                        Tilt = -5,
                        Smile = 1.6f,
                        Light = 1.8f,
                        Happy = t > 3.9f,
                    }
                : t < 5.2f ? Rest with { HandL = At(-2.2f, -2.3f, 1.4f), ElbowL = At(-2.9f, -1, 1.5f), Look = new(-0.2f, -0.2f) }
                : Rest with { Smile = 1.3f },
            t =>
            {
                float s =
                    t < 0.8f ? 0
                    : t < 4.8f ? Spring((t - 0.8f) / 0.3f)
                    : 1 - Ease((t - 4.8f) / 0.3f);
                if (s < 0.02f)
                    return null;
                float g = t < 3.1f ? 0.1f : 0.35f + 0.25f * Sin(t * 9);
                var m = new PropMesh
                {
                    Layer = CaretakerLayer.Sorted,
                    Place =
                        Turned(t > 3.2f ? Sin(t * 4) * 28 : 8)
                        * Lean(t < 3.1f ? Sin(t * 16) * 9 : 0)
                        * Sized(s)
                        * Moved(0, -0.55f, t > 3.1f ? 0.75f * Ease((t - 3.1f) / 0.3f) : 0.1f),
                };
                m.Plate(Star(1.15f, 0.55f), 0, 0.42f, "#FFCF5C", "#E9A63B", g);
                if (t > 3.3f && t < 4.7f)
                    for (int i = 0; i < 4; i++)
                    {
                        float u = (t * 1.3f + i * 0.25f) % 1,
                            a = i * 1.7f + 0.5f;
                        m.Layer = CaretakerLayer.Top;
                        m.Plate(
                            [.. Star(0.32f * Sin(u * MathF.PI), 0.09f * Sin(u * MathF.PI), 4).Select(q => q + new Vector2(MathF.Cos(a) * 1.6f, Sin(a) * 1.5f))],
                            -0.4f,
                            0.05f,
                            "#FFF6D8",
                            null,
                            1
                        );
                    }
                return new CaretakerProps(m.Part());
            }
        );
    }

    // He waters a plant.
    private static CaretakerSkit Water()
    {
        return new(
            6.4f,
            t =>
                t < 0.4f ? Rest
                : t < 1.2f ? Rest with { HandL = At(-2.7f, -1.5f, 3.3f), ElbowL = At(-2.8f, -0.6f, 2.2f), Smile = 1.4f, Look = new(-0.25f, 0), Turn = -10 }
                : t < 4.2f
                    ? Rest with
                    {
                        HandL = At(-2.6f, -1.6f, 4.0f + Sin(t * 3) * 0.12f),
                        ElbowL = At(-2.9f, -0.7f, 2.6f),
                        Look = new(-0.3f, -0.22f),
                        Turn = -18,
                        Nod = 9,
                        Tilt = -6,
                        Smile = 1.3f,
                        Spin = -20,
                    }
                : t < 5.5f ? Rest with { HandL = At(-2.6f, -1.4f, 2.9f), ElbowL = At(-2.8f, -0.6f, 2), Happy = true, Smile = 1.6f, Tilt = -9, Turn = -10, Light = 1.9f }
                : Rest with { Smile = 1.3f },
            t =>
            {
                float s =
                    t < 0.6f ? 0
                    : t < 5.6f ? Spring((t - 0.6f) / 0.3f)
                    : 1 - Ease((t - 5.6f) / 0.3f);
                if (s < 0.02f)
                    return null;
                float tip = -34 * Ease((t - 1.2f) / 0.4f) * (1 - Ease((t - 4.1f) / 0.4f));
                var can = new PropMesh { Layer = CaretakerLayer.Sorted, Place = Lean(tip) * Sized(s) * Moved(0, -0.35f, -0.2f) };
                can.Bar(At(0, 0, -1.75f), At(0, 0, -0.45f), 0.85f, 0.72f, "#4E9C7E", 14)
                    .Bar(At(0, 0, -0.5f), At(0, 0, -0.38f), 0.78f, "#F2BE55", 14)
                    .Bar(At(-0.6f, 0, -1.4f), At(-1.75f, 0, -0.35f), 0.2f, 0.14f, "#4E9C7E", 8)
                    .Bar(At(-1.7f, 0, -0.42f), At(-1.98f, 0, -0.12f), 0.18f, 0.42f, "#F2BE55", 10)
                    .Ring(At(0.0f, 0, -0.35f), 0.62f, 0.1f, "#F2BE55", 0, MathF.PI, 10);
                var g = new PropMesh { Layer = CaretakerLayer.Sorted, Place = Moved(-5.0f, -1.2f, 0) };
                g.Bar(At(0, 0, 0), At(0, 0, 0.95f), 0.55f, 0.75f, "#B96A45", 14)
                    .Bar(At(0, 0, 0.85f), At(0, 0, 1.1f), 0.85f, "#CB7B52", 14)
                    .Bar(At(0, 0, 1.08f), At(0, 0, 1.13f), 0.7f, "#5B3E2C", 12);
                float w = Ease((t - 1.9f) / 2.0f);
                if (w > 0)
                {
                    g.Bar(At(0, 0, 1.1f), At(0, 0, 1.1f + 1.0f * w), 0.09f, "#5FAE5C", 7)
                        .Ball(At(-0.32f * w, 0, 1.25f + 0.55f * w), At(0.42f * w, 0.12f, 0.18f * w) + new Vector3(0.001f), "#6FC36A")
                        .Ball(At(0.32f * w, 0, 1.35f + 0.65f * w), At(0.42f * w, 0.12f, 0.18f * w) + new Vector3(0.001f), "#6FC36A");
                    float b = Spring((t - 3.9f) / 0.4f);
                    if (b > 0)
                    {
                        for (int i = 0; i < 6; i++)
                        {
                            var a = i * MathF.Tau / 6;
                            g.Ball(At(MathF.Cos(a) * 0.36f * b, -0.1f, 2.3f + Sin(a) * 0.36f * b), At(0.25f * b, 0.12f, 0.25f * b), "#FFD45E", 0.15f);
                        }
                        g.Ball(At(0, -0.25f, 2.3f), 0.22f * b + 0.001f, "#A8642F");
                    }
                }
                if (t > 1.7f && t < 4.15f)
                    for (int i = 0; i < 7; i++)
                    {
                        float u = (t * 1.5f + i / 7f) % 1;
                        g.Ball(At(-0.32f + (i % 3) * 0.32f, -0.15f, 2.75f - 1.6f * u * u - 0.1f * u), At(0.09f, 0.09f, 0.17f), "#7CC4F0", 0.5f);
                    }
                return new CaretakerProps(can.Part(), Ground: g.Part(Sized(s) * Moved(-5.0f * (1 - s), 0, 0)));
            }
        );
    }

    // His hand goes up with a small hop, and he waves four times.
    private static CaretakerSkit Wave()
    {
        var up = Rest with { ElbowL = At(-3.05f, -0.7f, 3.6f), Smile = 1.5f, Wide = 1.1f, Light = 1.8f, Turn = -4 };
        return new(2.9f, t =>
            t < 0.12f ? Rest with { Stretch = 0.93f, Open = 1.1f }
            : t < 2.45f
                ? up with
                {
                    HandL = At(-4.3f + Sin((t - 0.4f) * 13) * 0.7f, -1.4f, 5.4f - MathF.Abs(Sin((t - 0.4f) * 13)) * 0.25f),
                    Tilt = -6 + Sin((t - 0.4f) * 6.5f) * 4,
                    Up = t < 0.5f ? 0.45f * Sin((t - 0.12f) / 0.38f * MathF.PI) : 0,
                    Happy = t > 0.7f,
                }
            : Rest with { Smile = 1.3f }
        );
    }

    // A key, and then a sign.
    private static CaretakerSkit Sold()
    {
        return new(
            6,
            t =>
                t < 0.4f ? Rest
                : t < 2.3f
                    ? Rest with
                    {
                        HandL = At(-3.7f, -1.5f, 4.4f),
                        ElbowL = At(-2.95f, -0.7f, 2.9f),
                        Smile = 1.5f,
                        Look = new(-0.28f, 0.2f),
                        Turn = -10,
                        Tilt = Sin(t * 8) * 5,
                        Say = 0.3f,
                    }
                : t < 2.6f ? Rest with { HandL = At(-2.7f, -1.9f, 2.2f), ElbowL = At(-2.8f, -0.8f, 1.7f), Stretch = 0.88f, Open = 0.5f, Nod = 8 }
                : t < 5.2f
                    ? Rest with
                    {
                        HandL = At(-3.7f, -1.7f, 2.9f),
                        ElbowL = At(-2.9f, -0.7f, 2.2f),
                        Happy = true,
                        Smile = 1.6f,
                        Wide = 1.15f,
                        Up = MathF.Abs(Sin(t * 5)) * 0.35f,
                        Tilt = Sin(t * 5) * 8,
                        Light = 2.1f,
                    }
                : Rest with { Smile = 1.3f },
            t =>
            {
                if (t < 0.5f || t > 5.7f)
                    return null;
                var m = new PropMesh { Layer = CaretakerLayer.Base };
                if (t < 2.4f)
                {
                    float s = t < 2.2f ? Spring((t - 0.5f) / 0.3f) : 1 - Ease((t - 2.2f) / 0.2f);
                    m.Place = Lean(Sin(t * 13) * 13) * Sized(s);
                    m.Ring(At(0, -0.1f, 0.75f), 0.62f, 0.17f, "#F2BE55")
                        .Bar(At(0, -0.1f, 0.1f), At(0, -0.1f, -2.2f), 0.17f, "#F2BE55")
                        .Box(At(0.42f, -0.1f, -2.0f), At(0.75f, 0.26f, 0.24f), "#F2BE55")
                        .Box(At(0.36f, -0.1f, -1.45f), At(0.6f, 0.26f, 0.24f), "#F2BE55")
                        .Bar(At(0, -0.1f, 0.12f), At(0, -0.1f, -0.1f), 0.3f, "#D99A35");
                }
                else
                {
                    float s = t < 5.4f ? Spring((t - 2.5f) / 0.3f) : 1 - Ease((t - 5.4f) / 0.3f);
                    m.Place = Lean(Sin(t * 5) * 5) * Sized(s);
                    m.Bar(At(0, 0, -2.4f), At(0, 0, 1.0f), 0.14f, "#8A5A34");
                    m.Box(At(-0.35f, -0.1f, 1.75f), At(3.5f, 0.24f, 1.55f), "#D8483E").Box(At(-0.35f, -0.24f, 1.75f), At(3.2f, 0.06f, 1.27f), "#F8F0DC");
                    m.Layer = CaretakerLayer.Sorted;
                    Text(m, "SOLD", -0.35f, 1.75f, 0.62f, "#C23A32");
                }
                return new CaretakerProps(m.Part());
            }
        );
    }

    private static float Ease(float part)
    {
        part = Math.Clamp(part, 0, 1);
        return part * part * (3 - (2 * part));
    }

    private static float Sin(float x) => MathF.Sin(x);

    // Goes a little too far and comes back.
    private static float Spring(float part)
    {
        part = Math.Clamp(part, 0, 1);
        const float Back = 1.9f;
        return part <= 0 ? 0 : 1 + ((Back + 1) * MathF.Pow(part - 1, 3)) + (Back * MathF.Pow(part - 1, 2));
    }

    private static Vector3 At(float x, float y, float z) => new(x, y, z);

    private static Matrix4x4 Lean(float degrees) => Matrix4x4.CreateRotationY(degrees * MathF.PI / 180);

    private static Matrix4x4 Pitch(float degrees) => Matrix4x4.CreateRotationX(degrees * MathF.PI / 180);

    private static Matrix4x4 Turned(float degrees) => Matrix4x4.CreateRotationZ(degrees * MathF.PI / 180);

    private static Matrix4x4 Sized(float size) => Matrix4x4.CreateScale(Math.Max(0.001f, size));

    private static Matrix4x4 Moved(float x, float y, float z) => Matrix4x4.CreateTranslation(x, y, z);

    private static Vector2[] Star(float reach, float inner, int points = 5) =>
        [
            .. Enumerable
                .Range(0, 2 * points)
                .Select(i =>
                {
                    var (sin, cos) = MathF.SinCos((MathF.PI / 2) + (i * MathF.PI / points));
                    return new Vector2(cos, sin) * (i % 2 == 0 ? reach : inner);
                }),
        ];

    private static readonly Dictionary<char, string[]> Font = new()
    {
        ['S'] = ["111", "100", "111", "001", "111"],
        ['O'] = ["111", "101", "101", "101", "111"],
        ['L'] = ["100", "100", "100", "100", "111"],
        ['D'] = ["110", "101", "101", "101", "110"],
    };

    private static void Text(PropMesh m, string w, float x, float z, float size, string h)
    {
        float u = size / 3.6f;
        float wide = w.Length * 4 * u - u;
        for (int i = 0; i < w.Length; i++)
        for (int r = 0; r < 5; r++)
        for (int k = 0; k < 3; k++)
            if (Font[w[i]][r][k] == '1')
                m.Box(At(x - wide / 2 + (i * 4 + k + 0.5f) * u, -0.3f, z + (2 - r) * u * 1.15f), At(u * 1.02f, 0.05f, u * 1.17f), h);
    }
}
