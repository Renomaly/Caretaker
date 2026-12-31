using System.Numerics;
using System.Text.Json.Nodes;

namespace Renomaly.Caretaker;

/// <content>What plugins ask of each other: the texts that go back and forth.</content>
public sealed partial class CaretakerShare
{
    // How long a plugin goes by what it heard about him, in milliseconds. It asks several times in every frame.
    private const long Fresh = 100;

    private (long At, How How)? state;
    private Vector2? toldFace;

    // Where the lantern's flame is while another plugin shows him.
    private Vector2 farFlame;

    // How he is, for a plugin that doesn't show him.
    private readonly record struct How(bool IsOut, bool MayCome, bool Brings, bool Heard, bool TellsResults, CaretakerSeason Wears, (Vector2 From, Vector2 To)? Covers, int Says);

    private How State
    {
        get
        {
            if (!ready || Shows || shower is null || circle.Standing != CaretakerStanding.Ready)
            {
                return default;
            }

            var now = Environment.TickCount64;
            if (state is { } known && now - known.At < Fresh)
            {
                return known.How;
            }

            var how = Request(shower, "how") is not { } heard ? default : new How(
                heard.Is("out"),
                heard.Is("may"),
                heard.Is("brings"),
                heard.Is("heard"),
                heard.Is("results"),
                heard.One<CaretakerSeason>("wears") ?? CaretakerSeason.None,
                heard.Point("from") is { } from && heard.Point("to") is { } to ? (from, to) : null,
                heard.Whole("says"));
            state = (now, how);
            return how;
        }
    }

    // Does it here, or has the plugin do it that shows him.
    private void Order(Action here, string act, params (string Name, JsonNode? Value)[] with) => Order(here, act, () => with);

    private void Order(Action here, string act, Func<(string Name, JsonNode? Value)[]> with)
    {
        if (Shows)
        {
            here();
            SayChanges();
        }
        else
        {
            Send(act, with());
        }
    }

    private void Send(string act, params (string Name, JsonNode? Value)[] with)
    {
        if (ready && shower is { } plugin && circle.Standing == CaretakerStanding.Ready)
        {
            Request(plugin, act, with);
            state = null;
        }
    }

    // Null when the plugin isn't there, or when something went wrong in it, which it has noted itself.
    private JsonObject? Request(string plugin, string act, params (string Name, JsonNode? Value)[] with)
    {
        var request = new JsonObject { ["from"] = me, ["act"] = act };
        foreach (var (name, value) in with)
        {
            request.With(name, value);
        }

        return Parcel.Open(wire?.Ask(plugin, request.ToJsonString()));
    }

    // Another plugin asks. An empty answer says that it couldn't be done.
    private string Answer(string text)
    {
        try
        {
            return ready && Parcel.Open(text) is { } request && request.Words("from") is { } from && circle.Of(from) is not null ? Answer(from, request)?.ToJsonString() ?? string.Empty : string.Empty;
        }
        catch (Exception ex)
        {
            log(ex, "Caretaker couldn't do what another plugin asked.");
            return string.Empty;
        }
    }

    private JsonObject? Answer(string from, JsonObject request)
    {
        var words = request.Text("words");
        switch (request.Text("act"))
        {
            // For the plugin that answers.
            case "claim":
                return new JsonObject { ["claim"] = host.Claim(words).ToString() };
            case "to":
                return Written(host.To(words));
            case "greeting":
                return Written(host.Greeting());
            case "explain":
                return Written(host.Explain(request.Words("tip"), request.Words("key")));
            case "do":
                return Written(Do(request.Text("does"), request));
            case "forget":
                host.Forget();
                return [];
            case "interrupt":
                host.Interrupt();
                return [];
            case "crop":
                return new JsonObject().With("crop", host.CropCalled(words));
            case "news":
                if (!host.HasNews)
                {
                    return null;
                }

                var (says, about) = host.ShareNews();
                return Written(says).With("about", about);
            case "dropnews":
                host.ForgetNews();
                return [];
            case "light" when request["light"] is JsonObject light:
                Shine(light, request.Point("flame"));
                return [];
            case "found":
                return figure.Lantern.FoundLately() is { } found ? new JsonObject().With("tip", found.Tip).With("key", found.Key).With("from", Parcel.Of(found.From)).With("to", Parcel.Of(found.To)) : [];
        }

        if (!Shows)
        {
            return null;
        }

        // For the one that shows him.
        switch (request.Text("act"))
        {
            case "how":
                var mine = figure.IsOut && beside == from;
                return new JsonObject
                {
                    ["out"] = mine,
                    ["may"] = figure.MayCome,
                    ["brings"] = figure.Brings && bringer == from,
                    ["heard"] = figure.Heard,
                    ["results"] = figure.TellsResults,
                    ["wears"] = figure.Wears.ToString(),
                    ["says"] = figure.IsOut && figure.Reply is { } spoken && spoken.From == from ? spoken.Number : 0,
                }
                .With("from", Parcel.Of(figure.Covers?.From))
                .With("to", Parcel.Of(figure.Covers?.To));
            case "toggle" when request.Point("at") is { } face:
                Toggle(from, face);
                break;
            case "face" when request.Point("at") is { } face:
                if (beside == from)
                {
                    figure.FaceIs(face);
                }

                break;
            case "leave":
                figure.Leave();
                break;
            case "ask":
                Ask(from, words);
                break;
            case "tell" when ReplyOf(from, request) is { } next:
                Tell(from, next, request.Text("about"));
                break;
            case "meet" when request.Point("at") is { } at:
                Meet(from, at);
                break;
            case "bring" when ReplyOf(from, request) is { } brings:
                Bring(from, brings, request.Text("about"));
                break;
            case "reword" when ReplyOf(from, request) is { } now:
                Reword(from, now);
                break;
            case "brought":
                BroughtIt(from);
                break;
            default:
                return null;
        }

        SayChanges();
        return [];
    }

    private JsonObject Written(CaretakerReply? reply) => new JsonObject().With("reply", reply is null ? null : book.Write(reply));

    // An error in what a button does is this plugin's own, so it says so itself.
    private CaretakerReply? Do(string act, JsonObject request)
    {
        try
        {
            return book.Do(act, request.Whole("id"), request.Words("words"));
        }
        catch (Exception ex)
        {
            return host.Failed(ex);
        }
    }

    private void Shine(JsonObject light, Vector2? flame)
    {
        var lantern = figure.Lantern;
        farFlame = flame ?? farFlame;
        var show = light.List("show");
        if (lantern.Lights.Any(k => !show.Contains(k)))
        {
            lantern.Clear();
        }

        lantern.Show(show);
        lantern.Point(light.List("point"));
        if (light.Is("seek") != lantern.Seeks)
        {
            lantern.Seek(light.Is("seek"));
        }
    }
}
