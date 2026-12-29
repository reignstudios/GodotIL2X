// A color with the public API of Godot's C# Color (ported from Godot Engine, MIT license).
using System;
using System.Runtime.InteropServices;

namespace Godot;

/// <summary>A color in RGBA, each component a <see langword="float"/> that is usually between 0 and 1.</summary>
[StructLayout(LayoutKind.Sequential)]
public struct Color : IEquatable<Color>
{
    /// <summary>The red component.</summary>
    public float R;

    /// <summary>The green component.</summary>
    public float G;

    /// <summary>The blue component.</summary>
    public float B;

    /// <summary>The alpha component: 0 is fully transparent, 1 fully opaque.</summary>
    public float A;

    /// <summary>The red component as an integer from 0 to 255.</summary>
    public int R8
    {
        readonly get
        {
            return (int)ToUnorm(R, 255.0f);
        }
        set
        {
            R = Mathf.Clamp(value, 0, 255) / 255.0f;
        }
    }

    /// <summary>The green component as an integer from 0 to 255.</summary>
    public int G8
    {
        readonly get
        {
            return (int)ToUnorm(G, 255.0f);
        }
        set
        {
            G = Mathf.Clamp(value, 0, 255) / 255.0f;
        }
    }

    /// <summary>The blue component as an integer from 0 to 255.</summary>
    public int B8
    {
        readonly get
        {
            return (int)ToUnorm(B, 255.0f);
        }
        set
        {
            B = Mathf.Clamp(value, 0, 255) / 255.0f;
        }
    }

    /// <summary>The alpha component as an integer from 0 to 255.</summary>
    public int A8
    {
        readonly get
        {
            return (int)ToUnorm(A, 255.0f);
        }
        set
        {
            A = Mathf.Clamp(value, 0, 255) / 255.0f;
        }
    }

    /// <summary>The hue of the HSV model, in the range 0 to 1.</summary>
    public float H
    {
        readonly get
        {
            float max = Mathf.Max(R, Mathf.Max(G, B));
            float min = Mathf.Min(R, Mathf.Min(G, B));

            float delta = max - min;

            if (delta == 0)
            {
                return 0;
            }

            float h;

            if (R == max)
            {
                h = (G - B) / delta; // Between yellow & magenta
            }
            else if (G == max)
            {
                h = 2 + ((B - R) / delta); // Between cyan & yellow
            }
            else
            {
                h = 4 + ((R - G) / delta); // Between magenta & cyan
            }

            h /= 6.0f;

            if (h < 0)
            {
                h += 1.0f;
            }

            return h;
        }
        set
        {
            this = FromHsv(value, S, V, A);
        }
    }

    /// <summary>The saturation of the HSV model, in the range 0 to 1.</summary>
    public float S
    {
        readonly get
        {
            float max = Mathf.Max(R, Mathf.Max(G, B));
            float min = Mathf.Min(R, Mathf.Min(G, B));

            float delta = max - min;

            return max == 0 ? 0 : delta / max;
        }
        set
        {
            this = FromHsv(H, value, V, A);
        }
    }

    /// <summary>The value (brightness) of the HSV model, in the range 0 to 1.</summary>
    public float V
    {
        readonly get
        {
            return Mathf.Max(R, Mathf.Max(G, B));
        }
        set
        {
            this = FromHsv(H, S, value, A);
        }
    }

    /// <summary>The light intensity of the color, for a color in linear space.</summary>
    public readonly float Luminance
    {
        get { return 0.2126f * R + 0.7152f * G + 0.0722f * B; }
    }

    /// <summary>The component at <paramref name="index"/>: 0 is R, 1 is G, 2 is B, 3 is A.</summary>
    public float this[int index]
    {
        readonly get
        {
            switch (index)
            {
                case 0:
                    return R;
                case 1:
                    return G;
                case 2:
                    return B;
                case 3:
                    return A;
                default:
                    throw new ArgumentOutOfRangeException(nameof(index));
            }
        }
        set
        {
            switch (index)
            {
                case 0:
                    R = value;
                    return;
                case 1:
                    G = value;
                    return;
                case 2:
                    B = value;
                    return;
                case 3:
                    A = value;
                    return;
                default:
                    throw new ArgumentOutOfRangeException(nameof(index));
            }
        }
    }

