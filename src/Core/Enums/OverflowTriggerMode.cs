// ------------------------------------------------------------------------
// This file is licensed to you under the MIT License.
// ------------------------------------------------------------------------

using System.ComponentModel;

namespace Microsoft.FluentUI.AspNetCore.Components;

/// <summary>
/// Specifies how the overflow popup is opened and closed.
/// </summary>
public enum OverflowTriggerMode
{
    /// <summary>
    /// The popup is toggled by clicking the overflow button.
    /// </summary>
    [Description("click")]
    Click,

    /// <summary>
    /// The popup opens when the mouse enters the overflow button and stays open while moving into its content.
    /// It closes after a short delay when the mouse leaves both the button and the popup (unless the focus is inside the popup),
    /// or when Escape is pressed.
    /// Clicking and keyboard activation remain available.
    /// </summary>
    [Description("mouseover")]
    MouseOver,
}
