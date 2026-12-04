// ------------------------------------------------------------------------
// This file is licensed to you under the MIT License.
// ------------------------------------------------------------------------

using System.ComponentModel;

namespace Microsoft.FluentUI.AspNetCore.Components;

/// <summary>
/// The placement of the flyout shown by a <see cref="FluentInkToolbar"/> tool button.
/// </summary>
public enum InkToolbarFlyoutPlacement
{
    /// <summary>
    /// The placement follows the orientation of the toolbar.
    /// </summary>
    [Description("auto")]
    Auto,

    /// <summary>
    /// The flyout is shown above the button.
    /// </summary>
    [Description("top")]
    Top,

    /// <summary>
    /// The flyout is shown below the button.
    /// </summary>
    [Description("bottom")]
    Bottom,

    /// <summary>
    /// The flyout is shown to the left of the button.
    /// </summary>
    [Description("left")]
    Left,

    /// <summary>
    /// The flyout is shown to the right of the button.
    /// </summary>
    [Description("right")]
    Right,
}