    /// <summary>Returns this color with <paramref name="over"/> blended on top of it by alpha.</summary>
    public readonly Color Blend(Color over)
    {
        Color res;

        float sa = 1.0f - over.A;
        res.A = (A * sa) + over.A;

        if (res.A == 0)
        {
            return new Color(0, 0, 0, 0);
        }

        res.R = ((R * A * sa) + (over.R * over.A)) / res.A;
        res.G = ((G * A * sa) + (over.G * over.A)) / res.A;
        res.B = ((B * A * sa) + (over.B * over.A)) / res.A;

        return res;
    }

    /// <summary>Returns the color with every component clamped between those of <paramref name="min"/> and <paramref name="max"/> (0 and 1 when not given).</summary>
    public readonly Color Clamp(Color? min = null, Color? max = null)
    {
        Color minimum = min ?? new Color(0, 0, 0, 0);
        Color maximum = max ?? new Color(1, 1, 1, 1);
        return new Color
        (
            Mathf.Clamp(R, minimum.R, maximum.R),
            Mathf.Clamp(G, minimum.G, maximum.G),
            Mathf.Clamp(B, minimum.B, maximum.B),
            Mathf.Clamp(A, minimum.A, maximum.A)
        );
    }

    /// <summary>Returns the color made darker by <paramref name="amount"/> (a ratio from 0 to 1).</summary>
    public readonly Color Darkened(float amount)
    {
        Color res = this;
        res.R *= 1.0f - amount;
        res.G *= 1.0f - amount;
        res.B *= 1.0f - amount;
        return res;
    }

    /// <summary>Returns the inverted color: (1 - R, 1 - G, 1 - B, A).</summary>
    public readonly Color Inverted()
    {
        return new Color(
            1.0f - R,
            1.0f - G,
            1.0f - B,
            A
        );
    }

    /// <summary>Returns the color made lighter by <paramref name="amount"/> (a ratio from 0 to 1).</summary>
    public readonly Color Lightened(float amount)
    {
        Color res = this;
        res.R += (1.0f - res.R) * amount;
        res.G += (1.0f - res.G) * amount;
        res.B += (1.0f - res.B) * amount;
        return res;
    }

    /// <summary>Linear interpolation between this color and <paramref name="to"/> by <paramref name="weight"/>.</summary>
    public readonly Color Lerp(Color to, real_t weight)
    {
        return new Color
        (
            (float)Mathf.Lerp(R, to.R, weight),
            (float)Mathf.Lerp(G, to.G, weight),
            (float)Mathf.Lerp(B, to.B, weight),
            (float)Mathf.Lerp(A, to.A, weight)
        );
    }

    /// <summary>Returns the color converted from linear to the sRGB color space.</summary>
    public readonly Color LinearToSrgb()
    {
        return new Color(
            R < 0.0031308f ? 12.92f * R : (1.0f + 0.055f) * Mathf.Pow(R, 1.0f / 2.4f) - 0.055f,
            G < 0.0031308f ? 12.92f * G : (1.0f + 0.055f) * Mathf.Pow(G, 1.0f / 2.4f) - 0.055f,
            B < 0.0031308f ? 12.92f * B : (1.0f + 0.055f) * Mathf.Pow(B, 1.0f / 2.4f) - 0.055f,
            A);
    }

    /// <summary>Returns the color converted from sRGB to the linear color space.</summary>
    public readonly Color SrgbToLinear()
    {
        return new Color(
            R < 0.04045f ? R * (1.0f / 12.92f) : Mathf.Pow((float)((R + 0.055) * (1.0 / (1.0 + 0.055))), 2.4f),
            G < 0.04045f ? G * (1.0f / 12.92f) : Mathf.Pow((float)((G + 0.055) * (1.0 / (1.0 + 0.055))), 2.4f),
            B < 0.04045f ? B * (1.0f / 12.92f) : Mathf.Pow((float)((B + 0.055) * (1.0 / (1.0 + 0.055))), 2.4f),
            A);
    }

    /// <summary>Returns the color as a 32 bit integer in ABGR format (8 bits per component, alpha highest).</summary>
    public readonly uint ToAbgr32()
    {
        uint c = ToUnorm(A, 255.0f);
        c <<= 8;
        c |= ToUnorm(B, 255.0f);
        c <<= 8;
        c |= ToUnorm(G, 255.0f);
        c <<= 8;
        c |= ToUnorm(R, 255.0f);

        return c;
    }

    /// <summary>Returns the color as a 64 bit integer in ABGR format (16 bits per component, alpha highest).</summary>
    public readonly ulong ToAbgr64()
    {
        ulong c = ToUnorm(A, 65535.0f);
        c <<= 16;
        c |= ToUnorm(B, 65535.0f);
        c <<= 16;
        c |= ToUnorm(G, 65535.0f);
        c <<= 16;
        c |= ToUnorm(R, 65535.0f);

        return c;
    }

