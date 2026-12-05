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
    /// The popup opens when the mouse enters the overflow button and closes when it leaves.
    /// Clicking and keyboard activation remain available.
    /// </summary>
    [Description("mouseover")]
    MouseOver,
}
