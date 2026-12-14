// ------------------------------------------------------------------------
// This file is licensed to you under the MIT License.
// ------------------------------------------------------------------------

using Microsoft.AspNetCore.Components.Web;

namespace Microsoft.FluentUI.AspNetCore.Components;

/// <summary>
/// Provides data for the <see cref="FluentOverflowPopup{TItem}.OnMoreClick"/> event,
/// and methods to open or close the overflow popup.
/// </summary>
/// <typeparam name="TItem">The type of the source items.</typeparam>
public class OverflowMoreClickEventArgs<TItem> : EventArgs
{
    private readonly FluentOverflowPopup<TItem> _overflowPopup;

    /// <summary />
    internal OverflowMoreClickEventArgs(FluentOverflowPopup<TItem> overflowPopup, MouseEventArgs mouseEventArgs, OverflowContext<TItem> context)
    {
        _overflowPopup = overflowPopup;
        MouseEventArgs = mouseEventArgs;
        Context = context;
    }

    /// <summary>
    /// Gets the mouse event arguments of the click on the overflow button (e.g. pressed modifier keys).
    /// </summary>
    public MouseEventArgs MouseEventArgs { get; }

    /// <summary>
    /// Gets the overflowed items and the identifier of the overflow button.
    /// </summary>
    public OverflowContext<TItem> Context { get; }

    /// <summary>
    /// Opens the overflow popup.
    /// In <see cref="OverflowTriggerMode.Click"/> and <see cref="OverflowTriggerMode.MouseOver"/> modes,
    /// the browser has already toggled the popup when this event is raised: these methods are mainly useful
    /// in <see cref="OverflowTriggerMode.Manual"/> mode.
    /// </summary>
    public Task ShowPopupAsync() => _overflowPopup.ShowPopupAsync();

    /// <summary>
    /// Closes the overflow popup.
    /// </summary>
    public Task HidePopupAsync() => _overflowPopup.HidePopupAsync();

    /// <summary>
    /// Opens the overflow popup if it is closed, or closes it if it is opened.
    /// </summary>
    public Task TogglePopupAsync() => _overflowPopup.TogglePopupAsync();
}
