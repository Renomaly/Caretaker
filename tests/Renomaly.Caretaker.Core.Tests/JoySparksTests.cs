namespace Renomaly.Caretaker.Tests;

/// <summary>The sparks around him while he dances.</summary>
public class JoySparksTests
{
    [Fact]
    public void EveryShowerComesAndGoesOut()
    {
        for (var shower = 0; shower < JoySparks.Starts.Count; shower++)
        {
            Assert.Null(JoySparks.At(shower, 0, JoySparks.Starts[shower]));
            Assert.Contains(Enumerable.Range(0, 10), i => JoySparks.At(shower, i, JoySparks.Starts[shower] + 0.6f) is not null);
            Assert.DoesNotContain(Enumerable.Range(0, 10), i => JoySparks.At(shower, i, JoySparks.Starts[shower] + 2.1f) is not null);
        }
    }

    [Fact]
    public void ASparkIsAlwaysTheSame()
    {
        for (var i = 0; i < 10; i++)
        {
            Assert.Equal(JoySparks.At(1, i, 3.9f), JoySparks.At(1, i, 3.9f));
        }
    }
}
