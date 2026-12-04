// ------------------------------------------------------------------------
// This file is licensed to you under the MIT License.
// ------------------------------------------------------------------------

using System.Text.Json.Serialization;

namespace Microsoft.FluentUI.AspNetCore.Components;

/// <summary>
/// A stroke drawn on a <see cref="FluentInkCanvas"/>.
/// </summary>
public class InkStroke
{
    /// <summary>
    /// Gets or sets the unique identifier of the stroke.
    /// </summary>
    [JsonPropertyName("id")]
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    /// <summary>
    /// Gets or sets the tool used to draw the stroke (ballpoint, pencil or highlighter).
    /// </summary>
    [JsonPropertyName("tool")]
    public string Tool { get; set; } = "ballpoint";

    /// <summary>
    /// Gets or sets the color of the stroke, as any valid CSS color.
    /// </summary>
    [JsonPropertyName("color")]
    public string Color { get; set; } = "#000000";

    /// <summary>
    /// Gets or sets the width of the stroke, in pixels.
    /// </summary>
    [JsonPropertyName("width")]
    public double Width { get; set; } = 2;

    /// <summary>
    /// Gets or sets the points of the stroke.
    /// </summary>
    [JsonPropertyName("points")]
    public IList<InkPoint> Points { get; set; } = [];
}