    /// <summary>Returns the color as a 32 bit integer in ARGB format (8 bits per component, alpha highest).</summary>
    public readonly uint ToArgb32()
    {
        uint c = ToUnorm(A, 255.0f);
        c <<= 8;
        c |= ToUnorm(R, 255.0f);
        c <<= 8;
        c |= ToUnorm(G, 255.0f);
        c <<= 8;
        c |= ToUnorm(B, 255.0f);

        return c;
    }

    /// <summary>Returns the color as a 64 bit integer in ARGB format (16 bits per component, alpha highest).</summary>
    public readonly ulong ToArgb64()
    {
        ulong c = ToUnorm(A, 65535.0f);
        c <<= 16;
        c |= ToUnorm(R, 65535.0f);
        c <<= 16;
        c |= ToUnorm(G, 65535.0f);
        c <<= 16;
        c |= ToUnorm(B, 65535.0f);

        return c;
    }

    /// <summary>Returns the color as a 32 bit integer in RGBA format (8 bits per component, red highest).</summary>
    public readonly uint ToRgba32()
    {
        uint c = ToUnorm(R, 255.0f);
        c <<= 8;
        c |= ToUnorm(G, 255.0f);
        c <<= 8;
        c |= ToUnorm(B, 255.0f);
        c <<= 8;
        c |= ToUnorm(A, 255.0f);

        return c;
    }

    /// <summary>Returns the color as a 64 bit integer in RGBA format (16 bits per component, red highest).</summary>
    public readonly ulong ToRgba64()
    {
        ulong c = ToUnorm(R, 65535.0f);
        c <<= 16;
        c |= ToUnorm(G, 65535.0f);
        c <<= 16;
        c |= ToUnorm(B, 65535.0f);
        c <<= 16;
        c |= ToUnorm(A, 65535.0f);

        return c;
    }

    /// <summary>Returns the color as a hexadecimal HTML string in RGBA format, without the hash.</summary>
    public readonly string ToHtml(bool includeAlpha = true)
    {
        char[] txt = new char[includeAlpha ? 8 : 6];

        WriteHex(txt, 0, R);
        WriteHex(txt, 2, G);
        WriteHex(txt, 4, B);

        if (includeAlpha)
        {
            WriteHex(txt, 6, A);
        }

        return new string(txt);
    }

    /// <summary>Makes a color from the four components, usually between 0 and 1.</summary>
    public Color(float r, float g, float b, float a = 1.0f)
    {
        R = r;
        G = g;
        B = b;
        A = a;
    }

    /// <summary>Makes a color from the RGB of <paramref name="c"/> and the alpha <paramref name="a"/>.</summary>
    public Color(Color c, float a = 1.0f)
    {
        R = c.R;
        G = c.G;
        B = c.B;
        A = a;
    }

    /// <summary>Makes a color from a 32 bit integer in RGBA format (8 bits per component).</summary>
    public Color(uint rgba)
    {
        A = (rgba & 0xFF) / 255.0f;
        rgba >>= 8;
        B = (rgba & 0xFF) / 255.0f;
        rgba >>= 8;
        G = (rgba & 0xFF) / 255.0f;
        rgba >>= 8;
        R = (rgba & 0xFF) / 255.0f;
    }

    /// <summary>Makes a color from a 64 bit integer in RGBA format (16 bits per component).</summary>
    public Color(ulong rgba)
    {
        A = (rgba & 0xFFFF) / 65535.0f;
        rgba >>= 16;
        B = (rgba & 0xFFFF) / 65535.0f;
        rgba >>= 16;
        G = (rgba & 0xFFFF) / 65535.0f;
        rgba >>= 16;
        R = (rgba & 0xFFFF) / 65535.0f;
    }

    /// <summary>Makes a color from an HTML color code or from the name of a color (see <see cref="Colors"/>).</summary>
    public Color(string code)
    {
        if (HtmlIsValid(code))
        {
            this = FromHtml(code);
        }
        else
        {
            this = Named(code);
        }
    }

    /// <summary>Makes a color from an HTML color code or a color name, with the alpha <paramref name="alpha"/>.</summary>
    public Color(string code, float alpha)
    {
        this = new Color(code);
        A = alpha;
    }

