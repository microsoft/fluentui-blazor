// ------------------------------------------------------------------------
// This file is licensed to you under the MIT License.
// ------------------------------------------------------------------------

using System.ComponentModel;

namespace Microsoft.FluentUI.AspNetCore.Components;

/// <summary>
/// The input devices that can be used to draw on a <see cref="FluentInkCanvas"/>.
/// </summary>
[Flags]
public enum InkInputDevices
{
    /// <summary>
    /// No input device is accepted.
    /// </summary>
    [Description("none")]
    None = 0,

    /// <summary>
    /// Pen input is accepted.
    /// </summary>
    [Description("pen")]
    Pen = 1,

    /// <summary>
    /// Mouse input is accepted.
    /// </summary>
    [Description("mouse")]
    Mouse = 2,

    /// <summary>
    /// Touch input is accepted.
    /// </summary>
    [Description("touch")]
    Touch = 4,

    /// <summary>
    /// Pen, mouse and touch input are accepted.
    /// </summary>
    [Description("all")]
    All = Pen | Mouse | Touch,
}
