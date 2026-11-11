using System.Buffers.Binary;
using System.IO.Compression;
using System.Numerics;
using System.Text;
using PatsPokerPal.App.Tools;

namespace PatsPokerPal.App.Tests;

public class PngWriterTests
{
    private sealed record Chunk(string Type, byte[] Data, uint Crc);

    private static List<Chunk> ReadChunks(byte[] png)
    {
        var chunks = new List<Chunk>();
        int p = 8;
        while (p < png.Length)
        {
            int length = (int)BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(p));
            string type = Encoding.ASCII.GetString(png, p + 4, 4);
            byte[] data = png.AsSpan(p + 8, length).ToArray();
            uint crc = BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(p + 8 + length));
            chunks.Add(new Chunk(type, data, crc));
            p += 12 + length;
        }

        return chunks;
    }

    [Fact]
    public void Crc32_matches_the_standard_check_value()
    {
        Assert.Equal(0xCBF43926u, PngWriter.Crc32(Encoding.ASCII.GetBytes("123456789")));
    }

    [Fact]
    public void A_small_image_round_trips_through_signature_ihdr_idat_and_iend()
    {
        const int w = 3, h = 2;
        var rgba = new byte[w * h * 4];
        for (int i = 0; i < rgba.Length; i++)
        {
            rgba[i] = (byte)(i * 7 + 3);
        }

        byte[] png = PngWriter.Encode(w, h, rgba);

        Assert.True(png.AsSpan(0, 8).SequenceEqual(PngWriter.Signature));
        Assert.Equal(0x89, png[0]);
        Assert.Equal((byte)'P', png[1]);

        var chunks = ReadChunks(png);
        Assert.Equal("IHDR|IDAT|IEND", string.Join("|", chunks.Select(c => c.Type)));
        foreach (var chunk in chunks)
        {
            var typed = Encoding.ASCII.GetBytes(chunk.Type).Concat(chunk.Data).ToArray();
            Assert.Equal(PngWriter.Crc32(typed), chunk.Crc);
        }

        var ihdr = chunks[0].Data;
        Assert.Equal(13, ihdr.Length);
        Assert.Equal((uint)w, BinaryPrimitives.ReadUInt32BigEndian(ihdr.AsSpan(0)));
        Assert.Equal((uint)h, BinaryPrimitives.ReadUInt32BigEndian(ihdr.AsSpan(4)));
        Assert.Equal(8, ihdr[8]); // bit depth
        Assert.Equal(6, ihdr[9]); // colour type RGBA
        Assert.Equal(0, ihdr[10]);
        Assert.Equal(0, ihdr[11]);
        Assert.Equal(0, ihdr[12]);

        using var inflate = new ZLibStream(new MemoryStream(chunks[1].Data), CompressionMode.Decompress);
        using var raw = new MemoryStream();
        inflate.CopyTo(raw);
        byte[] rows = raw.ToArray();
        Assert.Equal(h * (1 + w * 4), rows.Length);
        for (int y = 0; y < h; y++)
        {
            int row = y * (1 + w * 4);
            Assert.Equal(0, rows[row]); // filter type 0 (none)
            Assert.True(rows.AsSpan(row + 1, w * 4).SequenceEqual(rgba.AsSpan(y * w * 4, w * 4)));
        }

        Assert.Equal(0, chunks[2].Data.Length);
    }

    [Fact]
    public void Encode_rejects_a_pixel_buffer_of_the_wrong_size()
    {
        Assert.Throws<ArgumentException>(() => PngWriter.Encode(2, 2, new byte[15]));
    }

    [Fact]
    public void Texture_floats_convert_to_rounded_clamped_bytes()
    {
        var pixels = new List<Vector4>
        {
            new(0f, 0.5f, 1f, 1.2f),
            new(-0.1f, float.NaN, 0.2f, 1f),
        };
        byte[] bytes = FrameCapture.ToRgba8(pixels);
        Assert.Equal("0,128,255,255,0,0,51,255", string.Join(",", bytes));
    }

    [Fact]
    public void Frame_capture_writes_a_png_file()
    {
        string dir = Path.Combine(Path.GetTempPath(), "ppp-capture-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            var pixels = new List<Vector4> { new(1, 0, 0, 1), new(0, 1, 0, 1) };
            string path = Path.Combine(dir, "state-a.png");
            FrameCapture.Write(path, 2, 1, pixels);
            byte[] png = File.ReadAllBytes(path);
            Assert.True(png.AsSpan(0, 8).SequenceEqual(PngWriter.Signature));
        }
        finally
        {
            if (Directory.Exists(dir))
            {
                Directory.Delete(dir, recursive: true);
            }
        }
    }
}