    /// <summary>Makes a color from an HTML color code: 3, 4, 6 or 8 hexadecimal digits, with or without a hash in front.</summary>
    public static Color FromHtml(string rgba)
    {
        Color c;
        if (rgba.Length == 0)
        {
            c.R = 0f;
            c.G = 0f;
            c.B = 0f;
            c.A = 1.0f;
            return c;
        }

        int start = rgba[0] == '#' ? 1 : 0;
        int length = rgba.Length - start;

        // With fewer than 5 digits, there is 1 hex digit per channel instead of 2.
        bool isShorthand = length < 5;
        bool alpha;

        if (length == 8)
        {
            alpha = true;
        }
        else if (length == 6)
        {
            alpha = false;
        }
        else if (length == 4)
        {
            alpha = true;
        }
        else if (length == 3)
        {
            alpha = false;
        }
        else
        {
            throw new ArgumentOutOfRangeException(nameof(rgba),
                "Invalid color code. Length is " + length.ToString() + ", but a length of 6 or 8 is expected: " + rgba);
        }

        c.A = 1.0f;
        if (isShorthand)
        {
            c.R = ParseCol4(rgba, start) / 15f;
            c.G = ParseCol4(rgba, start + 1) / 15f;
            c.B = ParseCol4(rgba, start + 2) / 15f;
            if (alpha)
            {
                c.A = ParseCol4(rgba, start + 3) / 15f;
            }
        }
        else
        {
            c.R = ParseCol8(rgba, start) / 255f;
            c.G = ParseCol8(rgba, start + 2) / 255f;
            c.B = ParseCol8(rgba, start + 4) / 255f;
            if (alpha)
            {
                c.A = ParseCol8(rgba, start + 6) / 255f;
            }
        }

        if (c.R < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(rgba), "Invalid color code. Red part is not valid hexadecimal: " + rgba);
        }

