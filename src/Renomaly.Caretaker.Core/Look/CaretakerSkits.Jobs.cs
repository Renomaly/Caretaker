using System.Numerics;

namespace Renomaly.Caretaker;

public static partial class CaretakerSkits
{
    private const string Wood = "#8A5A34",
        Dark = "#4A3A3A",
        Steel = "#C9D3DA",
        Gold = "#F2BE55",
        Iron = "#5C6870",
        Red = "#D8483E",
        Blue = "#3F7FC4",
        Green = "#5FAE5C",
        Cream = "#F8F0DC",
        Purple = "#8A63B8",
        Ice = "#8FD8F5",
        Fire = "#FF9A3D";

    private sealed record JobSkit(
        Func<float, CaretakerPose> Pose,
        Action<PropMesh, float> Hand,
        Action<PropMesh, float>? Ground = null,
        Action<PropMesh, float>? Head = null
    )
    {
        /// <summary>Gets the middle of what is on the ground, from where it grows.</summary>
        public float Side { get; init; } = -5;
    }

    private const float JobSeconds = 4.4f,
        PropFrom = 0.55f,
        PropUntil = 3.85f;

    private static CaretakerPose Turning => Rest with { HandL = At(-3, -1.2f, 2.6f), Up = 0.45f, Happy = true, Smile = 1.4f };

    /// <summary>Gets the act of a job that isn't in the game yet, by its name, or null.</summary>
    internal static CaretakerSkit? OfComing(string job) => Coming.TryGetValue(job, out var skit) ? Whole(skit) : null;

    // He twirls and comes out with his prop, does something with it, and puts it away.
    private static CaretakerSkit Whole(JobSkit job) =>
        new(
            JobSeconds,
            t =>
                t < 0.15f ? Rest
                : t < PropFrom ? Turning
                : t < PropUntil ? job.Pose(t)
                : Rest with { Smile = 1.3f },
            t =>
            {
                var size =
                    t < PropFrom ? 0
                    : t < PropUntil ? Spring((t - PropFrom) / 0.28f)
                    : 1 - Ease((t - PropUntil) / 0.22f);
                if (size < 0.02f)
                {
                    return null;
                }
                var head = Grown(job.Head, new Vector3(0, 0, 4.6f));
                PropMesh hand = new() { Place = Sized(size) * Moved(0, -0.25f, 0) };
                job.Hand(hand, t);
                CaretakerPart? Grown(Action<PropMesh, float>? builds, Vector3 from)
                {
                    if (builds is null)
                    {
                        return null;
                    }
                    PropMesh mesh = new();
                    builds(mesh, t);
                    return mesh.Part(Matrix4x4.CreateScale(size, from));
                }
                return new CaretakerProps(hand.Part(), head, Grown(job.Ground, new Vector3(job.Side, 0, 0))) { Taller = CaretakerOutfit.Over(head) };
            }
        );

    private static CaretakerPose Out => Rest with { HandL = At(-3.7f, -1.5f, 3.5f), ElbowL = At(-2.95f, -0.7f, 2.4f), Smile = 1.4f, Look = new(-0.08f, 0) };

    private static CaretakerPose Front =>
        Rest with
        {
            HandL = At(-2.9f, -2.4f, 2.9f),
            ElbowL = At(-2.95f, -1.2f, 1.9f),
            Smile = 1.3f,
            Look = new(-0.18f, -0.14f),
            Turn = -8,
            Nod = 4,
        };

    private static CaretakerPose Proud(float t) => Out with { Happy = true, Smile = 1.6f, Tilt = -5, Up = 0.25f * MathF.Abs(Sin(t * 5)), Light = 1.8f };

    // How much of a stroke is over, 0 to 1.
    private static float Beat(float t, float len) => t / len % 1;

    // The tool goes up, then drops fast.
    private static float Swing(float t, float len)
    {
        var u = Beat(t, len);
        return u < 0.5f ? Ease(u / 0.5f)
            : u < 0.62f ? 1 - (u - 0.5f) / 0.12f
            : 0;
    }

    private static void Spark(PropMesh m, Vector3 at, float size, string h)
    {
        m.Layer = CaretakerLayer.Top;
        m.Plate([.. Star(size, size * 0.28f, 4).Select(q => q + new Vector2(at.X, at.Z))], at.Y, 0.04f, h, null, 1);
    }

    private static void Sparks(PropMesh m, Vector3 at, float u, string h, int n = 5)
    {
        if (u <= 0 || u >= 1)
            return;
        for (int i = 0; i < n; i++)
        {
            var a = 0.35f + i * (MathF.PI - 0.7f) / (n - 1);
            Spark(m, at + At(MathF.Cos(a) * (0.4f + 1.3f * u), -0.3f, Sin(a) * (0.4f + 1.3f * u)), 0.34f * (1 - u) + 0.02f, h);
        }
    }

    private static Vector2[] Outline(params float[] q) => [.. Enumerable.Range(0, q.Length / 2).Select(i => new Vector2(q[i * 2], q[i * 2 + 1]))];

    private static void Book(PropMesh m, string h)
    {
        m.Layer = CaretakerLayer.Base;
        m.Within(Pitch(-25), () =>
        {
            m.Box(At(0, 0.1f, 0.9f), At(2.5f, 0.18f, 1.75f), h);
            m.Layer = CaretakerLayer.Sorted;
            m.Box(At(-0.58f, -0.08f, 0.9f), At(1.1f, 0.2f, 1.5f), Cream).Box(At(0.58f, -0.08f, 0.9f), At(1.1f, 0.2f, 1.5f), Cream);
            m.Layer = CaretakerLayer.Top;
            for (int i = 0; i < 4; i++)
            {
                m.Box(At(-0.58f, -0.2f, 1.35f - i * 0.28f), At(0.75f, 0.03f, 0.07f), "#A9987C")
                    .Box(At(0.58f, -0.2f, 1.35f - i * 0.28f), At(0.75f, 0.03f, 0.07f), "#A9987C");
            }
        });
    }

    private static void Beast(PropMesh m, float t, string fur, string light, string eye, bool gem)
    {
        float hop = MathF.Abs(Sin(t * 6)) * 0.35f;
        m.Within(Moved(-4.8f, -1.2f, hop), () =>
        {
            m.Layer = CaretakerLayer.Base;
            m.Path(fur, 0.2f, At(0.75f, 0.2f, 0.7f), At(1.2f, 0.2f, 1.2f + 0.2f * Sin(t * 12)), At(1.15f, 0.2f, 1.75f + 0.2f * Sin(t * 12)))
                .Ball(At(1.15f, 0.2f, 1.9f + 0.2f * Sin(t * 12)), 0.36f, light);
            m.Ball(At(0.2f, 0, 0.7f), At(0.85f, 0.55f, 0.6f), fur);
            m.Bar(At(-0.25f, -0.2f, 0), At(-0.25f, -0.2f, 0.5f), 0.18f, fur).Bar(At(0.55f, -0.2f, 0), At(0.55f, -0.2f, 0.5f), 0.18f, fur);
            float e = gem ? 1.15f : 0.62f;
            m.Bar(At(-0.75f, 0.05f, 1.95f), At(-1.0f, 0.1f, 1.95f + e), 0.24f, 0.05f, fur).Bar(At(-0.1f, 0.05f, 1.95f), At(0.15f, 0.1f, 1.95f + e), 0.24f, 0.05f, fur);
            m.Layer = CaretakerLayer.Sorted;
            m.Ball(At(-0.42f, -0.2f, 1.5f), At(0.78f, 0.6f, 0.66f), fur);
            m.Layer = CaretakerLayer.FrontTrim;
            m.Ball(At(-0.5f, -0.72f, 1.3f), At(0.32f, 0.2f, 0.22f), light);
            m.Layer = CaretakerLayer.Top;
            m.Ball(At(-0.75f, -0.85f, 1.62f), At(0.11f, 0.06f, 0.16f), eye)
                .Ball(At(-0.2f, -0.85f, 1.62f), At(0.11f, 0.06f, 0.16f), eye)
                .Ball(At(-0.5f, -0.95f, 1.4f), At(0.1f, 0.06f, 0.07f), "#2B2430");
            if (gem)
                m.Ball(At(-0.48f, -0.8f, 1.95f), At(0.17f, 0.1f, 0.2f), "#E8394A", 0.4f);
        });
    }

    private static void Log(PropMesh m, string top = "#D9B98A")
    {
        m.Layer = CaretakerLayer.Base;
        m.Bar(At(-4.7f, -1.3f, 0), At(-4.7f, -1.3f, 1.0f), 1.05f, Wood, 16);
        m.Layer = CaretakerLayer.Sorted;
        m.Bar(At(-4.7f, -1.3f, 0.98f), At(-4.7f, -1.3f, 1.04f), 0.88f, top, 16);
    }

    // He works with a tool on what stands on his right, and then he is proud of it.

