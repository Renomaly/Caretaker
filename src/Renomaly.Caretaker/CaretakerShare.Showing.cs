using System.Numerics;
using System.Text.Json.Nodes;
using Dalamud.Interface;

namespace Renomaly.Caretaker;

/// <content>What the plugin that shows him does for the others.</content>
public sealed partial class CaretakerShare
{
    // What each plugin's page was last told about the lantern.
    private readonly Dictionary<string, string> told = [];

    // The plugins that have been asked something since he came out.
    private readonly HashSet<string> talked = [];

    // Whose window he's beside, who brought the reminder he came with, who gave the last answer, and whose button asks now.
    private string beside;
    private string? bringer;
    private string? last;
    private string? asks;

    // He has named EstateKeeper in this conversation, and doesn't again.
    private bool named;

    private void Toggle(string from, Vector2 face)
    {
        var moves = figure.IsOut && beside != from;
        beside = from;
        if (moves)
        {
            figure.ComeOver(face);
        }
        else
        {
            figure.Toggle(face);
        }
    }

    private void Ask(string from, string words)
    {
        Beside(from);
        asks = from;
        try
        {
            figure.Ask(words);
        }
        finally
        {
            asks = null;
        }
    }

    private void Tell(string from, CaretakerReply next, string about)
    {
        Beside(from);
        last = from;
        figure.Tell(next, about);
    }

    private void Meet(string from, Vector2 at)
    {
        Beside(from);
        figure.Meet(at);
    }

    private void Bring(string from, CaretakerReply says, string about)
    {
        Beside(from);
        bringer = from;
        figure.Bring(says, about);
    }

    private void Reword(string from, CaretakerReply says)
    {
        if (bringer == from)
        {
            figure.Reword(says);
        }
    }

    private void BroughtIt(string from)
    {
        if (bringer == from)
        {
            figure.BroughtIt();
            bringer = null;
        }
    }

    // He comes out of the window of the plugin that calls him. While he's out he stays where he is.
    private void Beside(string plugin) => beside = figure.IsOut ? beside : plugin;

    // Finds the plugin for a question, and has it answer.
    private CaretakerReply Answers(string words)
    {
        List<CaretakerCard> others = [.. circle.Others];
        if (asks is { } button && (button == me || others.Exists(o => o.Id == button)))
        {
            return Elsewhere(words, () => [button == me ? host.Claim(words) : Claims(button, words)]) ?? From(button, words);
        }

        if (others.Count == 0)
        {
            return Elsewhere(words, () => [host.Claim(words)]) ?? From(me, words);
        }

        List<(string Id, CaretakerClaim Claim)> claims = [(me, host.Claim(words)), .. others.Select(o => (o.Id, Claims(o.Id, words)))];
        if (Elsewhere(words, () => claims.Select(c => c.Claim)) is { } elsewhere)
        {
            return elsewhere;
        }

        var who = CaretakerClaims.Decide(claims, last, beside);
        return who.Count == 1 ? From(who[0], words) : new("I can answer that in more ways than one. Which did you have in mind?")
        {
            Looks = false,
            Chips = [.. who.Select(w => new CaretakerButton(circle.Of(w)?.Title ?? w, FontAwesomeIcon.Question, () => figure.Tell(From(w, words), words), $"which.{w}"))],
        };
    }

    // A question about homes that no plugin here knows, without EstateKeeper: he says once where he'd know it.
    private CaretakerReply? Elsewhere(string words, Func<IEnumerable<CaretakerClaim>> claims)
    {
        if (named || wire is null || !HomeQuestions.Is(words) || wire.HasEstateKeeper || claims().Any(c => c != CaretakerClaim.No))
        {
            return null;
        }

        (named, last) = (true, null);
        return new(HomeQuestions.Says)
        {
            Looks = false,
            Other = wire.FindsPlugins ? new("Show me", FontAwesomeIcon.Search, () => wire.ShowPlugin(HomeQuestions.Plugin)) { Ends = true } : null,
        };
    }

    private CaretakerClaim Claims(string plugin, string words) => Request(plugin, "claim", ("words", words))?.One<CaretakerClaim>("claim") ?? CaretakerClaim.No;

    private CaretakerReply From(string plugin, string words)
    {
        last = plugin;
        if (plugin == me)
        {
            return host.To(words);
        }

        talked.Add(plugin);
        return ReplyOf(plugin, Request(plugin, "to", ("words", words))) ?? Silent(plugin);
    }

    private CaretakerReply Silent(string plugin) => host.Failed(new InvalidOperationException($"{plugin} didn't answer."));

    private CaretakerReply? ReplyOf(string plugin, JsonObject? answer) => answer?["reply"] is JsonObject reply ? ReplyBook.Read(reply, plugin, (act, id, words) => Does(plugin, act, id, words), next => figure.Tell(next)) : null;

    // A button was pressed, or the plugin is asked whether it knows more by now.
    private CaretakerReply? Does(string plugin, string act, int id, string? words)
    {
        var answer = Request(plugin, "do", ("does", act), ("id", id), ("words", words)) ?? throw new InvalidOperationException($"{plugin} didn't answer.");
        return ReplyOf(plugin, answer);
    }