        if (c.G < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(rgba), "Invalid color code. Green part is not valid hexadecimal: " + rgba);
        }

        if (c.B < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(rgba), "Invalid color code. Blue part is not valid hexadecimal: " + rgba);
        }

        if (c.A < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(rgba), "Invalid color code. Alpha part is not valid hexadecimal: " + rgba);
        }
        return c;
    }

    /// <summary>Makes a color from four integer components from 0 to 255.</summary>
    public static Color Color8(byte r8, byte g8, byte b8, byte a8 = 255)
    {
        return new Color(r8 / 255f, g8 / 255f, b8 / 255f, a8 / 255f);
    }

    private static Color Named(string name)
    {
        if (!Colors.FindNamedColor(name, out Color color))
        {
            throw new ArgumentOutOfRangeException(nameof(name), "Invalid Color Name: " + name);
        }

        return color;
    }

    private static Color Named(string name, Color @default)
    {
        if (!Colors.FindNamedColor(name, out Color color))
        {
            return @default;
        }

        return color;
    }

    /// <summary>Makes a color from hue, saturation and value of the HSV model, each usually between 0 and 1.</summary>
    public static Color FromHsv(float hue, float saturation, float value, float alpha = 1.0f)
    {
        if (saturation == 0)
        {
            // Achromatic (gray)
            return new Color(value, value, value, alpha);
        }

        float f, p, q, t;

        hue *= 6.0f;
        hue %= 6f;

        // The sector is the floor, as in the engine. The remainder is inside (-6, 6); anything else is NaN.
        float sector = MathF.Floor(hue);
        int i = sector >= -6.0f && sector <= 6.0f ? (int)sector : 5;

        f = hue - sector;
        p = value * (1 - saturation);
        q = value * (1 - (saturation * f));
        t = value * (1 - (saturation * (1 - f)));

        switch (i)
        {
            case 0: // Red is the dominant color
                return new Color(value, t, p, alpha);
            case 1: // Green is the dominant color
                return new Color(q, value, p, alpha);
            case 2:
                return new Color(p, value, t, alpha);
            case 3: // Blue is the dominant color
                return new Color(p, q, value, alpha);
            case 4:
                return new Color(t, p, value, alpha);
            default: // (5) Red is the dominant color
                return new Color(value, p, q, alpha);
        }
    }

    /// <summary>Converts the color to hue, saturation and value of the HSV model.</summary>
    public readonly void ToHsv(out float hue, out float saturation, out float value)
    {
        float max = Mathf.Max(R, Mathf.Max(G, B));
        float min = Mathf.Min(R, Mathf.Min(G, B));

        float delta = max - min;

        if (delta == 0)
        {
            hue = 0;
        }
        else
        {
            if (R == max)
            {
                hue = (G - B) / delta; // Between yellow & magenta
            }
            else if (G == max)
            {
                hue = 2 + ((B - R) / delta); // Between cyan & yellow
            }
            else
            {
                hue = 4 + ((R - G) / delta); // Between magenta & cyan
            }

            hue /= 6.0f;

            if (hue < 0)
            {
                hue += 1.0f;
            }
        }

        if (max == 0)
        {
            saturation = 0;
        }
        else
        {
            saturation = 1 - (min / max);
        }

        value = max;
    }

    private static int ParseCol4(string str, int index)
    {
        char character = str[index];

        if (character >= '0' && character <= '9')
        {
            return character - '0';
        }
        else if (character >= 'a' && character <= 'f')
        {
            return character + (10 - 'a');
        }
        else if (character >= 'A' && character <= 'F')
        {
            return character + (10 - 'A');
        }
        return -1;
    }

    private static int ParseCol8(string str, int index)
    {
        return ParseCol4(str, index) * 16 + ParseCol4(str, index + 1);
    }

    /// <summary>Decodes a color from an integer in the RGBE9995 format (9 bits per component, 5 bits of shared exponent).</summary>
    public static Color FromRgbe9995(uint rgbe)
    {
        float r = rgbe & 0x1ff;
        float g = (rgbe >> 9) & 0x1ff;
        float b = (rgbe >> 18) & 0x1ff;
        float e = rgbe >> 27;
        float m = Mathf.Pow(2.0f, e - 15.0f - 9.0f);

        float rd = r * m;
        float gd = g * m;
        float bd = b * m;

        return new Color(rd, gd, bd, 1.0f);
    }

    /// <summary>Makes a color from an HTML color code or a color name; returns <paramref name="default"/> when it is neither.</summary>
    public static Color FromString(string str, Color @default)
    {
        if (HtmlIsValid(str))
        {
            return FromHtml(str);
        }
        else
        {
            return Named(str, @default);
        }
    }

    // value * scale rounded (halfway cases away from zero) and clamped to [0, scale]. NaN gives 0.
    private static uint ToUnorm(float value, float scale)
    {
        float scaled = Mathf.Round(value * scale);
        if (!(scaled > 0.0f))
        {
            return 0;
        }
        if (scaled >= scale)
        {
            return (uint)scale;
        }
        return (uint)scaled;
    }

    private const string HexDigits = "0123456789abcdef";

    private static void WriteHex(char[] target, int index, float value)
    {
        int b = (int)ToUnorm(value, 255.0f);
        target[index] = HexDigits[b >> 4];
        target[index + 1] = HexDigits[b & 0xF];
    }

    /// <summary>Returns <see langword="true"/> if <paramref name="color"/> is a valid HTML color code (3, 4, 6 or 8 hexadecimal digits, with or without a hash in front).</summary>
    public static bool HtmlIsValid(string color)
    {
        if (color.Length == 0)
        {
            return false;
        }

        int start = color[0] == '#' ? 1 : 0;

        // Check if the amount of hex digits is valid.
        int len = color.Length - start;
        if (!(len == 3 || len == 4 || len == 6 || len == 8))
        {
            return false;
        }

        // Check if each hex digit is valid.
        for (int i = 0; i < len; i++)
        {
            if (ParseCol4(color, start + i) == -1)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Adds the components of the two colors.</summary>
    public static Color operator +(Color left, Color right)
    {
        left.R += right.R;
        left.G += right.G;
        left.B += right.B;
        left.A += right.A;
        return left;
    }

    /// <summary>Subtracts the components of <paramref name="right"/> from those of <paramref name="left"/>.</summary>
    public static Color operator -(Color left, Color right)
    {
        left.R -= right.R;
        left.G -= right.G;
        left.B -= right.B;
        left.A -= right.A;
        return left;
    }

    /// <summary>Returns the color unchanged.</summary>
    public static Color operator +(Color color) => color;

    /// <summary>Returns white minus the color, the alpha included: (1 - R, 1 - G, 1 - B, 1 - A).</summary>
    public static Color operator -(Color color)
    {
        return new Color(1.0f - color.R, 1.0f - color.G, 1.0f - color.B, 1.0f - color.A);
    }

    /// <summary>Multiplies every component by <paramref name="scale"/>.</summary>
    public static Color operator *(Color color, float scale)
    {
        color.R *= scale;
        color.G *= scale;
        color.B *= scale;
        color.A *= scale;
        return color;
    }

    /// <summary>Multiplies every component by <paramref name="scale"/>.</summary>
    public static Color operator *(float scale, Color color)
    {
        color.R *= scale;
        color.G *= scale;
        color.B *= scale;
        color.A *= scale;
        return color;
    }

    /// <summary>Multiplies the components of the two colors.</summary>
    public static Color operator *(Color left, Color right)
    {
        left.R *= right.R;
        left.G *= right.G;
        left.B *= right.B;
        left.A *= right.A;
        return left;
    }

    /// <summary>Divides every component by <paramref name="scale"/>.</summary>
    public static Color operator /(Color color, float scale)
    {
        color.R /= scale;
        color.G /= scale;
        color.B /= scale;
        color.A /= scale;
        return color;
    }

    /// <summary>Divides the components of <paramref name="left"/> by those of <paramref name="right"/>.</summary>
    public static Color operator /(Color left, Color right)
    {
        left.R /= right.R;
        left.G /= right.G;
        left.B /= right.B;
        left.A /= right.A;
        return left;
    }

    /// <summary>Returns <see langword="true"/> if the colors are exactly equal.</summary>
    public static bool operator ==(Color left, Color right)
    {
        return left.Equals(right);
    }

    /// <summary>Returns <see langword="true"/> if the colors are not exactly equal.</summary>
    public static bool operator !=(Color left, Color right)
    {
        return !left.Equals(right);
    }

    /// <summary>Compares the components in the order R, G, B, A.</summary>
    public static bool operator <(Color left, Color right)
    {
        if (left.R == right.R)
        {
            if (left.G == right.G)
            {
                if (left.B == right.B)
                {
                    return left.A < right.A;
                }
                return left.B < right.B;
            }
            return left.G < right.G;
        }
        return left.R < right.R;
    }

    /// <summary>Compares the components in the order R, G, B, A.</summary>
    public static bool operator >(Color left, Color right)
    {
        if (left.R == right.R)
        {
            if (left.G == right.G)
            {
                if (left.B == right.B)
                {
                    return left.A > right.A;
                }
                return left.B > right.B;
            }
            return left.G > right.G;
        }
        return left.R > right.R;
    }

    /// <summary>Compares the components in the order R, G, B, A.</summary>
    public static bool operator <=(Color left, Color right)
    {
        if (left.R == right.R)
        {
            if (left.G == right.G)
            {
                if (left.B == right.B)
                {
                    return left.A <= right.A;
                }
                return left.B < right.B;
            }
            return left.G < right.G;
        }
        return left.R < right.R;
    }

    /// <summary>Compares the components in the order R, G, B, A.</summary>
    public static bool operator >=(Color left, Color right)
    {
        if (left.R == right.R)
        {
            if (left.G == right.G)
            {
                if (left.B == right.B)
                {
                    return left.A >= right.A;
                }
                return left.B > right.B;
            }
            return left.G > right.G;
        }
        return left.R > right.R;
    }

    /// <summary>Returns <see langword="true"/> if <paramref name="obj"/> is a color that is exactly equal to this one.</summary>
    public override readonly bool Equals(object? obj)
    {
        return obj is Color other && Equals(other);
    }

    /// <summary>Returns <see langword="true"/> if the colors are exactly equal.</summary>
    public readonly bool Equals(Color other)
    {
        return R == other.R && G == other.G && B == other.B && A == other.A;
    }

    /// <summary>Returns <see langword="true"/> if the colors are approximately equal, component by component.</summary>
    public readonly bool IsEqualApprox(Color other)
    {
        return Mathf.IsEqualApprox(R, other.R) && Mathf.IsEqualApprox(G, other.G) && Mathf.IsEqualApprox(B, other.B) && Mathf.IsEqualApprox(A, other.A);
    }

    /// <summary>Returns a hash code for the color.</summary>
    public override readonly int GetHashCode()
    {
        return HashCode.Combine(R, G, B, A);
    }

    /// <summary>Returns the color as "(R, G, B, A)".</summary>
    public override readonly string ToString()
    {
        return "(" + R.ToString() + ", " + G.ToString() + ", " + B.ToString() + ", " + A.ToString() + ")";
    }

    /// <summary>Returns the color as "(R, G, B, A)", each component written with <paramref name="format"/>.</summary>
    public readonly string ToString(string? format)
    {
        return "(" + R.ToString(format) + ", " + G.ToString(format) + ", " + B.ToString(format) + ", " + A.ToString(format) + ")";
    }
}