    private static Func<float, CaretakerPose> Chop(float len) =>
        t =>
        {
            if (t > 2.75f)
                return Proud(t);
            var s = Swing(t, len);
            return Front with
            {
                HandL = At(-3.15f, -2.0f, 2.7f + 1.8f * s),
                ElbowL = At(-3f, -1, 2.0f + 0.9f * s),
                Nod = 8 - 9 * s,
                Stretch = 0.95f + 0.08f * s,
                Look = new(-0.28f, -0.25f + 0.2f * s),
                Turn = -14,
                Happy = false,
                Smile = 1.1f,
            };
        };

    private static float Tip(float t, float len) => t > 2.75f ? 8 : -72 + 80 * Swing(t, len);

    private static JobSkit Tool(Action<PropMesh> head, Action<PropMesh> ground, Vector3 hit, string spark, float len = 0.92f) =>
        new(
            Chop(len),
            (m, t) => m.Within(Lean(Tip(t, len)), () => head(m)),
            (m, t) =>
            {
                ground(m);
                var u = Beat(t, len);
                if (t < 2.75f)
                    Sparks(m, hit, (u - 0.6f) / 0.38f, spark);
            }
        );

    private static JobSkit Weapon(Action<PropMesh, float> b, string glint, float from = -65, float to = 35) =>
        new(
            t =>
            {
                if (t > 2.2f)
                    return Proud(t) with { Up = 0, Happy = t > 2.9f };
                var u = Ease((t - 0.75f) / 0.22f) - Ease((t - 1.4f) / 0.22f);
                return Out with
                {
                    HandL = At(-3.9f + 0.9f * u, -1.9f, 4.4f - 1.7f * u),
                    Turn = -12 + 16 * u,
                    Tilt = -5 + 9 * u,
                    Open = 0.8f,
                    Smile = 0.5f,
                    Stretch = 1.03f - 0.06f * u,
                    Light = 1.4f,
                };
            },
            (m, t) =>
            {
                var u = Ease((t - 0.75f) / 0.16f) - Ease((t - 1.4f) / 0.16f);
                var a = t > 2.2f ? -14 : to + (from - to) * u;
                m.Within(Lean(a), () => b(m, t));
                if (t > 2.3f && t < 3.1f)
                    m.Within(Lean(-14), () => Spark(m, At(0, -0.6f, 2.3f + (t - 2.3f) * 1.5f), 0.6f * Sin((t - 2.3f) / 0.8f * MathF.PI) + 0.01f, glint));
            }
        );

    private static JobSkit Staff(Action<PropMesh, float> b, Func<float, CaretakerPose>? pose = null) =>
        new(
            pose
                ?? (
                    t =>
                        t < 1f ? Out with { Smile = 0.8f }
                        : t < 2.6f
                            ? Out with
                            {
                                HandL = At(-3.7f, -1.5f, 4.3f),
                                ElbowL = At(-2.95f, -0.7f, 2.9f),
                                Look = new(-0.25f, 0.25f),
                                Tilt = -6,
                                Light = 2.2f,
                                Say = 0.3f,
                            }
                        : Proud(t)
                ),
            (m, t) => m.Within(Lean(-6 + Sin(t * 3) * 5), () => b(m, t))
        );

