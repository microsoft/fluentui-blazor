#pragma warning disable IDE0073

namespace Microsoft.FluentUI.AspNetCore.Components;

/// <summary>
/// Provides the complete typed overflow collection and its trigger identifier to templates.
/// </summary>
/// <typeparam name="TItem">The type of the source items.</typeparam>
public sealed class OverflowContext<TItem>
{
    private readonly FluentOverflowPopup<TItem>? _owner;

    internal OverflowContext(IReadOnlyList<TItem> items, IReadOnlyList<OverflowItem> itemsOverflow, int overflowCount, string idMoreButton, FluentOverflowPopup<TItem>? owner = null)
    {
        _owner = owner;
        Items = items;
        ItemsOverflow = itemsOverflow;
        OverflowCount = overflowCount;
        IdMoreButton = idMoreButton;
    }

    /// <summary>
    /// Gets all overflowed items in source order, including items not rendered for measurement.
    /// </summary>
    public IReadOnlyList<TItem> Items { get; private set; }

    /// <summary>
    /// Gets the rendered overflow records, preserving direct child content template support.
    /// </summary>
    public IReadOnlyList<OverflowItem> ItemsOverflow { get; private set; }

    /// <summary>
    /// Gets the total number of overflowed items.
    /// </summary>
    public int OverflowCount { get; private set; }

    /// <summary>
    /// Gets the identifier of the overflow trigger, suitable for anchoring a popup.
    /// </summary>
    public string IdMoreButton { get; }

    /// <summary>
    /// Updates this context and its component's C# state from the latest completed browser measurement.
    /// Use after disabling automatic synchronization with <see cref="FluentOverflowPopup{TItem}.OverflowSync"/>.
    /// Does not raise <see cref="FluentOverflowPopup{TItem}.OnOverflowRaised"/>. Requires an interactive render mode.
    /// </summary>
    public async Task RefreshAsync()
    {
        if (_owner is null)
        {
            throw new InvalidOperationException("Refreshing an overflow context is only supported by FluentOverflowPopup.");
        }

        var state = await _owner.RefreshContextAsync();
        Items = state.Items;
        ItemsOverflow = state.ItemsOverflow;
        OverflowCount = state.OverflowCount;
    }
}