    // Tells every page what's lit on it, whenever that has changed.
    private void Shine()
    {
        if (told.Count == 0 && figure.Lantern is { Seeks: false, Lights.Count: 0 })
        {
            return;
        }

        var light = figure.Lantern;
        List<(string Plugin, string Key)> lit = [.. light.Lights.Select(k => FarKey.Read(k)).OfType<(string, string)>()];
        List<(string Plugin, string Key)> pointed = [.. light.Pointed.Select(k => FarKey.Read(k)).OfType<(string, string)>()];
        foreach (var plugin in circle.Others.Select(o => o.Id).ToList())
        {
            var its = new JsonObject
            {
                ["show"] = Parcel.Of(lit.Where(k => k.Plugin == plugin).Select(k => k.Key)),
                ["point"] = Parcel.Of(pointed.Where(k => k.Plugin == plugin).Select(k => k.Key)),
                ["seek"] = light.Seeks,
            };
            var text = its.ToJsonString();
            var dark = !light.Seeks && lit.TrueForAll(k => k.Plugin != plugin);
            if (told.TryGetValue(plugin, out var before) ? before == text : dark)
            {
                continue;
            }

            Request(plugin, "light", ("light", its), ("flame", Parcel.Of(figure.Flame)));
            if (dark)
            {
                told.Remove(plugin);
            }
            else
            {
                told[plugin] = text;
            }
        }
    }

    // While he's carried: something under the pointer in another plugin's window.
    private CaretakerFind? FindElsewhere()
    {
        if (!Shows)
        {
            return null;
        }

        foreach (var plugin in circle.Others.Select(o => o.Id).ToList())
        {
            if (Request(plugin, "found") is { } found && found.Point("from") is { } from && found.Point("to") is { } to)
            {
                return new CaretakerFind(found.Words("tip"), FarKey.Of(plugin, found.Text("key")), from, to);
            }
        }

        return null;
    }

    /// <summary>All plugins together, as the figure sees them.</summary>
    private sealed class Shared(CaretakerShare all) : ICaretakerHost
    {
        public string Name => all.circle.Of(all.beside)?.Title ?? all.host.Name;

        public ICaretakerSettings Settings => all.host.Settings;

        public ICaretakerLook Look => all.host.Look;

        public ICaretakerWindow Window => all.beside == all.me || all.circle.Of(all.beside) is not { } card ? all.host.Window : new GuestWindow(card.Window);

        public ICaretakerWindow? SetUp => all.beside == all.me ? all.host.SetUp : all.circle.Of(all.beside)?.SetUp is { } name ? new GuestWindow(name) : null;

        public bool Busy => all.host.Busy;

        public bool Away => all.host.Away;

        public bool HasNews => all.host.HasNews || Others.Any(o => o.News);

#if TEST_COMMANDS
        public ICaretakerTests? Tests => all.host.Tests;

#endif
        private IEnumerable<CaretakerCard> Others => all.circle.Others;

        public CaretakerClaim Claim(string words) => all.host.Claim(words);

        public CaretakerReply To(string words) => all.Answers(words);

        public void Interrupt()
        {
            all.host.Interrupt();
            foreach (var plugin in all.talked)
            {
                all.Request(plugin, "interrupt");
            }
        }

        // Any plugin may be the one that knows crops.
        public string? CropCalled(string name) => all.host.CropCalled(name)
            ?? Others.Select(o => o.Id).ToList().Select(o => all.Request(o, "crop", ("words", name))?.Words("crop")).FirstOrDefault(c => c is not null);

        public CaretakerReply Greeting() => all.beside == all.me ? all.host.Greeting() : all.ReplyOf(all.beside, all.Request(all.beside, "greeting")) ?? all.host.Greeting();

        public CaretakerReply Failed(Exception error) => all.host.Failed(error);

        public CaretakerReply Explain(string? tip, string? key)
        {
            if (FarKey.Read(key) is not var (plugin, its))
            {
                all.last = all.me;
                return all.host.Explain(tip, key);
            }

            all.last = plugin;
            all.talked.Add(plugin);
            return all.ReplyOf(plugin, all.Request(plugin, "explain", ("tip", tip), ("key", its.Length > 0 ? its : null))) ?? all.Silent(plugin);
        }

        public void Forget()
        {
            (all.last, all.named) = (null, false);
            all.host.Forget();
            foreach (var plugin in all.talked)
            {
                all.Request(plugin, "forget");
            }

            all.talked.Clear();
        }

        public void LookForNews() => all.host.LookForNews();

        public (CaretakerReply Says, string About) ShareNews()
        {
            if (!all.host.HasNews && Others.FirstOrDefault(o => o.News) is { } other)
            {
                all.circle.Hear(other with { News = false });
                all.last = other.Id;
                var answer = all.Request(other.Id, "news");
                return (all.ReplyOf(other.Id, answer) ?? Greeting(), answer?.Text("about") ?? string.Empty);
            }

            all.last = all.me;
            return all.host.ShareNews();
        }

        public void ForgetNews()
        {
            all.host.ForgetNews();
            foreach (var other in Others.Where(o => o.News).ToList())
            {
                all.circle.Hear(other with { News = false });
                all.Request(other.Id, "dropnews");
            }
        }
    }
}
