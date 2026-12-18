// ------------------------------------------------------------------------
// This file is licensed to you under the MIT License.
// ------------------------------------------------------------------------

using System.Globalization;
using Microsoft.FluentUI.AspNetCore.Components.ColorPicker;

namespace Microsoft.FluentUI.AspNetCore.Components;

/// <summary>
/// Computes a human-readable name (e.g. "dark red") from a hexadecimal color,
/// using its hue, saturation and brightness.
/// The words are in English by default and can be replaced to support other languages.
/// </summary>
/// <example>
/// <code>
/// var labels = new ColorPickerLabels { ColorRed = "rouge", ShadeDark = "foncé", Format = "{1} {0}" };
/// labels.GetLabel("#B61C1C"); // "rouge foncé"
/// </code>
/// </example>
public class ColorPickerLabels
{
    /// <summary>
    /// Gets or sets the format used to combine a shade and a hue,
    /// where <c>{0}</c> is the shade and <c>{1}</c> is the hue.
    /// Default is "{0} {1}" (e.g. "dark red").
    /// </summary>
    public string Format { get; set; } = "{0} {1}";

    /// <summary>Gets or sets the name of the red hue.</summary>
    public string ColorRed { get; set; } = "red";

    /// <summary>Gets or sets the name of the orange hue.</summary>
    public string ColorOrange { get; set; } = "orange";

    /// <summary>Gets or sets the name of the yellow hue.</summary>
    public string ColorYellow { get; set; } = "yellow";

    /// <summary>Gets or sets the name of the green hue.</summary>
    public string ColorGreen { get; set; } = "green";

    /// <summary>Gets or sets the name of the cyan hue.</summary>
    public string ColorCyan { get; set; } = "cyan";

    /// <summary>Gets or sets the name of the blue hue.</summary>
    public string ColorBlue { get; set; } = "blue";

    /// <summary>Gets or sets the name of the purple hue.</summary>
    public string ColorPurple { get; set; } = "purple";

    /// <summary>Gets or sets the name of the pink hue.</summary>
    public string ColorPink { get; set; } = "pink";

    /// <summary>Gets or sets the name of the brown color (dark orange or yellow).</summary>
    public string ColorBrown { get; set; } = "brown";

    /// <summary>Gets or sets the name of the white color.</summary>
    public string ColorWhite { get; set; } = "white";

    /// <summary>Gets or sets the name of the gray color.</summary>
    public string ColorGray { get; set; } = "gray";

    /// <summary>Gets or sets the name of the black color.</summary>
    public string ColorBlack { get; set; } = "black";

    /// <summary>Gets or sets the shade of a very light, low saturated color.</summary>
    public string ShadePale { get; set; } = "pale";

    /// <summary>Gets or sets the shade of a light color.</summary>
    public string ShadeLight { get; set; } = "light";

    /// <summary>Gets or sets the shade of a dark color.</summary>
    public string ShadeDark { get; set; } = "dark";

    /// <summary>Gets or sets the shade of a grayish color.</summary>
    public string ShadeMuted { get; set; } = "muted";

    /// <summary>
    /// Gets a human-readable name of the specified color (e.g. "#B61C1C" returns "dark red").
    /// </summary>
    /// <param name="hexColor">The hexadecimal color (e.g. "#FF0000").</param>
    /// <returns>The color name, or <paramref name="hexColor"/> when it is not a valid "#RRGGBB" color.</returns>
    public string GetLabel(string hexColor)
    {
        // Not a "#RRGGBB" color (e.g. "#F00", "red" or "rgb(255, 0, 0)"): returned as is.
        if (!ColorHelper.TryParseHexColor(hexColor, out _))
        {
            return hexColor;
        }

        var (hue, saturation, value) = HsvColor.FromHex(hexColor);

        // Achromatic colors: only the brightness matters.
        if (value < 0.15)
        {
            return ColorBlack;
        }

        if (saturation < 0.1)
        {
            return value switch
            {
                >= 0.95 => ColorWhite,
                >= 0.7 => Combine(ShadeLight, ColorGray),
                < 0.35 => Combine(ShadeDark, ColorGray),
                _ => ColorGray,
            };
        }

        // Dark orange and yellow are perceived as brown.
        if (hue is >= 15 and < 65 && value < 0.75 && saturation >= 0.3)
        {
            return value < 0.4 ? Combine(ShadeDark, ColorBrown) : ColorBrown;
        }

        var hueName = hue switch
        {
            < 15 or >= 345 => ColorRed,
            < 40 => ColorOrange,
            < 65 => ColorYellow,
            < 165 => ColorGreen,
            < 195 => ColorCyan,
            < 255 => ColorBlue,
            < 300 => ColorPurple,
            _ => ColorPink,
        };

        return (saturation, value) switch
        {
            ( < 0.3, >= 0.9) => Combine(ShadePale, hueName),
            ( < 0.6, >= 0.75) => Combine(ShadeLight, hueName),
            ( < 0.35, _) => Combine(ShadeMuted, hueName),
            (_, < 0.75) => Combine(ShadeDark, hueName),
            _ => hueName,
        };
    }

    /// <summary />
    private string Combine(string shade, string hue)
    {
        return string.Format(CultureInfo.CurrentCulture, Format, shade, hue);
    }
}
