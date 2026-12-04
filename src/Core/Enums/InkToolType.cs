// ------------------------------------------------------------------------
// This file is licensed to you under the MIT License.
// ------------------------------------------------------------------------

using System.ComponentModel;

namespace Microsoft.FluentUI.AspNetCore.Components;

/// <summary>
/// The drawing tools available in a <see cref="FluentInkToolbar"/>.
/// </summary>
public enum InkToolType
{
    /// <summary>
    /// A ballpoint pen, drawing solid strokes.
    /// </summary>
    [Description("ballpoint")]
    BallpointPen,

    /// <summary>
    /// A pencil, drawing semi-transparent strokes.
    /// </summary>
    [Description("pencil")]
    Pencil,

    /// <summary>
    /// A highlighter, drawing wide translucent strokes.
    /// </summary>
    [Description("highlighter")]
    Highlighter,

    /// <summary>
    /// An eraser, removing the strokes it touches.
    /// </summary>
    [Description("eraser")]
    Eraser,
}
