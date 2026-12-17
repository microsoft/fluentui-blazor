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

    /// <summary>
    /// The overflow button does not open the popup: clicking it (or activating it with the keyboard) only raises
    /// <see cref="FluentOverflowPopup{TItem}.OnMoreClick"/>, so you can decide what to do, such as opening a dialog.
    /// Open or close the popup with <see cref="OverflowMoreClickEventArgs{TItem}.ShowPopupAsync"/>,
    /// <see cref="OverflowMoreClickEventArgs{TItem}.HidePopupAsync"/> or <see cref="OverflowMoreClickEventArgs{TItem}.TogglePopupAsync"/>.
    /// Requires an interactive render mode: without it, the button toggles the popup as in <see cref="Click"/> mode.
    /// </summary>
    [Description("manual")]
    Manual,
}