    private static readonly Dictionary<int, JobSkit> Jobs = new()
    {
        // Carpenter
        [8] = new(
            t => t > 2.75f ? Proud(t) : Front with { HandL = At(-3.0f + Sin(t * 13) * 0.55f, -2.3f, 2.5f + Sin(t * 13) * 0.12f), Tilt = Sin(t * 13) * 3 },
            (m, t) => m.Within(Lean(t > 2.75f ? -20 : 0), () =>
                {
                    m.Layer = CaretakerLayer.Base;
                    var teeth = new List<Vector2> { new(-0.35f, 0.55f), new(-3.2f, 0.3f), new(-3.2f, -0.12f) };
                    for (int i = 0; i < 9; i++)
                    {
                        teeth.Add(new(-3.1f + i * 0.31f, -0.38f));
                        teeth.Add(new(-2.9f + i * 0.31f, -0.16f));
                    }
                    teeth.Add(new(-0.35f, -0.4f));
                    m.Plate([.. teeth], 0, 0.12f, Steel);
                    m.Layer = CaretakerLayer.Sorted;
                    m.Ring(At(0.05f, 0, 0.05f), 0.48f, 0.17f, Wood);
                }),
            (m, t) =>
            {
                Log(m);
                if (t < 2.75f)
                    for (int i = 0; i < 5; i++)
                    {
                        float u = (t * 2 + i * 0.2f) % 1;
                        m.Layer = CaretakerLayer.Top;
                        m.Ball(At(-4.7f + (i - 2) * 0.35f * (0.4f + u), -2.4f, 1.4f + 0.7f * Sin(u * MathF.PI) - u * 0.8f), 0.09f, "#E8C98F", 0.3f);
                    }
            }
        ),
        // Blacksmith
        [9] = Tool(
            m =>
            {
                m.Layer = CaretakerLayer.Base;
                m.Bar(At(0, 0, -0.5f), At(0, 0, 2.1f), 0.15f, Wood);
                m.Layer = CaretakerLayer.Sorted;
                m.Box(At(0, 0, 2.1f), At(1.75f, 0.8f, 0.8f), Iron).Box(At(-0.92f, 0, 2.1f), At(0.16f, 0.9f, 0.92f), Steel);
            },
            m =>
            {
                m.Layer = CaretakerLayer.Base;
                m.Box(At(-5f, -1.2f, 0.22f), At(1.9f, 1.1f, 0.44f), Iron)
                    .Box(At(-5f, -1.2f, 0.65f), At(1.0f, 0.8f, 0.5f), Iron)
                    .Bar(At(-5.7f, -1.2f, 1.15f), At(-6.7f, -1.2f, 1.25f), 0.32f, 0.08f, Iron);
                m.Layer = CaretakerLayer.Sorted;
                m.Box(At(-5f, -1.2f, 1.15f), At(2.0f, 1.1f, 0.55f), "#77848C").Box(At(-5.1f, -1.3f, 1.48f), At(1.1f, 0.3f, 0.14f), "#FF7A3A", 0.8f);
            },
            At(-5.3f, -1.9f, 1.7f),
            "#FFD27A"
        ),
        // Armorer
        [10] = new(
            t => t < 2.6f ? Front with { HandL = At(-3.2f + Sin(t * 12) * 0.12f, -2.2f, 2.9f), Open = 0.7f, Tilt = -6 } : Proud(t),
            (m, t) => m.Within(Turned(-12) * Lean(t > 2.6f ? Sin(t * 5) * 5 : 0) * Moved(-0.3f, -0.2f, -0.1f), () =>
                {
                    m.Layer = CaretakerLayer.Base;
                    m.Path(Red, 0.3f, At(0, 0.3f, 2.05f), At(0.35f, 0.4f, 2.7f), At(0.95f, 0.5f, 2.75f), At(1.35f, 0.5f, 2.2f));
                    m.Bar(At(0, 0, 0), At(0, 0, 1.0f), 1.0f, 1.05f, Steel, 18);
                    m.Layer = CaretakerLayer.Sorted;
                    m.Ball(At(0, 0, 1.0f), At(1.05f, 1.05f, 1.1f), Steel, 0, 18, 10);
                    m.Layer = CaretakerLayer.FrontTrim;
                    m.Box(At(0, -1.02f, 1.0f), At(1.35f, 0.18f, 0.26f), "#262B33");
                    m.Layer = CaretakerLayer.Top;
                    m.Box(At(0, -1.12f, 0.75f), At(0.18f, 0.14f, 1.4f), Gold);
                    if (t > 2.6f)
                        Spark(m, At(-0.5f, -1.3f, 1.7f), 0.55f * MathF.Abs(Sin(t * 4)) + 0.01f, "#FFFFFF");
                })
        ),
        // Goldsmith
        [11] = new(
            t => t < 2.6f ? Front with { HandL = At(-3.1f, -2.2f, 3.2f), Open = 0.65f, Nod = 2, Tilt = -9, Look = new(-0.28f, 0) } : Proud(t),
            (m, t) => m.Within(Lean(Sin(t * 3) * 8), () =>
                {
                    m.Layer = CaretakerLayer.Base;
                    m.Ring(At(0, 0, 0.8f), 0.72f, 0.18f, Gold, 0, MathF.Tau, 26);
                    m.Layer = CaretakerLayer.Sorted;
                    m.Bar(At(0, 0, 1.5f), At(0, 0, 1.72f), 0.3f, 0.45f, Gold, 8);
                    m.Bar(At(0, 0, 1.65f), At(0, 0, 2.1f), 0.28f, 0.66f, "#58C7E8", 7, 0.25f).Bar(At(0, 0, 2.1f), At(0, 0, 2.42f), 0.66f, 0.36f, "#A9ECFA", 7, 0.35f);
                    for (int i = 0; i < 3; i++)
                    {
                        float u = (t * 0.9f + i / 3f) % 1;
                        Spark(m, At(-1.0f + i * 0.9f, -0.8f, 2.1f + 0.5f * ((i + 1) % 2)), 0.5f * Sin(u * MathF.PI) + 0.01f, "#FFFFFF");
                    }
                })
        ),
        // Leatherworker
        [12] = new(
            t => t > 2.75f ? Proud(t) : Front with { HandL = At(-3.2f + Sin(t * 8) * 0.35f, -2.2f, 2.7f), Tilt = Sin(t * 8) * 4 },
            (m, t) => m.Within(Lean(t > 2.75f ? 160 : Sin(t * 8) * 26), () =>
                {
                    m.Layer = CaretakerLayer.Base;
                    m.Bar(At(0, 0, -0.3f), At(0, 0, 0.75f), 0.24f, Wood).Ball(At(0, 0, 0.8f), 0.3f, Gold);
                    m.Bar(At(0, 0, -0.55f), At(0, 0, -0.2f), 0.14f, Gold);
                    m.Plate(
                        [
                            .. Enumerable
                                .Range(0, 15)
                                .Select(i =>
                                {
                                    var a = MathF.PI + i * MathF.PI / 14;
                                    return new Vector2(1.35f * MathF.Cos(a), -0.45f + 1.05f * MathF.Sin(a));
                                }),
                            new(0.5f, -0.55f),
                            new(-0.5f, -0.55f),
                        ],
                        0,
                        0.14f,
                        Steel
                    );
                }),
            (m, t) =>
            {
                m.Layer = CaretakerLayer.Base;
                m.Plate(
                    Outline(-6.5f, 0.75f, -5.9f, 0.15f, -5.2f, 0.35f, -4.4f, 0.1f, -3.6f, 0.45f, -3.4f, 1.0f, -4.0f, 1.05f, -4.8f, 1.25f, -5.8f, 1.1f),
                    -1.0f,
                    0.25f,
                    "#B97A48",
                    "#8D5932"
                );
                m.Box(At(-4.9f, -0.9f, 0.15f), At(3.2f, 1.1f, 0.3f), Wood);
            }
        ),
        // Weaver
        [13] = new(
            t => t > 2.75f ? Proud(t) : Front with { HandL = At(-3.1f + Sin(t * 5) * 0.6f, -2.3f, 3.0f + MathF.Cos(t * 5) * 0.7f), Turn = -10, Tilt = Sin(t * 5) * 4 },
            (m, t) => m.Within(Lean(t > 2.75f ? -15 : Sin(t * 5) * 20 - 15), () =>
                {
                    m.Layer = CaretakerLayer.Base;
                    m.Path(
                        "#E46A8C",
                        0.075f,
                        [
                            .. Enumerable
                                .Range(0, 22)
                                .Select(i =>
                                    At(0.05f + i * 0.02f * Sin(t * 5), 0.1f, -0.3f) + At(-0.62f * Sin(i * 0.5f + t * 5) * (i / 21f) - i * 0.05f, 0.0f, -i * 0.125f)
                                ),
                        ]
                    );
                    m.Bar(At(0, -0.1f, -0.9f), At(0, -0.1f, 2.5f), 0.15f, 0.02f, Steel, 8);
                    m.Layer = CaretakerLayer.Sorted;
                    m.Ring(At(0, -0.1f, -0.55f), 0.26f, 0.09f, Steel);
                }),
            (m, t) =>
            {
                m.Layer = CaretakerLayer.Base;
                m.Bar(At(-5.2f, -1.2f, 0), At(-5.2f, -1.2f, 0.22f), 0.85f, Wood, 16).Bar(At(-5.2f, -1.2f, 0.22f), At(-5.2f, -1.2f, 1.3f), 0.62f, "#E46A8C", 16);
                m.Layer = CaretakerLayer.Sorted;
                m.Bar(At(-5.2f, -1.2f, 1.3f), At(-5.2f, -1.2f, 1.52f), 0.85f, Wood, 16);
            }
        ),
        // Alchemist
        [14] = new(
            t =>
                t < 2.5f ? Front with { HandL = At(-3.3f + Sin(t * 9) * 0.25f, -2.1f, 3.0f), Open = 0.9f, Tilt = Sin(t * 9) * 4, Smile = 0.6f }
                : t < 2.85f ? Out with { Open = 1.15f, Say = 0.6f, Smile = 0, Stretch = 1.05f }
                : Proud(t),
            (m, t) => m.Within(Lean(t < 2.5f ? Sin(t * 9) * 16 : 0) * Moved(0, 0, -0.1f), () =>
                {
                    var c = t < 2.5f ? "#62C46B" : "#C77BE0";
                    m.Layer = CaretakerLayer.Base;
                    m.Ball(At(0, 0, 0.3f), At(1.12f, 0.9f, 1.05f), c, 0.35f, 16);
                    m.Layer = CaretakerLayer.Sorted;
                    m.Bar(At(0, 0, 1.2f), At(0, 0, 2.1f), 0.34f, 0.3f, "#CFE9E6", 12).Bar(At(0, 0, 2.05f), At(0, 0, 2.22f), 0.45f, "#E3F5F2", 12);
                    m.Layer = CaretakerLayer.Top;
                    m.Ball(At(-0.45f, -0.85f, 0.65f), At(0.2f, 0.05f, 0.3f), "#F2FFF6", 0.6f);
                    for (int i = 0; i < 5; i++)
                    {
                        float u = (t * 1.1f + i * 0.2f) % 1;
                        m.Ball(At(Sin(i * 2.4f + u * 4) * 0.4f, -0.2f, 2.3f + u * 1.6f), (t > 2.5f ? 0.36f : 0.24f) * Sin(u * MathF.PI) + 0.001f, c, 0.5f);
                    }
                })
        ),
        // Culinarian
        [15] = new(
            t =>
                t > 2.75f ? Proud(t) : Front with { HandL = At(-3.0f, -2.2f, 2.5f + 0.75f * Swing(t, 0.95f)), Look = new(-0.28f, 0.25f * Swing(t, 0.95f)), Smile = 1.4f },
            (m, t) => m.Within(Lean(t > 2.75f ? 0 : 8 - 14 * Swing(t, 0.95f)), () =>
                {
                    m.Layer = CaretakerLayer.Base;
                    m.Bar(At(0.3f, 0, 0), At(-1.0f, 0, 0.05f), 0.16f, Wood);
                    m.Bar(At(-2.1f, 0, -0.12f), At(-2.1f, 0, 0.28f), 1.0f, 1.25f, Iron, 20);
                    m.Layer = CaretakerLayer.Sorted;
                    m.Bar(At(-2.1f, 0, 0.26f), At(-2.1f, 0, 0.3f), 1.1f, "#39424A", 20);
                    float u = t > 2.75f ? 0 : Math.Clamp((Beat(t, 0.95f) - 0.38f) / 0.6f, 0, 1);
                    float up = 4 * u * (1 - u) * 2.4f;
                    m.Within(Pitch(18) * Lean(u * 360) * Moved(-2.1f, -0.1f, 0.42f + up), () =>
                    {
                        m.Layer = CaretakerLayer.Top;
                        m.Ball(At(0, 0, 0), At(0.85f, 0.7f, 0.12f), "#FFFDF5", 0.2f, 16).Ball(At(0, -0.1f, 0.12f), At(0.36f, 0.32f, 0.22f), "#FFC23C", 0.3f);
                    });
                })
        ),
        // Miner
        [16] = Tool(
            m =>
            {
                m.Layer = CaretakerLayer.Base;
                m.Bar(At(0, 0, -0.7f), At(0, 0, 2.4f), 0.15f, Wood);
                m.Layer = CaretakerLayer.Sorted;
                m.Plate(Outline(-1.7f, 1.75f, -0.9f, 2.35f, 0, 2.55f, 0.9f, 2.35f, 1.7f, 1.75f, 1.0f, 2.05f, 0, 2.15f, -1.0f, 2.05f), 0, 0.3f, Steel);
                m.Box(At(0, 0, 2.35f), At(0.45f, 0.45f, 0.5f), Iron);
            },
            m =>
            {
                m.Layer = CaretakerLayer.Base;
                m.Ball(At(-5f, -1.2f, 0.6f), At(1.25f, 0.8f, 0.95f), "#8B8F94", 0, 9, 5).Ball(At(-3.9f, -1.4f, 0.3f), At(0.55f, 0.5f, 0.45f), "#7A7E84", 0, 7, 4);
                m.Layer = CaretakerLayer.Sorted;
                m.Bar(At(-5.3f, -1.8f, 1.0f), At(-5.55f, -1.9f, 1.85f), 0.26f, 0.02f, "#6FE0D0", 5, 0.5f)
                    .Bar(At(-4.8f, -1.9f, 1.0f), At(-4.65f, -1.95f, 1.6f), 0.2f, 0.02f, "#6FE0D0", 5, 0.5f);
            },
            At(-5.1f, -2f, 1.7f),
            "#DFFBF6"
        ),
        // Botanist
        [17] = Tool(
            m =>
            {
                m.Layer = CaretakerLayer.Base;
                m.Bar(At(0, 0, -0.6f), At(0, 0, 2.2f), 0.15f, Wood);
                m.Layer = CaretakerLayer.Sorted;
                m.Plate(Outline(0.15f, 2.3f, -0.4f, 2.3f, -1.25f, 2.65f, -1.4f, 1.9f, -1.2f, 1.15f, -0.4f, 1.6f, 0.15f, 1.6f), 0, 0.3f, Steel);
            },
            m =>
            {
                Log(m);
                m.Layer = CaretakerLayer.Base;
                m.Bar(At(-3.9f, -1.9f, 0.2f), At(-3.5f, -2f, 0.7f), 0.1f, Wood).Ball(At(-3.4f, -2f, 0.85f), At(0.4f, 0.15f, 0.22f), Green);
            },
            At(-4.8f, -2f, 1.3f),
            "#9BE08A"
        ),
        // Fisher
        [18] = new(
            t =>
                t < 1.7f ? Out with { HandL = At(-3.3f, -1.8f, 3.0f), Look = new(-0.28f, -0.2f), Turn = -10, Smile = 0.4f, Open = 0.75f, Nod = 3 + Sin(t * 3) * 2 }
                : t < 2.3f ? Out with { HandL = At(-3.1f, -1.8f, 4.2f), Open = 1.15f, Say = 0.5f, Wide = 0.6f, Tilt = 9, Stretch = 1.05f }
                : Proud(t),
            (m, t) =>
            {
                float a = t < 1.7f ? -62 + Sin(t * 4) * 2 : -62 + 50 * Spring((t - 1.7f) / 0.3f);
                m.Layer = CaretakerLayer.Base;
                m.Within(Lean(a), () =>
                {
                    m.Bar(At(0, 0, -0.8f), At(0, 0, 0.3f), 0.18f, "#C9925A").Bar(At(0, 0, 0.3f), At(0, 0, 3.3f), 0.11f, 0.05f, Wood);
                    m.Layer = CaretakerLayer.Sorted;
                    m.Bar(At(0.25f, -0.3f, 0.35f), At(0.25f, 0.1f, 0.35f), 0.3f, Steel, 12);
                });
                var tip = Vector3.Transform(At(0, 0, 3.3f), Lean(a));
                float drop = t < 1.7f ? -2.6f : tip.Z - 1.5f;
                var end = At(tip.X - (t < 1.7f ? 0 : 0.15f * Sin(t * 8)), 0, drop);
                m.Layer = CaretakerLayer.Sorted;
                m.Bar(tip, end, 0.03f, Cream, 5, 0.4f);
                if (t < 1.7f)
                    m.Ball(end + At(0, 0, 0.1f + 0.08f * Sin(t * 7)), 0.22f, Red);
                else
                    m.Within(Lean(Sin(t * 14) * 14) * Moved(end.X, 0, end.Z), () =>
                    {
                        m.Ball(At(0, 0, -0.75f), At(0.42f, 0.28f, 0.8f), "#5FB4E0", 0.1f, 12, 8);
                        m.Plate(Outline(0, -1.35f, -0.5f, -2.0f, 0, -1.8f, 0.5f, -2.0f), 0, 0.14f, "#3F8FC4");
                        m.Layer = CaretakerLayer.Top;
                        m.Ball(At(-0.15f, -0.3f, -0.35f), 0.09f, "#1F2A36");
                    });
            },
            (m, t) =>
            {
                m.Layer = CaretakerLayer.Base;
                m.Ball(At(-6.0f, -1.2f, 0.02f), At(1.35f, 0.6f, 0.14f), "#4E9FD0", 0.2f, 18);
                m.Layer = CaretakerLayer.Sorted;
                if (t > 1.65f && t < 2.3f)
                    Sparks(m, At(-6f, -1.2f, 0.2f), (t - 1.65f) / 0.65f, "#BDE9FF");
            }
        ),
        // Paladin
        [19] = new(
            t =>
                t < 0.95f ? Front
                : t < 2.2f
                    ? Front with
                    {
                        HandL = At(-2.7f, -3.0f, 3.1f + 0.1f * Sin(t * 9)),
                        Open = 0.6f,
                        Smile = 0.2f,
                        Stretch = 0.95f,
                        Aside = 0.12f * Sin(t * 22) * (t % 0.6f < 0.2f ? 1 : 0),
                    }
                : Proud(t),
            (m, t) => m.Within(Moved(-0.35f, -0.3f, -0.1f), () =>
                {
                    Shield(m, Gold, "#F2F4F7", Blue);
                    m.Layer = CaretakerLayer.Top;
                    m.Box(At(0, -0.35f, 0.25f), At(0.22f, 0.08f, 1.7f), Gold).Box(At(0, -0.35f, 0.55f), At(1.2f, 0.08f, 0.22f), Gold);
                    if (t > 1 && t < 2.2f)
                        Sparks(m, At(-0.6f, -0.4f, 0.4f), (t % 0.6f) / 0.5f, "#FFF1B0");
                })
        ),
        // Monk
        [20] = new(
            t =>
            {
                if (t > 2.5f)
                    return Proud(t);
                var u = t % 0.36f < 0.15f;
                return Front with
                {
                    HandL = u ? At(-4.6f, -2.4f, 3.5f) : At(-2.8f, -2.0f, 2.9f),
                    Open = 0.7f,
                    Smile = 0.4f,
                    Turn = u ? -14 : 0,
                    Tilt = u ? -6 : 4,
                    Spin = u ? -26 : -2,
                };
            },
            (m, t) =>
            {
                m.Layer = CaretakerLayer.Base;
                m.Bar(At(0.55f, 0, -0.35f), At(0.15f, 0, 0), 0.55f, 0.6f, Gold, 12);
                m.Layer = CaretakerLayer.Sorted;
                m.Ball(At(-0.2f, -0.1f, 0.1f), At(0.85f, 0.75f, 0.75f), Red, 0, 14, 9);
                m.Layer = CaretakerLayer.Top;
                for (int i = 0; i < 3; i++)
                    m.Ball(At(-0.75f + i * 0.33f, -0.68f, 0.3f - 0.05f * i), 0.17f, Gold);
                if (t < 2.5f)
                    Spark(m, At(-1.35f, -0.8f, 0.3f), 0.65f * Math.Max(0, Sin(t % 0.36f / 0.2f * MathF.PI)) + 0.01f, "#FFE59A");
            }
        ),
        // Warrior
        [21] = Weapon(
            (m, t) =>
            {
                m.Layer = CaretakerLayer.Base;
                m.Bar(At(0, 0, -1.6f), At(0, 0, 2.7f), 0.15f, Dark);
                m.Layer = CaretakerLayer.Sorted;
                foreach (var s in new[] { -1, 1 })
                    m.Plate(
                        Outline(0.1f * s, 2.4f, 0.6f * s, 2.3f, 1.3f * s, 2.9f, 1.65f * s, 1.9f, 1.3f * s, 0.9f, 0.6f * s, 1.5f, 0.1f * s, 1.4f),
                        0,
                        0.24f,
                        Steel,
                        "#E9F1F5"
                    );
                m.Bar(At(0, 0, 1.3f), At(0, 0, 2.5f), 0.26f, Red).Bar(At(0, 0, 2.6f), At(0, 0, 3.2f), 0.2f, 0.02f, Gold);
            },
            "#FFFFFF",
            -75,
            20
        ),
        // Dragoon
        [22] = new(
            t =>
                t < 0.95f ? Out with { Stretch = 0.86f, Nod = 7 }
                : t < 1.75f ? Out with { Up = 2.3f, HandL = At(-3.7f, -1.6f, 4.8f), Stretch = 1.09f, Say = 0.5f, Open = 1.1f }
                : t < 2.1f ? Out with { Stretch = 0.84f, Nod = 9, Open = 0.4f }
                : Proud(t),
            (m, t) => m.Within(Lean(t < 1.75f && t > 0.95f ? -150 : -10), () =>
                {
                    m.Layer = CaretakerLayer.Base;
                    m.Bar(At(0, 0, -2.6f), At(0, 0, 2.0f), 0.13f, "#5B3F8C");
                    m.Layer = CaretakerLayer.Sorted;
                    m.Plate(Outline(0, 3.7f, 0.42f, 2.5f, 0.95f, 2.1f, 0.3f, 2.0f, -0.3f, 2.0f, -0.95f, 2.1f, -0.42f, 2.5f), 0, 0.18f, Steel);
                    m.Ball(At(0, -0.05f, 2.0f), 0.26f, Red);
                }),
            (m, t) =>
            {
                if (t > 1.75f && t < 2.4f)
                    for (int i = 0; i < 6; i++)
                    {
                        float u = (t - 1.75f) / 0.65f;
                        m.Layer = CaretakerLayer.Base;
                        m.Ball(At((i - 2.5f) * (1 + u * 1.0f), -2.6f, 0.2f + (i * 7 % 3) * 0.18f), (0.3f + (i * 5 % 3) * 0.16f) * (1 - u) + 0.001f, "#D9D2C4", 0.2f);
                    }
            }
        ),
        // Bard
        [23] = new(
            t =>
                Out with
                {
                    HandL = At(-3.4f, -2.0f, 2.9f + 0.12f * Sin(t * 8)),
                    Happy = true,
                    Smile = 1.5f,
                    Say = 0.35f + 0.3f * Sin(t * 8),
                    Tilt = Sin(t * 4) * 9,
                    Aside = Sin(t * 4) * 0.3f,
                    Light = 1.6f,
                },
            (m, t) => m.Within(Lean(Sin(t * 4) * 8) * Moved(-0.2f, 0, 0), () =>
                {
                    m.Layer = CaretakerLayer.Base;
                    m.Box(At(0, 0, -0.35f), At(1.7f, 0.5f, 0.5f), "#A8683A")
                        .Path(Gold, 0.17f, At(-0.75f, 0, -0.2f), At(-1.05f, 0, 0.7f), At(-0.8f, 0, 1.5f), At(-1.05f, 0, 2.1f))
                        .Path(Gold, 0.17f, At(0.75f, 0, -0.2f), At(1.05f, 0, 0.7f), At(0.8f, 0, 1.5f), At(1.05f, 0, 2.1f))
                        .Bar(At(-1.05f, 0, 1.65f), At(1.05f, 0, 1.65f), 0.13f, Gold);
                    m.Layer = CaretakerLayer.Sorted;
                    for (int i = 0; i < 5; i++)
                        m.Bar(At(-0.5f + i * 0.25f, -0.05f, -0.1f), At(-0.5f + i * 0.25f, -0.05f, 1.6f), 0.03f, Cream, 5, 0.4f);
                    m.Layer = CaretakerLayer.Top;
                    for (int i = 0; i < 3; i++)
                    {
                        float u = (t * 0.6f + i / 3f) % 1,
                            s = Sin(u * MathF.PI) * 0.9f + 0.01f;
                        var at = At(-1.1f - i * 0.55f + 0.25f * Sin(u * 7), -0.5f, 1.7f + u * 2.2f);
                        m.Within(Sized(s) * Moved(at.X, at.Y, at.Z), () =>
                        {
                            m.Ball(At(0, 0, 0), At(0.24f, 0.1f, 0.18f), "#BFF5DF", 0.9f)
                                .Bar(At(0.2f, 0, 0), At(0.2f, 0, 0.8f), 0.05f, "#BFF5DF", 5, 0.9f)
                                .Bar(At(0.2f, 0, 0.8f), At(0.5f, 0, 0.6f), 0.07f, "#BFF5DF", 5, 0.9f);
                        });
                    }
                })
        ),
        // White Mage
        [24] = Staff(
            (m, t) =>
            {
                m.Layer = CaretakerLayer.Base;
                m.Bar(At(0, 0, -2.6f), At(0, 0, 1.5f), 0.13f, "#E9E2D0");
                m.Ring(At(0, 0, 2.1f), 0.68f, 0.12f, Gold);
                m.Layer = CaretakerLayer.Sorted;
                float g = t > 1 && t < 2.6f ? 1 : 0.35f;
                m.Ball(At(0, -0.05f, 2.1f), 0.42f, "#FFFFFF", g);
                for (int i = 0; i < 4; i++)
                {
                    var a = i * MathF.PI / 2 + 0.8f;
                    m.Ball(At(0.8f * MathF.Cos(a), 0, 2.1f + 0.8f * Sin(a)), At(0.26f, 0.14f, 0.26f), "#F6A9BE");
                }
                if (t > 1 && t < 2.8f)
                {
                    Sparks(m, At(0, -0.3f, 2.1f), (t - 1) % 0.6f / 0.6f, "#FFFFFF", 7);
                }
            }
        ),
        // Black Mage
        [25] = Staff(
            (m, t) =>
            {
                bool ice = t > 1.8f;
                var c = ice ? Ice : Fire;
                m.Layer = CaretakerLayer.Base;
                m.Bar(At(0, 0, -2.6f), At(0, 0, 1.4f), 0.14f, "#3B2F4A");
                m.Path("#3B2F4A", 0.13f, At(0, 0, 1.3f), At(-0.6f, 0, 1.7f), At(-0.55f, 0, 2.3f))
                    .Path("#3B2F4A", 0.13f, At(0, 0, 1.3f), At(0.6f, 0, 1.7f), At(0.55f, 0, 2.3f));
                m.Layer = CaretakerLayer.Sorted;
                if (!ice)
                {
                    float f = 1 + 0.15f * Sin(t * 22);
                    m.Ball(At(0, -0.05f, 2.1f), At(0.5f, 0.4f, 0.5f * f), Fire, 1)
                        .Bar(At(0, -0.05f, 2.3f), At(0.1f * Sin(t * 15), -0.05f, 3.3f * f), 0.4f, 0.02f, Fire, 9, 1);
                    m.Layer = CaretakerLayer.Top;
                    m.Ball(At(0, -0.45f, 2.05f), At(0.25f, 0.1f, 0.35f), "#FFF0A8", 1);
                }
                else
                {
                    m.Bar(At(0, -0.05f, 2.1f), At(0, -0.05f, 3.1f), 0.42f, 0.02f, Ice, 6, 0.7f).Bar(At(0, -0.05f, 2.1f), At(0, -0.05f, 1.6f), 0.42f, 0.02f, Ice, 6, 0.7f);
                    for (int i = 0; i < 4; i++)
                        Spark(m, At(MathF.Cos(i * 1.6f + t) * 1.2f, -0.4f, 2.4f + Sin(i * 1.6f + t) * 1.0f), 0.28f, "#E2F8FF");
                }
            }
        ),
        // Summoner
        [27] = new(
            t =>
                t > 2.75f ? Proud(t) : Front with { HandL = At(-2.6f, -2.5f, 2.4f), Look = t > 1 ? new(-0.28f, -0.25f) : new(-0.1f, -0.2f), Happy = t > 1.5f, Tilt = -6 },
            (m, t) => Book(m, "#3E8F6B"),
            (m, t) =>
            {
                var s = Spring((t - 1) / 0.35f);
                if (s > 0.01f)
                    m.Within(Moved(5.2f, 0, 0) * Sized(s) * Moved(-5.6f, 0, 0), () => Beast(m, t, "#5E9BE6", "#CFE6FF", "#1F2A50", true));
                Sparks(m, At(-5.2f, -1.6f, 1), (t - 1) / 0.6f, "#BFE3FF", 7);
            }
        ),
        // Scholar
        [28] = new(
            t => t > 2.75f ? Proud(t) : Front with { HandL = At(-2.9f, -2.5f, 2.4f), Look = new(-0.25f + 0.1f * Sin(t * 3), 0.2f), Smile = 1.4f },
            (m, t) =>
            {
                Book(m, "#6B4E9B");
                var at = At(-1.9f + 0.8f * Sin(t * 3), -0.4f, 2.9f + 0.5f * Sin(t * 6));
                m.Within(Moved(at.X, at.Y, at.Z), () =>
                {
                    float f = 0.55f + 0.45f * MathF.Abs(Sin(t * 24));
                    m.Layer = CaretakerLayer.Sorted;
                    m.Ball(At(-0.5f * f, 0.1f, 0.25f), At(0.5f * f, 0.05f, 0.45f), "#D9FFF0", 0.8f)
                        .Ball(At(0.5f * f, 0.1f, 0.25f), At(0.5f * f, 0.05f, 0.45f), "#D9FFF0", 0.8f);
                    m.Layer = CaretakerLayer.FrontTrim;
                    m.Bar(At(0, -0.1f, 0.1f), At(0, -0.1f, -0.6f), 0.12f, 0.36f, "#8FD6A8", 9, 0.2f).Ball(At(0, -0.12f, 0.32f), 0.27f, "#FFE3C7");
                    m.Layer = CaretakerLayer.Top;
                    m.Ball(At(0, -0.16f, 0.5f), At(0.3f, 0.22f, 0.16f), "#F2C75C");
                });
                for (int i = 0; i < 4; i++)
                    Spark(m, at + At(0.5f + i * 0.35f, 0, -0.3f - i * 0.15f), 0.2f * MathF.Abs(Sin(t * 6 + i)) + 0.01f, "#D9FFF0");
            }
        ),
        // Ninja
        [30] = new(
            t =>
                t < 1.4f ? Front with { HandL = At(-2.8f, -2.4f, 3.4f), Open = 0.3f, Smile = 0.1f, Stretch = 0.96f }
                : t < 2.2f ? Out with { Open = 1.12f, Smile = -0.3f, Look = new(0, 0.3f) }
                : Out with { Open = 0.35f, Smile = -0.1f, Look = new(-0.1f, 0.1f) },
            (m, t) => m.Within(Lean(t < 1.4f ? -30 : -60), () =>
                {
                    m.Layer = CaretakerLayer.Base;
                    m.Bar(At(0, 0, -0.6f), At(0, 0, 0.4f), 0.16f, "#B23A48").Ring(At(0, 0, -0.85f), 0.26f, 0.08f, Steel, 0, MathF.Tau, 14);
                    m.Plate(Outline(0, 2.7f, 0.48f, 0.9f, 0, 0.35f, -0.48f, 0.9f), 0, 0.2f, Steel, "#6B7780");
                }),
            null,
            (m, t) =>
            {
                var s = Spring((t - 1.4f) / 0.3f);
                if (t > 1.3f && t < 1.9f)
                    for (int i = 0; i < 6; i++)
                    {
                        float u = (t - 1.3f) / 0.6f,
                            a = i * 1.05f;
                        m.Layer = CaretakerLayer.Top;
                        m.Ball(At(MathF.Cos(a) * (0.5f + 1.2f * u), -0.8f, 5.6f + Sin(a) * (0.4f + 0.9f * u)), 0.6f * (1 - u) + 0.001f, "#E8E6EE", 0.4f);
                    }
                if (s > 0.01f)
                    m.Within(Sized(s) * Moved(0, -0.3f, 5.1f + 0.12f * Sin(t * 7)), () =>
                    {
                        m.Layer = CaretakerLayer.Top;
                        m.Bar(At(-0.3f, 0.1f, 1.0f), At(-0.4f + 0.1f * Sin(t * 7), 0.1f, 2.1f), 0.2f, 0.13f, "#FFFFFF", 8, 0.1f)
                            .Bar(At(0.3f, 0.1f, 1.0f), At(0.45f + 0.1f * Sin(t * 7), 0.1f, 2.1f), 0.2f, 0.13f, "#FFFFFF", 8, 0.1f)
                            .Ball(At(0, 0, 0.55f), At(0.8f, 0.6f, 0.62f), "#FFFFFF", 0.1f, 14, 9)
                            .Ball(At(-0.28f, -0.58f, 0.68f), At(0.09f, 0.05f, 0.13f), "#D23B50")
                            .Ball(At(0.28f, -0.58f, 0.68f), At(0.09f, 0.05f, 0.13f), "#D23B50")
                            .Ball(At(0, -0.62f, 0.48f), At(0.09f, 0.05f, 0.06f), "#F08CA0");
                    });
            }
        ),
        // Machinist
        [31] = new(
            t => t < 2.6f ? Front with { HandL = At(-3.0f + Sin(t * 45) * 0.05f, -2.2f, 3.1f + Sin(t * 38) * 0.05f), Open = 0.75f, Turn = -12, Smile = 1.2f } : Proud(t),
            (m, t) =>
            {
                m.Layer = CaretakerLayer.Base;
                m.Bar(At(0, 0, -0.75f), At(0, 0, 0.3f), 0.26f, Dark).Box(At(0.05f, 0, -0.8f), At(0.85f, 0.6f, 0.35f), Iron);
                m.Layer = CaretakerLayer.Sorted;
                m.Bar(At(0.6f, 0, 0.55f), At(-1.05f, 0, 0.55f), 0.55f, "#D9843A", 14)
                    .Bar(At(-1.05f, 0, 0.55f), At(-1.45f, 0, 0.55f), 0.4f, 0.26f, Iron, 12)
                    .Bar(At(-1.45f, 0, 0.55f), At(-3.0f, 0, 0.55f), 0.3f, 0.03f, Steel, 8);
                m.Layer = CaretakerLayer.Top;
                for (int i = 0; i < 5; i++)
                {
                    float x = ((t < 2.6f ? t * 3 : 0) + i * 0.2f) % 1;
                    float r = 0.33f - 0.29f * x;
                    m.Bar(At(-1.5f - 1.4f * x, -r, 0.55f + r * 0.5f), At(-1.62f - 1.4f * x, -r, 0.55f - r * 0.6f), 0.05f, "#7C8890", 5);
                }
                m.Bar(At(-0.2f, -0.55f, 0.55f), At(-0.2f, -0.62f, 0.55f), 0.22f, Gold, 10);
            }
        ),
        // Dark Knight
        [32] = new(
            t =>
                t < 2.7f
                    ? Rest with
                    {
                        HandL = At(-3.5f, -1.9f, 3.2f),
                        ElbowL = At(-2.95f, -0.9f, 2.2f),
                        Open = 0.25f,
                        Smile = -0.4f,
                        Nod = 12,
                        Turn = -14,
                        Light = 0.35f,
                        Look = new(0, -0.2f),
                    }
                    : Rest with
                    {
                        HandL = At(-3.5f, -1.9f, 3.2f),
                        ElbowL = At(-2.95f, -0.9f, 2.2f),
                        Open = 0.9f,
                        Smile = 0.5f,
                        Look = new(0.2f, 0.1f),
                        Tilt = 4,
                    },
            (m, t) => m.Within(Lean(180) * Moved(-0.2f, 0, 0.0f), () =>
                {
                    m.Layer = CaretakerLayer.Base;
                    m.Bar(At(0, 0, -1.0f), At(0, 0, 0.35f), 0.17f, "#6B2A34").Ball(At(0, 0, -1.1f), 0.26f, "#B23A48");
                    m.Plate(Outline(-0.62f, 0.4f, 0.62f, 0.4f, 0.72f, 2.3f, 0, 3.1f, -0.72f, 2.3f), 0, 0.22f, "#4A4458", "#8C7FA8");
                    m.Layer = CaretakerLayer.Sorted;
                    m.Box(At(0, -0.05f, 0.42f), At(2.0f, 0.4f, 0.3f), "#6E6480");
                    m.Layer = CaretakerLayer.Top;
                    m.Box(At(0, -0.2f, 1.4f), At(0.16f, 0.05f, 1.5f), "#D6405A", 0.5f + 0.4f * Sin(t * 4));
                })
        ),
        // Astrologian
        [33] = new(
            t => t > 2.75f ? Proud(t) : Front with { HandL = At(-3.2f, -2.1f, 3.0f), Look = new(-0.28f, 0.1f), Open = t % 1 < 0.5f ? 0.7f : 1 },
            (m, t) =>
            {
                var f = Ease((t - 0.6f) / 0.5f);
                for (int i = 0; i < 3; i++)
                {
                    m.Layer =
                        i == 0 ? CaretakerLayer.Base
                        : i == 1 ? CaretakerLayer.Sorted
                        : CaretakerLayer.Top;
                    int k = i;
                    m.Within(Lean((i - 1) * 30 * f) * Moved(0, -0.15f * i, k == 1 ? 0.35f * Ease((t - 1.5f) / 0.3f) : 0), () =>
                    {
                        m.Box(At(0, 0, 1.35f), At(1.25f, 0.05f, 2.0f), "#F2D27A")
                            .Box(
                                At(0, -0.04f, 1.35f),
                                At(1.08f, 0.05f, 1.82f),
                                k == 0 ? "#3C5FA8"
                                    : k == 1 ? "#5B3F8C"
                                    : "#A83C5F"
                            );
                        if (k == 0)
                            m.Ring(At(0, -0.1f, 1.4f), 0.28f, 0.07f, Gold, -2.2f, 2.2f, 12, 0.5f);
                        if (k == 1)
                            m.Plate([.. Star(0.42f, 0.19f).Select(q => q + new Vector2(0, 1.45f))], -0.1f, 0.05f, Gold, null, 0.5f);
                        if (k == 2)
                            m.Ball(At(0, -0.1f, 1.4f), At(0.3f, 0.05f, 0.3f), Gold, 0.5f);
                    });
                }
                for (int i = 0; i < 4; i++)
                    Spark(m, At(MathF.Cos(t * 1.6f + i * 1.57f) * 1.9f, -0.7f, 1.6f + Sin(t * 1.6f + i * 1.57f) * 1.6f), 0.26f, "#FFF1C0");
            }
        ),
        // Samurai
        [34] = Weapon(
            (m, t) =>
            {
                m.Layer = CaretakerLayer.Base;
                m.Bar(At(0, 0, -1.0f), At(0, 0, 0.3f), 0.15f, "#2F3E63");
                m.Plate(Outline(-0.16f, 0.3f, 0.16f, 0.3f, 0.2f, 1.6f, 0.05f, 2.8f, -0.35f, 3.6f, -0.12f, 2.6f, -0.1f, 1.6f), 0, 0.12f, "#E3EBEF", Steel);
                m.Layer = CaretakerLayer.Sorted;
                m.Bar(At(0, 0, 0.25f), At(0, 0, 0.37f), 0.45f, Gold, 14);
            },
            "#FFFFFF",
            -85,
            40
        ),
        // Red Mage
        [35] = Weapon(
            (m, t) =>
            {
                m.Layer = CaretakerLayer.Base;
                m.Bar(At(0, 0, -0.7f), At(0, 0, 0.3f), 0.13f, "#A8283A");
                m.Bar(At(0, 0, 0.3f), At(0, 0, 3.8f), 0.11f, 0.02f, Steel, 7);
                m.Layer = CaretakerLayer.Sorted;
                m.Ring(At(0.0f, 0, -0.15f), 0.55f, 0.08f, Gold, -1.6f, 1.6f, 10)
                    .Ball(At(0, 0, 0.35f), At(0.6f, 0.4f, 0.2f), Gold)
                    .Ball(At(0, -0.35f, 0.38f), 0.18f, Red, 0.4f);
                if (t < 2.2f && t > 0.9f)
                    for (int i = 0; i < 2; i++)
                        Spark(m, At(i == 0 ? -0.6f : 0.6f, -0.4f, 3.4f - i * 0.6f), 0.4f, i == 0 ? "#FFFFFF" : "#B79AE8");
            },
            "#FF9AA8",
            -80,
            -25
        ),
        // Blue Mage
        [36] = new(
            t => t < 2.4f ? Out with { HandL = At(-3.5f, -1.8f, 3.4f + 0.3f * Sin(t * 7)), Tilt = Sin(t * 7) * 8, Smile = 1.6f, Look = new(-0.1f, 0.1f) } : Proud(t),
            (m, t) => m.Within(Lean(Sin(t * 7) * 18), () =>
                {
                    m.Layer = CaretakerLayer.Base;
                    m.Bar(At(0, 0, -2.6f), At(0, 0, 1.2f), 0.14f, "#2E4F8F");
                    m.Layer = CaretakerLayer.Sorted;
                    m.Ball(At(0, 0, 1.5f), 0.45f, "#6FC2F2", 0.4f).Bar(At(0, 0, 0.95f), At(0, 0, 1.15f), 0.3f, Gold, 10);
                    for (int i = 0; i < 4; i++)
                    {
                        float u = (t * 0.8f + i / 4f) % 1;
                        m.Layer = CaretakerLayer.Top;
                        m.Ball(At(Sin(i * 2f + u * 3) * 0.7f, -0.4f, 1.9f + u * 1.5f), 0.2f * Sin(u * MathF.PI) + 0.001f, "#9BDCF8", 0.6f);
                    }
                }),
            null,
            (m, t) =>
            {
                var s = Spring((t - 0.6f) / 0.3f);
                if (s < 0.01f)
                    return;
                m.Layer = CaretakerLayer.Top;
                m.Within(Sized(s) * Lean(-9) * Moved(-0.2f, -0.5f, 4.75f), () =>
                {
                    m.Bar(At(0, 0, 0), At(0, 0, 0.16f), 1.25f, "#2A4680", 20)
                        .Bar(At(0, 0, 0.14f), At(0, 0, 1.5f), 0.78f, 0.88f, "#345797", 18)
                        .Bar(At(0, 0, 0.16f), At(0, 0, 0.45f), 0.82f, 0.84f, "#E8EEF6", 18);
                });
            }
        ),
        // Gunbreaker
        [37] = Weapon(
            (m, t) =>
            {
                m.Layer = CaretakerLayer.Base;
                m.Within(Lean(28), () => m.Bar(At(0.1f, 0, -1.0f), At(0, 0, 0.15f), 0.2f, Dark));
                m.Plate(Outline(-0.3f, 0.5f, 0.35f, 0.5f, 0.4f, 2.9f, -0.05f, 3.5f, -0.3f, 3.0f), 0, 0.18f, Steel, "#93A4AE");
                m.Layer = CaretakerLayer.Sorted;
                m.Box(At(0, 0, 0.35f), At(0.75f, 0.5f, 0.7f), Iron).Bar(At(0.05f, -0.3f, 0.4f), At(0.05f, 0.3f, 0.4f), 0.36f, Gold, 12);
                m.Layer = CaretakerLayer.Top;
                m.Bar(At(0.22f, -0.2f, 0.75f), At(0.22f, -0.2f, 2.5f), 0.08f, Iron, 6);
                if (t > 0.85f && t < 1.35f)
                {
                    float u = (t - 0.85f) / 0.5f;
                    Sparks(m, At(0, -0.3f, 3.4f), u, "#FFC46B", 7);
                    m.Ball(At(0, -0.3f, 3.4f), 0.55f * (1 - u) + 0.001f, Fire, 1);
                }
            },
            "#FFE0A0",
            -75,
            20
        ),
        // Dancer
        [38] = new(
            t =>
                Out with
                {
                    HandL = At(-3.6f, -1.6f, 4.3f + 0.25f * Sin(t * 6)),
                    Happy = true,
                    Smile = 1.5f,
                    Aside = Sin(t * 6) * 0.4f,
                    Tilt = Sin(t * 6) * 10,
                    Up = MathF.Abs(Sin(t * 6)) * 0.45f,
                    Light = 1.8f,
                },
            (m, t) => m.Within(Lean(t * 420) * Moved(-0.3f, 0, 0.7f), () =>
                {
                    m.Layer = CaretakerLayer.Base;
                    m.Ring(At(0, 0, 0), 0.95f, 0.2f, "#F27D9B", 0, MathF.Tau, 26, 0.1f);
                    m.Layer = CaretakerLayer.Sorted;
                    for (int i = 0; i < 6; i++)
                    {
                        var a = i * MathF.Tau / 6;
                        m.Within(Lean(-i * 60), () => m.Plate(Outline(-0.24f, 1.05f, 0.24f, 1.05f, 0.36f, 1.6f), 0, 0.14f, Gold));
                    }
                }),
            (m, t) =>
            {
                for (int i = 0; i < 5; i++)
                {
                    float u = (t * 0.5f + i * 0.2f) % 1;
                    m.Layer = CaretakerLayer.Base;
                    m.Within(Lean(u * 400) * Moved(-6.2f + i * 0.9f + Sin(u * 6) * 0.4f, -1.5f, 7 - u * 7), () =>
                        m.Ball(At(0, 0, 0), At(0.22f, 0.05f, 0.13f), "#F9B4C6", 0.3f)
                    );
                }
            }
        ),
        // Reaper
        [39] = Weapon(
            (m, t) =>
            {
                m.Layer = CaretakerLayer.Base;
                m.Bar(At(0, 0, -2.0f), At(0, 0, 2.8f), 0.14f, "#3C3347");
                m.Layer = CaretakerLayer.Sorted;
                m.Plate(Outline(0.25f, 3.05f, -0.8f, 3.2f, -1.9f, 2.7f, -2.7f, 1.6f, -1.7f, 2.25f, -0.8f, 2.5f, 0.25f, 2.5f), 0, 0.18f, "#B9A8CF", "#E46A8C");
                m.Ball(At(0, -0.05f, 2.8f), 0.28f, "#D6405A", 0.5f);
            },
            "#FFC2D2",
            -35,
            25
        ),
        // Sage
        [40] = new(
            t => t < 2.6f ? Out with { HandL = At(-3.6f, -1.8f, 4.2f + 0.12f * Sin(t * 4)), Look = new(-0.1f, 0.2f), Light = 1.7f, Smile = 1.2f } : Proud(t),
            (m, t) =>
            {
                m.Layer = CaretakerLayer.Sorted;
                m.Ball(At(0, 0, 0.95f), 0.3f + 0.05f * Sin(t * 9), "#BFF3FF", 0.9f);
            },
            (m, t) =>
            {
                for (int i = 0; i < 4; i++)
                {
                    float s = Spring((t - 0.55f - 0.12f * i) / 0.3f);
                    if (s < 0.01f)
                        continue;
                    float side = i < 2 ? -1 : 1;
                    float z = (i % 2 == 0 ? 5.3f : 7.7f) + 0.25f * Sin(t * 3 + i * 1.4f);
                    float x = side * (i % 2 == 0 ? 4.7f : 4.1f) + (i == 2 ? -0.35f : 0);
                    m.Layer = CaretakerLayer.Sorted;
                    m.Within(Lean(side * (i % 2 == 0 ? 25 : 50)) * Sized(s) * Moved(x, -1, z), () =>
                    {
                        m.Bar(At(0, 0, -0.75f), At(0, 0, 0.45f), 0.2f, 0.3f, "#F1F4F7", 8)
                            .Bar(At(0, 0, 0.45f), At(0, 0, 1.0f), 0.3f, 0.03f, "#69CFEA", 8, 0.6f)
                            .Box(At(0, 0, -0.1f), At(0.85f, 0.2f, 0.22f), Gold);
                    });
                }
            }
        )
        {
            Side = 0,
        },
        // Viper
        [41] = Weapon(
            (m, t) =>
            {
                float join = Ease((t - 1.5f) / 0.3f);
                foreach (var k in new[] { 0, 1 })
                    m.Within((k == 0 ? Matrix4x4.Identity : Lean(180 * join + 30 * (1 - join))) * Moved(0, -0.1f * k, 0), () =>
                    {
                        m.Layer = k == 0 ? CaretakerLayer.Base : CaretakerLayer.Sorted;
                        m.Bar(At(0, 0, -0.25f), At(0, 0, 0.5f), 0.17f, "#2E5C4E");
                        m.Plate(Outline(-0.25f, 0.5f, 0.25f, 0.5f, 0.42f, 1.6f, 0.0f, 2.9f, -0.1f, 1.7f), 0, 0.16f, "#A9D9B8", "#4E9C7E");
                        m.Box(At(0, -0.05f, 0.5f), At(0.85f, 0.34f, 0.2f), Gold);
                    });
            },
            "#C8FFD9",
            -70,
            20
        ),
        // Pictomancer
        [42] = new(
            t =>
                t < 2.7f
                    ? Out with
                    {
                        HandL = At(-3.6f + Sin(t * 3.2f) * 0.6f, -1.9f, 3.4f + 0.8f * MathF.Cos(t * 3.2f)),
                        Look = new(-0.25f, 0.15f),
                        Turn = -10,
                        Open = 0.85f,
                    }
                    : Proud(t),
            (m, t) => m.Within(Lean(-22), () =>
                {
                    var c = new[] { "#F27D9B", "#FFCF5C", "#6FC2F2" }[(int)(t * 1.3f) % 3];
                    m.Layer = CaretakerLayer.Base;
                    m.Bar(At(0, 0, -2.2f), At(0, 0, 1.2f), 0.14f, 0.17f, Wood).Bar(At(0, 0, 1.15f), At(0, 0, 1.55f), 0.26f, 0.3f, Gold, 12);
                    m.Layer = CaretakerLayer.Sorted;
                    m.Bar(At(0, 0, 1.5f), At(0, 0, 1.9f), 0.3f, 0.46f, "#F3E7CF", 12).Bar(At(0, 0, 1.9f), At(0, 0, 2.75f), 0.46f, 0.03f, c, 12, 0.2f);
                }),
            (m, t) =>
            {
                string[] c = ["#F27D9B", "#FFCF5C", "#8FE08A", "#6FC2F2"];
                m.Layer = CaretakerLayer.Base;
                for (int k = 0; k < 4; k++)
                {
                    float to = Ease((t - 0.7f - k * 0.12f) / 1.3f);
                    if (to > 0.02f)
                        m.Ring(At(-4.6f, 0.8f, 5.3f), 2.0f - k * 0.3f, 0.15f, c[k], MathF.PI, MathF.PI - MathF.PI * to, 16, 0.3f);
                }
            }
        ),
        // Beastmaster
        [43] = new(
            t => t > 2.75f ? Proud(t) : Out with { HandL = At(-3.5f, -1.9f, 4.0f + 0.3f * Sin(t * 6)), Look = new(-0.25f, -0.25f), Turn = -10, Happy = t > 1.2f },
            (m, t) => m.Within(Lean(60 + Sin(t * 6) * 12), () =>
                {
                    m.Layer = CaretakerLayer.Base;
                    m.Bar(At(0, 0, -0.85f), At(0, 0, 0.85f), 0.2f, Cream);
                    foreach (var s in new[] { -1, 1 })
                        m.Ball(At(-0.24f, 0, s * 0.98f), 0.31f, Cream).Ball(At(0.24f, 0, s * 0.98f), 0.31f, Cream);
                }),
            (m, t) => m.Within(Moved(-0.5f, 0, 0), () => Beast(m, t, "#C98A4B", "#F5DDB8", "#2B2430", false))
        ),
    };

