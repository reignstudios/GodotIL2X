// The named colors of Godot's C# Colors (values from Godot Engine's color_names.inc, MIT license).
namespace Godot;

/// <summary>The standard named colors, the same names and values as the color constants of the engine.</summary>
public static class Colors
{
    // Finds a color by name. Spaces, '-', '_', ''' and '.' are ignored, and so is the case of ASCII letters.
    internal static bool FindNamedColor(string name, out Color color)
    {
        char[] buffer = new char[name.Length];
        int length = 0;
        for (int i = 0; i < name.Length; i++)
        {
            char c = name[i];
            if (c == ' ' || c == '-' || c == '_' || c == '\'' || c == '.')
            {
                continue;
            }
            if (c >= 'a' && c <= 'z')
            {
                c = (char)(c - ('a' - 'A'));
            }
            buffer[length] = c;
            length++;
        }

        uint rgba;
        switch (new string(buffer, 0, length))
        {
            case "ALICEBLUE":
                rgba = 0xF0F8FFFF;
                break;
            case "ANTIQUEWHITE":
                rgba = 0xFAEBD7FF;
                break;
            case "AQUA":
                rgba = 0x00FFFFFF;
                break;
            case "AQUAMARINE":
                rgba = 0x7FFFD4FF;
                break;
            case "AZURE":
                rgba = 0xF0FFFFFF;
                break;
            case "BEIGE":
                rgba = 0xF5F5DCFF;
                break;
            case "BISQUE":
                rgba = 0xFFE4C4FF;
                break;
            case "BLACK":
                rgba = 0x000000FF;
                break;
            case "BLANCHEDALMOND":
                rgba = 0xFFEBCDFF;
                break;
            case "BLUE":
                rgba = 0x0000FFFF;
                break;
            case "BLUEVIOLET":
                rgba = 0x8A2BE2FF;
                break;
            case "BROWN":
                rgba = 0xA52A2AFF;
                break;
            case "BURLYWOOD":
                rgba = 0xDEB887FF;
                break;
            case "CADETBLUE":
                rgba = 0x5F9EA0FF;
                break;
            case "CHARTREUSE":
                rgba = 0x7FFF00FF;
                break;
            case "CHOCOLATE":
                rgba = 0xD2691EFF;
                break;
            case "CORAL":
                rgba = 0xFF7F50FF;
                break;
            case "CORNFLOWERBLUE":
                rgba = 0x6495EDFF;
                break;
            case "CORNSILK":
                rgba = 0xFFF8DCFF;
                break;
            case "CRIMSON":
                rgba = 0xDC143CFF;
                break;
            case "CYAN":
                rgba = 0x00FFFFFF;
                break;
            case "DARKBLUE":
                rgba = 0x00008BFF;
                break;
            case "DARKCYAN":
                rgba = 0x008B8BFF;
                break;
            case "DARKGOLDENROD":
                rgba = 0xB8860BFF;
                break;
            case "DARKGRAY":
                rgba = 0xA9A9A9FF;
                break;
            case "DARKGREEN":
                rgba = 0x006400FF;
                break;
            case "DARKKHAKI":
                rgba = 0xBDB76BFF;
                break;
            case "DARKMAGENTA":
                rgba = 0x8B008BFF;
                break;
            case "DARKOLIVEGREEN":
                rgba = 0x556B2FFF;
                break;
            case "DARKORANGE":
                rgba = 0xFF8C00FF;
                break;
            case "DARKORCHID":
                rgba = 0x9932CCFF;
                break;
            case "DARKRED":
                rgba = 0x8B0000FF;
                break;
            case "DARKSALMON":
                rgba = 0xE9967AFF;
                break;
            case "DARKSEAGREEN":
                rgba = 0x8FBC8FFF;
                break;
            case "DARKSLATEBLUE":
                rgba = 0x483D8BFF;
                break;
            case "DARKSLATEGRAY":
                rgba = 0x2F4F4FFF;
                break;
            case "DARKTURQUOISE":
                rgba = 0x00CED1FF;
                break;
            case "DARKVIOLET":
                rgba = 0x9400D3FF;
                break;
            case "DEEPPINK":
                rgba = 0xFF1493FF;
                break;
            case "DEEPSKYBLUE":
                rgba = 0x00BFFFFF;
                break;
            case "DIMGRAY":
                rgba = 0x696969FF;
                break;
            case "DODGERBLUE":
                rgba = 0x1E90FFFF;
                break;
            case "FIREBRICK":
                rgba = 0xB22222FF;
                break;
            case "FLORALWHITE":
                rgba = 0xFFFAF0FF;
                break;
            case "FORESTGREEN":
                rgba = 0x228B22FF;
                break;
            case "FUCHSIA":
                rgba = 0xFF00FFFF;
                break;
            case "GAINSBORO":
                rgba = 0xDCDCDCFF;
                break;
            case "GHOSTWHITE":
                rgba = 0xF8F8FFFF;
                break;
            case "GOLD":
                rgba = 0xFFD700FF;
                break;
            case "GOLDENROD":
                rgba = 0xDAA520FF;
                break;
            case "GRAY":
                rgba = 0xBEBEBEFF;
                break;
            case "GREEN":
                rgba = 0x00FF00FF;
                break;
            case "GREENYELLOW":
                rgba = 0xADFF2FFF;
                break;
            case "HONEYDEW":
                rgba = 0xF0FFF0FF;
                break;
            case "HOTPINK":
                rgba = 0xFF69B4FF;
                break;
            case "INDIANRED":
                rgba = 0xCD5C5CFF;
                break;
            case "INDIGO":
                rgba = 0x4B0082FF;
                break;
            case "IVORY":
                rgba = 0xFFFFF0FF;
                break;
            case "KHAKI":
                rgba = 0xF0E68CFF;
                break;
            case "LAVENDER":
                rgba = 0xE6E6FAFF;
                break;
            case "LAVENDERBLUSH":
                rgba = 0xFFF0F5FF;
                break;
            case "LAWNGREEN":
                rgba = 0x7CFC00FF;
                break;
            case "LEMONCHIFFON":
                rgba = 0xFFFACDFF;
                break;
            case "LIGHTBLUE":
                rgba = 0xADD8E6FF;
                break;
            case "LIGHTCORAL":
                rgba = 0xF08080FF;
                break;
            case "LIGHTCYAN":
                rgba = 0xE0FFFFFF;
                break;
            case "LIGHTGOLDENROD":
                rgba = 0xFAFAD2FF;
                break;
            case "LIGHTGRAY":
                rgba = 0xD3D3D3FF;
                break;
            case "LIGHTGREEN":
                rgba = 0x90EE90FF;
                break;
            case "LIGHTPINK":
                rgba = 0xFFB6C1FF;
                break;
            case "LIGHTSALMON":
                rgba = 0xFFA07AFF;
                break;
            case "LIGHTSEAGREEN":
                rgba = 0x20B2AAFF;
                break;
            case "LIGHTSKYBLUE":
                rgba = 0x87CEFAFF;
                break;
            case "LIGHTSLATEGRAY":
                rgba = 0x778899FF;
                break;
            case "LIGHTSTEELBLUE":
                rgba = 0xB0C4DEFF;
                break;
            case "LIGHTYELLOW":
                rgba = 0xFFFFE0FF;
                break;
            case "LIME":
                rgba = 0x00FF00FF;
                break;
            case "LIMEGREEN":
                rgba = 0x32CD32FF;
                break;
            case "LINEN":
                rgba = 0xFAF0E6FF;
                break;
            case "MAGENTA":
                rgba = 0xFF00FFFF;
                break;
            case "MAROON":
                rgba = 0xB03060FF;
                break;
            case "MEDIUMAQUAMARINE":
                rgba = 0x66CDAAFF;
                break;
            case "MEDIUMBLUE":
                rgba = 0x0000CDFF;
                break;
            case "MEDIUMORCHID":
                rgba = 0xBA55D3FF;
                break;
            case "MEDIUMPURPLE":
                rgba = 0x9370DBFF;
                break;
            case "MEDIUMSEAGREEN":
                rgba = 0x3CB371FF;
                break;
            case "MEDIUMSLATEBLUE":
                rgba = 0x7B68EEFF;
                break;
            case "MEDIUMSPRINGGREEN":
                rgba = 0x00FA9AFF;
                break;
            case "MEDIUMTURQUOISE":
                rgba = 0x48D1CCFF;
                break;
            case "MEDIUMVIOLETRED":
                rgba = 0xC71585FF;
                break;
            case "MIDNIGHTBLUE":
                rgba = 0x191970FF;
                break;
            case "MINTCREAM":
                rgba = 0xF5FFFAFF;
                break;
            case "MISTYROSE":
                rgba = 0xFFE4E1FF;
                break;
            case "MOCCASIN":
                rgba = 0xFFE4B5FF;
                break;
            case "NAVAJOWHITE":
                rgba = 0xFFDEADFF;
                break;
            case "NAVYBLUE":
                rgba = 0x000080FF;
                break;
            case "OLDLACE":
                rgba = 0xFDF5E6FF;
                break;
            case "OLIVE":
                rgba = 0x808000FF;
                break;
            case "OLIVEDRAB":
                rgba = 0x6B8E23FF;
                break;
            case "ORANGE":
                rgba = 0xFFA500FF;
                break;
            case "ORANGERED":
                rgba = 0xFF4500FF;
                break;
            case "ORCHID":
                rgba = 0xDA70D6FF;
                break;
            case "PALEGOLDENROD":
                rgba = 0xEEE8AAFF;
                break;
            case "PALEGREEN":
                rgba = 0x98FB98FF;
                break;
            case "PALETURQUOISE":
                rgba = 0xAFEEEEFF;
                break;
            case "PALEVIOLETRED":
                rgba = 0xDB7093FF;
                break;
            case "PAPAYAWHIP":
                rgba = 0xFFEFD5FF;
                break;
            case "PEACHPUFF":
                rgba = 0xFFDAB9FF;
                break;
            case "PERU":
                rgba = 0xCD853FFF;
                break;
            case "PINK":
                rgba = 0xFFC0CBFF;
                break;
            case "PLUM":
                rgba = 0xDDA0DDFF;
                break;
            case "POWDERBLUE":
                rgba = 0xB0E0E6FF;
                break;
            case "PURPLE":
                rgba = 0xA020F0FF;
                break;
            case "REBECCAPURPLE":
                rgba = 0x663399FF;
                break;
            case "RED":
                rgba = 0xFF0000FF;
                break;
            case "ROSYBROWN":
                rgba = 0xBC8F8FFF;
                break;
            case "ROYALBLUE":
                rgba = 0x4169E1FF;
                break;
            case "SADDLEBROWN":
                rgba = 0x8B4513FF;
                break;
            case "SALMON":
                rgba = 0xFA8072FF;
                break;
            case "SANDYBROWN":
                rgba = 0xF4A460FF;
                break;
            case "SEAGREEN":
                rgba = 0x2E8B57FF;
                break;
            case "SEASHELL":
                rgba = 0xFFF5EEFF;
                break;
            case "SIENNA":
                rgba = 0xA0522DFF;
                break;
            case "SILVER":
                rgba = 0xC0C0C0FF;
                break;
            case "SKYBLUE":
                rgba = 0x87CEEBFF;
                break;
            case "SLATEBLUE":
                rgba = 0x6A5ACDFF;
                break;
            case "SLATEGRAY":
                rgba = 0x708090FF;
                break;
            case "SNOW":
                rgba = 0xFFFAFAFF;
                break;
            case "SPRINGGREEN":
                rgba = 0x00FF7FFF;
                break;
            case "STEELBLUE":
                rgba = 0x4682B4FF;
                break;
            case "TAN":
                rgba = 0xD2B48CFF;
                break;
            case "TEAL":
                rgba = 0x008080FF;
                break;
            case "THISTLE":
                rgba = 0xD8BFD8FF;
                break;
            case "TOMATO":
                rgba = 0xFF6347FF;
                break;
            case "TRANSPARENT":
                rgba = 0xFFFFFF00;
                break;
            case "TURQUOISE":
                rgba = 0x40E0D0FF;
                break;
            case "VIOLET":
                rgba = 0xEE82EEFF;
                break;
            case "WEBGRAY":
                rgba = 0x808080FF;
                break;
            case "WEBGREEN":
                rgba = 0x008000FF;
                break;
            case "WEBMAROON":
                rgba = 0x800000FF;
                break;
            case "WEBPURPLE":
                rgba = 0x800080FF;
                break;
            case "WHEAT":
                rgba = 0xF5DEB3FF;
                break;
            case "WHITE":
                rgba = 0xFFFFFFFF;
                break;
            case "WHITESMOKE":
                rgba = 0xF5F5F5FF;
                break;
            case "YELLOW":
                rgba = 0xFFFF00FF;
                break;
            case "YELLOWGREEN":
                rgba = 0x9ACD32FF;
                break;
            default:
                color = default;
                return false;
        }

        color = new Color(rgba);
        return true;
    }

#pragma warning disable CS1591 // Missing XML comment for publicly visible type or member
    public static Color AliceBlue => new Color(0xF0F8FFFF);
    public static Color AntiqueWhite => new Color(0xFAEBD7FF);
    public static Color Aqua => new Color(0x00FFFFFF);
    public static Color Aquamarine => new Color(0x7FFFD4FF);
    public static Color Azure => new Color(0xF0FFFFFF);
    public static Color Beige => new Color(0xF5F5DCFF);
    public static Color Bisque => new Color(0xFFE4C4FF);
    public static Color Black => new Color(0x000000FF);
    public static Color BlanchedAlmond => new Color(0xFFEBCDFF);
    public static Color Blue => new Color(0x0000FFFF);
    public static Color BlueViolet => new Color(0x8A2BE2FF);
    public static Color Brown => new Color(0xA52A2AFF);
    public static Color Burlywood => new Color(0xDEB887FF);
    public static Color CadetBlue => new Color(0x5F9EA0FF);
    public static Color Chartreuse => new Color(0x7FFF00FF);
    public static Color Chocolate => new Color(0xD2691EFF);
    public static Color Coral => new Color(0xFF7F50FF);
    public static Color CornflowerBlue => new Color(0x6495EDFF);
    public static Color Cornsilk => new Color(0xFFF8DCFF);
    public static Color Crimson => new Color(0xDC143CFF);
    public static Color Cyan => new Color(0x00FFFFFF);
    public static Color DarkBlue => new Color(0x00008BFF);
    public static Color DarkCyan => new Color(0x008B8BFF);
    public static Color DarkGoldenrod => new Color(0xB8860BFF);
    public static Color DarkGray => new Color(0xA9A9A9FF);
    public static Color DarkGreen => new Color(0x006400FF);
    public static Color DarkKhaki => new Color(0xBDB76BFF);
    public static Color DarkMagenta => new Color(0x8B008BFF);
    public static Color DarkOliveGreen => new Color(0x556B2FFF);
    public static Color DarkOrange => new Color(0xFF8C00FF);
    public static Color DarkOrchid => new Color(0x9932CCFF);
    public static Color DarkRed => new Color(0x8B0000FF);
    public static Color DarkSalmon => new Color(0xE9967AFF);
    public static Color DarkSeaGreen => new Color(0x8FBC8FFF);
    public static Color DarkSlateBlue => new Color(0x483D8BFF);
    public static Color DarkSlateGray => new Color(0x2F4F4FFF);
    public static Color DarkTurquoise => new Color(0x00CED1FF);
    public static Color DarkViolet => new Color(0x9400D3FF);
    public static Color DeepPink => new Color(0xFF1493FF);
    public static Color DeepSkyBlue => new Color(0x00BFFFFF);
    public static Color DimGray => new Color(0x696969FF);
    public static Color DodgerBlue => new Color(0x1E90FFFF);
    public static Color Firebrick => new Color(0xB22222FF);
    public static Color FloralWhite => new Color(0xFFFAF0FF);
    public static Color ForestGreen => new Color(0x228B22FF);
    public static Color Fuchsia => new Color(0xFF00FFFF);
    public static Color Gainsboro => new Color(0xDCDCDCFF);
    public static Color GhostWhite => new Color(0xF8F8FFFF);
    public static Color Gold => new Color(0xFFD700FF);
    public static Color Goldenrod => new Color(0xDAA520FF);
    public static Color Gray => new Color(0xBEBEBEFF);
    public static Color Green => new Color(0x00FF00FF);
    public static Color GreenYellow => new Color(0xADFF2FFF);
    public static Color Honeydew => new Color(0xF0FFF0FF);
    public static Color HotPink => new Color(0xFF69B4FF);
    public static Color IndianRed => new Color(0xCD5C5CFF);
    public static Color Indigo => new Color(0x4B0082FF);
    public static Color Ivory => new Color(0xFFFFF0FF);
    public static Color Khaki => new Color(0xF0E68CFF);
    public static Color Lavender => new Color(0xE6E6FAFF);
    public static Color LavenderBlush => new Color(0xFFF0F5FF);
    public static Color LawnGreen => new Color(0x7CFC00FF);
    public static Color LemonChiffon => new Color(0xFFFACDFF);
    public static Color LightBlue => new Color(0xADD8E6FF);
    public static Color LightCoral => new Color(0xF08080FF);
    public static Color LightCyan => new Color(0xE0FFFFFF);
    public static Color LightGoldenrod => new Color(0xFAFAD2FF);
    public static Color LightGray => new Color(0xD3D3D3FF);
    public static Color LightGreen => new Color(0x90EE90FF);
    public static Color LightPink => new Color(0xFFB6C1FF);
    public static Color LightSalmon => new Color(0xFFA07AFF);
    public static Color LightSeaGreen => new Color(0x20B2AAFF);
    public static Color LightSkyBlue => new Color(0x87CEFAFF);
    public static Color LightSlateGray => new Color(0x778899FF);
    public static Color LightSteelBlue => new Color(0xB0C4DEFF);
    public static Color LightYellow => new Color(0xFFFFE0FF);
    public static Color Lime => new Color(0x00FF00FF);
    public static Color LimeGreen => new Color(0x32CD32FF);
    public static Color Linen => new Color(0xFAF0E6FF);
    public static Color Magenta => new Color(0xFF00FFFF);
    public static Color Maroon => new Color(0xB03060FF);
    public static Color MediumAquamarine => new Color(0x66CDAAFF);
    public static Color MediumBlue => new Color(0x0000CDFF);
    public static Color MediumOrchid => new Color(0xBA55D3FF);
    public static Color MediumPurple => new Color(0x9370DBFF);
    public static Color MediumSeaGreen => new Color(0x3CB371FF);
    public static Color MediumSlateBlue => new Color(0x7B68EEFF);
    public static Color MediumSpringGreen => new Color(0x00FA9AFF);
    public static Color MediumTurquoise => new Color(0x48D1CCFF);
    public static Color MediumVioletRed => new Color(0xC71585FF);
    public static Color MidnightBlue => new Color(0x191970FF);
    public static Color MintCream => new Color(0xF5FFFAFF);
    public static Color MistyRose => new Color(0xFFE4E1FF);
    public static Color Moccasin => new Color(0xFFE4B5FF);
    public static Color NavajoWhite => new Color(0xFFDEADFF);
    public static Color NavyBlue => new Color(0x000080FF);
    public static Color OldLace => new Color(0xFDF5E6FF);
    public static Color Olive => new Color(0x808000FF);
    public static Color OliveDrab => new Color(0x6B8E23FF);
    public static Color Orange => new Color(0xFFA500FF);
    public static Color OrangeRed => new Color(0xFF4500FF);
    public static Color Orchid => new Color(0xDA70D6FF);
    public static Color PaleGoldenrod => new Color(0xEEE8AAFF);
    public static Color PaleGreen => new Color(0x98FB98FF);
    public static Color PaleTurquoise => new Color(0xAFEEEEFF);
    public static Color PaleVioletRed => new Color(0xDB7093FF);
    public static Color PapayaWhip => new Color(0xFFEFD5FF);
    public static Color PeachPuff => new Color(0xFFDAB9FF);
    public static Color Peru => new Color(0xCD853FFF);
    public static Color Pink => new Color(0xFFC0CBFF);
    public static Color Plum => new Color(0xDDA0DDFF);
    public static Color PowderBlue => new Color(0xB0E0E6FF);
    public static Color Purple => new Color(0xA020F0FF);
    public static Color RebeccaPurple => new Color(0x663399FF);
    public static Color Red => new Color(0xFF0000FF);
    public static Color RosyBrown => new Color(0xBC8F8FFF);
    public static Color RoyalBlue => new Color(0x4169E1FF);
    public static Color SaddleBrown => new Color(0x8B4513FF);
    public static Color Salmon => new Color(0xFA8072FF);
    public static Color SandyBrown => new Color(0xF4A460FF);
    public static Color SeaGreen => new Color(0x2E8B57FF);
    public static Color Seashell => new Color(0xFFF5EEFF);
    public static Color Sienna => new Color(0xA0522DFF);
    public static Color Silver => new Color(0xC0C0C0FF);
    public static Color SkyBlue => new Color(0x87CEEBFF);
    public static Color SlateBlue => new Color(0x6A5ACDFF);
    public static Color SlateGray => new Color(0x708090FF);
    public static Color Snow => new Color(0xFFFAFAFF);
    public static Color SpringGreen => new Color(0x00FF7FFF);
    public static Color SteelBlue => new Color(0x4682B4FF);
    public static Color Tan => new Color(0xD2B48CFF);
    public static Color Teal => new Color(0x008080FF);
    public static Color Thistle => new Color(0xD8BFD8FF);
    public static Color Tomato => new Color(0xFF6347FF);
    public static Color Transparent => new Color(0xFFFFFF00);
    public static Color Turquoise => new Color(0x40E0D0FF);
    public static Color Violet => new Color(0xEE82EEFF);
    public static Color WebGray => new Color(0x808080FF);
    public static Color WebGreen => new Color(0x008000FF);
    public static Color WebMaroon => new Color(0x800000FF);
    public static Color WebPurple => new Color(0x800080FF);
    public static Color Wheat => new Color(0xF5DEB3FF);
    public static Color White => new Color(0xFFFFFFFF);
    public static Color WhiteSmoke => new Color(0xF5F5F5FF);
    public static Color Yellow => new Color(0xFFFF00FF);
    public static Color YellowGreen => new Color(0x9ACD32FF);
#pragma warning restore CS1591
}
