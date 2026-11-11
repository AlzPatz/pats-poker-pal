using System.Numerics;

namespace PatsPokerPal.App.Tools;

/// <summary>Turns read-back frame pixels (normalised RGBA floats, rows top-down) into an RGBA8 PNG.</summary>
public static class FrameCapture
{
    /// <summary>round(v·255), clamped to 0..255, for each of R, G, B, A.</summary>
    public static byte[] ToRgba8(IReadOnlyList<Vector4> pixels)
    {
        var bytes = new byte[pixels.Count * 4];
        for (int i = 0; i < pixels.Count; i++)
        {
            var p = pixels[i];
            bytes[4 * i] = ToByte(p.X);
            bytes[4 * i + 1] = ToByte(p.Y);
            bytes[4 * i + 2] = ToByte(p.Z);
            bytes[4 * i + 3] = ToByte(p.W);
        }

        return bytes;
    }

    public static byte ToByte(float v)
    {
        if (float.IsNaN(v))
        {
            return 0;
        }

        return (byte)Math.Clamp((int)MathF.Round(v * 255f, MidpointRounding.AwayFromZero), 0, 255);
    }

    /// <summary>Writes the frame as a PNG at <paramref name="path"/>.</summary>
    public static void Write(string path, int width, int height, IReadOnlyList<Vector4> pixels)
    {
        if (pixels.Count < width * height)
        {
            throw new ArgumentException($"Expected {width * height} pixels, got {pixels.Count}.", nameof(pixels));
        }

        byte[] rgba = ToRgba8(pixels);
        PngWriter.Write(path, width, height, rgba.AsSpan(0, width * height * 4));
    }
}
