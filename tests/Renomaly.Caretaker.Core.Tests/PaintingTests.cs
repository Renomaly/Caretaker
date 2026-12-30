using System.IO.Compression;

namespace Renomaly.Caretaker.Tests;

public class PaintingTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void A_painting_reads_the_same_whatever_filter_its_rows_use(int filter)
    {
        // Six by four pixels in five colours, the last two partly and wholly see-through.
        byte[] indices = [0, 1, 2, 3, 4, 0, 1, 1, 2, 2, 3, 3, 4, 3, 2, 1, 0, 4, 0, 0, 0, 4, 4, 4];
        byte[] colours = [10, 20, 30, 200, 0, 0, 0, 200, 0, 0, 0, 200, 90, 90, 90];
        byte[] alphas = [255, 255, 255, 128, 0];
        var painting = Painting.Read(Png(6, 4, indices, colours, alphas, filter));
        Assert.Equal((6, 4), (painting.Width, painting.Height));
        for (var i = 0; i < indices.Length; i++)
        {
            var c = indices[i];
            Assert.Equal([colours[c * 3], colours[(c * 3) + 1], colours[(c * 3) + 2], alphas[c]], painting.Pixels[(i * 4)..((i * 4) + 4)]);
        }
    }

    [Fact]
    public void Other_files_are_refused()
    {
        Assert.Throws<InvalidDataException>(() => Painting.Read("not a picture at all"u8));
        var full = Png(2, 1, [0, 1], [1, 2, 3, 4, 5, 6], [], 0);
        full[25] = 6;
        Assert.Throws<InvalidDataException>(() => Painting.Read(full));
    }

    [Fact]
    public void Halving_keeps_the_colour_of_a_soft_edge()
    {
        // Two red pixels above two see-through black ones: half as solid, and still red rather than brown.
        var half = new Painting(2, 2, [200, 40, 0, 255, 200, 40, 0, 255, 0, 0, 0, 0, 0, 0, 0, 0]).Half();
        Assert.Equal((1, 1), (half.Width, half.Height));
        Assert.Equal([200, 40, 0, 128], half.Pixels);
    }

    [Theory]
    [InlineData(1600, 1600, 0)]
    [InlineData(1600, 900, 0)]
    [InlineData(1600, 800, 1)]
    [InlineData(1600, 586, 1)]
    [InlineData(1600, 334, 2)]
    [InlineData(1600, 2400, 0)]
    [InlineData(96, 40, 1)]
    [InlineData(96, 12, 1)]
    public void A_smaller_copy_is_never_smaller_than_the_picture_is_drawn(int width, float drawn, int halvings) =>
        Assert.Equal(halvings, Painting.HalvingsFor(width, drawn));

    private static byte[] Png(int width, int height, byte[] indices, byte[] colours, byte[] alphas, int filter)
    {
        var rows = new MemoryStream();
        using (var zip = new ZLibStream(rows, CompressionLevel.Fastest, leaveOpen: true))
        {
            for (var y = 0; y < height; y++)
            {
                zip.WriteByte((byte)filter);
                for (var x = 0; x < width; x++)
                {
                    int At(int column, int row) => column < 0 || row < 0 ? 0 : indices[(row * width) + column];
                    int left = At(x - 1, y), up = At(x, y - 1), corner = x == 0 ? 0 : At(x - 1, y - 1);
                    var guess = left + up - corner;
                    var nearest = Math.Abs(guess - left) <= Math.Abs(guess - up) && Math.Abs(guess - left) <= Math.Abs(guess - corner) ? left
                        : Math.Abs(guess - up) <= Math.Abs(guess - corner) ? up : corner;
                    var from = filter switch { 1 => left, 2 => up, 3 => (left + up) / 2, 4 => nearest, _ => 0 };
                    zip.WriteByte((byte)(At(x, y) - from));
                }
            }
        }

        var file = new MemoryStream();
        file.Write([137, 80, 78, 71, 13, 10, 26, 10]);
        void Chunk(string kind, byte[] data)
        {
            file.Write([(byte)(data.Length >> 24), (byte)(data.Length >> 16), (byte)(data.Length >> 8), (byte)data.Length]);
            file.Write(System.Text.Encoding.ASCII.GetBytes(kind));
            file.Write(data);
            file.Write([0, 0, 0, 0]);
        }

        Chunk("IHDR", [0, 0, 0, (byte)width, 0, 0, 0, (byte)height, 8, 3, 0, 0, 0]);
        Chunk("PLTE", colours);
        Chunk("tRNS", alphas);
        Chunk("IDAT", rows.ToArray());
        Chunk("IEND", []);
        return file.ToArray();
    }
}
