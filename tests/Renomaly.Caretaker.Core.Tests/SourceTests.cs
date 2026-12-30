using System.Text.RegularExpressions;

namespace Renomaly.Caretaker.Tests;

/// <summary>What can only be checked in the source, as the part that draws him needs the game.</summary>
public class SourceTests
{
    /// <summary>
    /// A click on him hides his bubble or shows it again, as he tells the player. With the window closed it sent him away
    /// (Renomaly, 2026-12-30).
    /// </summary>
    [Fact]
    public void AClickOnHimNeverSendsHimAway()
    {
        var hold = Source("CaretakerStage.Hold.cs");
        Assert.Matches(@"if \(clicked\)\s*\{\s*ToggleField\(\);\s*\}", hold);
        Assert.DoesNotContain("Leave(", hold, StringComparison.Ordinal);
    }

    /// <summary>Players' builds hold nothing that lets a test press his buttons.</summary>
    [Fact]
    public void TestsReachHimOnlyInTestBuilds()
    {
        foreach (var file in Directory.GetFiles(Folder(), "*.cs"))
        {
            var published = Regex.Replace(File.ReadAllText(file), @"^#if (TEST_COMMANDS|QA_BUILD)\r?$.*?^#endif\r?$", string.Empty, RegexOptions.Multiline | RegexOptions.Singleline);
            Assert.DoesNotMatch(@"host\.Tests|ICaretakerTests|QaWears", published);
        }
    }

    private static string Source(string name) => Regex.Replace(File.ReadAllText(Path.Combine(Folder(), name)), @"//.*", string.Empty);

    // Release builds call the repository "/_/", so it's looked for from where the tests are.
    private static string Folder()
    {
        var folder = AppContext.BaseDirectory;
        while (!Directory.Exists(Path.Combine(folder, "src", "Renomaly.Caretaker")))
        {
            folder = Path.GetDirectoryName(folder) ?? throw new DirectoryNotFoundException("The repository isn't above the tests.");
        }

        return Path.Combine(folder, "src", "Renomaly.Caretaker");
    }
}