    // These come with Evercold (23 February 2027). The game gives them their numbers then, and they move up to the others.
    private static readonly Dictionary<string, JobSkit> Coming = new()
    {
        ["Bastion"] = new(
            t =>
                t < 0.95f ? Front
                : t < 2.3f ? Front with { HandL = At(-3.0f, -2.9f, 2.9f), Open = 0.6f, Smile = 0.1f, Stretch = 0.94f }
                : Proud(t),
            (m, t) => m.Within(Moved(-0.35f, -0.3f, -0.1f), () =>
                {
                    Shield(m, "#8C98A0", "#E9A63B", "#C8702E");
                    m.Layer = CaretakerLayer.Top;
                    foreach (var i in new[] { -1, 0, 1 })
                        m.Plate(Outline(i * 0.45f - 0.1f, 0.95f, i * 0.45f + 0.12f, 0.95f, i * 0.38f - 0.05f, -0.25f), -0.35f, 0.08f, Cream);
                    if (t > 1.1f && t < 2.3f)
                        Sparks(m, At(-0.5f, -0.4f, 0.4f), (t % 0.6f) / 0.5f, "#FFE0A0");
                }),
            (m, t) => m.Within(Sized(0.82f * Spring((t - 0.8f) / 0.3f)) * Moved(-5.9f, -1.0f, 1.3f), () =>
                {
                    Shield(m, "#8C98A0", "#C8702E", "#E9A63B");
                    m.Layer = CaretakerLayer.Top;
                    foreach (var i in new[] { -1, 0, 1 })
                        m.Plate(Outline(i * 0.45f - 0.1f, 0.95f, i * 0.45f + 0.12f, 0.95f, i * 0.38f - 0.05f, -0.25f), -0.35f, 0.08f, Cream);
                })
        ),
        ["Zephyr"] = new(
            t =>
                t > 2.75f
                    ? Proud(t)
                    : Out with
                    {
                        HandL = At(-3.6f, -1.9f, 3.3f),
                        Look = t > 1.2f ? new(0.1f, 0.3f) : new(-0.28f, 0),
                        Open = t > 1.2f ? 1.1f : 0.6f,
                        Say = t > 1.2f && t < 1.8f ? 0.4f : 0,
                        Tilt = t > 1.2f ? 5 : -4,
                        Turn = -8,
                    },
            (m, t) => m.Within(Lean(-4), () =>
                {
                    m.Layer = CaretakerLayer.Base;
                    m.Bar(At(0.7f, 0, 0.1f), At(-2.5f, 0, 0.45f), 0.2f, Wood).Bar(At(0.2f, 0, 0.1f), At(0.35f, 0, -0.7f), 0.17f, Wood);
                    m.Layer = CaretakerLayer.Sorted;
                    m.Path("#6FB7A8", 0.16f, At(-1.6f, 0, 2.0f), At(-2.1f, 0, 1.3f), At(-2.25f, -0.05f, 0.42f), At(-2.1f, 0, -0.45f), At(-1.6f, 0, -1.1f));
                    m.Path(Cream, 0.035f, At(-1.6f, -0.1f, 2.0f), At(-0.5f, -0.2f, 0.3f), At(-1.6f, -0.1f, -1.1f))
                        .Bar(At(-0.5f, -0.25f, 0.42f), At(-3.0f, -0.25f, 0.68f), 0.06f, Cream)
                        .Bar(At(-3.0f, -0.25f, 0.68f), At(-3.4f, -0.25f, 0.72f), 0.18f, 0.01f, Steel, 6);
                }),
            null,
            (m, t) =>
            {
                float a = Ease((t - 0.9f) / 0.7f);
                if (t < 0.9f)
                    return;
                float f = a < 1 ? Sin(t * 30) : Sin(t * 3) * 0.1f - 0.5f;
                m.Within(Moved(-5.0f * (1 - a) + 0.35f, -0.6f, 5.35f + 2.2f * (1 - a)), () =>
                {
                    m.Layer = CaretakerLayer.Top;
                    m.Plate(Outline(0.5f, 0.45f, 1.5f, 0.75f, 1.45f, 0.35f), 0.1f, 0.12f, "#4C9FC0");
                    m.Ball(At(0, 0, 0.5f), At(0.75f, 0.55f, 0.55f), "#7CD0E8", 0.1f, 14, 9)
                        .Ball(At(-0.5f, -0.05f, 1.05f), 0.46f, "#7CD0E8", 0.1f)
                        .Bar(At(-0.88f, -0.1f, 1.02f), At(-1.35f, -0.1f, 0.92f), 0.16f, 0.01f, Gold, 7)
                        .Ball(At(-0.62f, -0.45f, 1.15f), At(0.08f, 0.05f, 0.1f), "#1F2A36")
                        .Ball(At(-0.1f, -0.45f, 0.4f), At(0.4f, 0.12f, 0.32f), "#E8F8FC");
                    m.Plate(Outline(-0.1f, 0.65f, 0.75f, 0.55f, 0.7f, 0.6f + 1.1f * f, 0.35f, 0.75f + 1.2f * f), -0.55f, 0.1f, "#4C9FC0");
                });
            }
        ),
    };

    private static void Shield(PropMesh m, string rim, string a, string b)
    {
        m.Layer = CaretakerLayer.Base;
        Vector2[] o(float s) => [.. Outline(-1.25f, 1.45f, 0, 1.75f, 1.25f, 1.45f, 1.2f, 0.2f, 0.75f, -0.85f, 0, -1.5f, -0.75f, -0.85f, -1.2f, 0.2f).Select(q => q * s)];
        m.Plate(o(1), 0, 0.3f, rim);
        m.Layer = CaretakerLayer.Sorted;
        m.Plate(o(0.84f), -0.18f, 0.1f, a);
        m.Layer = CaretakerLayer.FrontTrim;
        m.Plate([.. o(0.84f).Where(q => q.X >= 0)], -0.25f, 0.06f, b);
    }
}
