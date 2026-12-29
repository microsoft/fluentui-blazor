// ------------------------------------------------------------------------
// This file is licensed to you under the MIT License.
// ------------------------------------------------------------------------

namespace Microsoft.FluentUI.AspNetCore.Components;

/// <summary>
/// Event arguments for closing column header UI.
/// </summary>
public class ColumnHeaderUICloseEventArgs : EventArgs
{
    /// <summary>
    /// Gets or sets whether focus should be restored to the button that opened the header UI.
    /// </summary>
    public bool RestoreFocus { get; set; }
}
