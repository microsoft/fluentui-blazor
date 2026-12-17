// ------------------------------------------------------------------------
// This file is licensed to you under the MIT License.
// ------------------------------------------------------------------------

using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.FluentUI.AspNetCore.Components.Localization;
using Microsoft.FluentUI.AspNetCore.Components.Utilities;
using Microsoft.JSInterop;

namespace Microsoft.FluentUI.AspNetCore.Components;

/// <summary>
/// Displays as many items as the available space allows, and lists the hidden items
/// in a popup that the user opens or closes by clicking or hovering over the overflow button.
/// In <see cref="OverflowTriggerMode.Manual"/> mode, the overflow button only raises <see cref="OnMoreClick"/>
/// and the popup is opened or closed by code.
/// </summary>
/// <typeparam name="TItem">The type of the source items.</typeparam>
public partial class FluentOverflowPopup<TItem> : FluentComponentBase
{
    private const string JsOverflowPopup = "Microsoft.FluentUI.Blazor.Components.OverflowPopup";

    private IReadOnlyList<TItem> _sourceItems = [];
    private IReadOnlyList<TItem> _overflowItems = [];
    private IReadOnlyList<OverflowItem> _renderedOverflowItems = [];
    private int[] _overflowIndices = [];
    private int _measuredOverflowCount;
    private bool _itemsWereSupplied;

    /// <summary />
    [DynamicDependency(nameof(OnOverflowChangedAsync))]
    [DynamicDependency(nameof(OnPopupToggledAsync))]
    [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(OverflowChangedEventArgs))]
    [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(DialogToggleEventArgs))]
    public FluentOverflowPopup(LibraryConfiguration configuration) : base(configuration)
    {
        Id = Identifier.NewId();
    }

    /// <summary>
    /// Gets or sets the content of the popup, displaying the <see cref="OverflowContext{TItem}.Items"/> elements.
    /// By default, the popup lists the text of each hidden item.
    /// </summary>
    [Parameter]
    public RenderFragment<OverflowContext<TItem>>? OverflowTemplate { get; set; }

    /// <summary>
    /// Gets or sets whether overflow items are visible immediately on load.
    /// Set to <see langword="false"/> to hide items until the component is fully loaded,
    /// preventing a flickering effect. Defaults to <see langword="true"/>.
    /// </summary>
    [Parameter]
    public bool VisibleOnLoad { get; set; } = true;

    /// <summary>
    /// Gets or sets the content of the overflow button.
    /// This content is rendered inside a native button: do not include interactive elements.
    /// By default, a badge displays the number of hidden items.
    /// The button's accessible name is provided automatically, including with a custom template.
    /// Customize it through the localizer using the <c>OverflowPopup_MoreButtonLabel</c> resource.
    /// </summary>
    [Parameter]
    public RenderFragment<OverflowContext<TItem>>? MoreTemplate { get; set; }

    /// <summary>
    /// Gets or sets the callback invoked when the overflow button is clicked or activated with the keyboard.
    /// The event arguments provide the mouse event, the <see cref="OverflowContext{TItem}"/>, and methods to open or close the popup.
    /// In <see cref="OverflowTriggerMode.Click"/> and <see cref="OverflowTriggerMode.MouseOver"/> modes, the popup is opened or closed by the browser.
    /// In <see cref="OverflowTriggerMode.Manual"/> mode, the popup is only opened or closed by code.
    /// </summary>
    [Parameter]
    public EventCallback<OverflowMoreClickEventArgs<TItem>> OnMoreClick { get; set; }

    /// <summary>
    /// Gets or sets the callback invoked when the popup is opened (<see langword="true"/>) or closed (<see langword="false"/>),
    /// whatever the cause: the overflow button, the Escape key, a click outside the popup, or code.
    /// </summary>
    [Parameter]
    public EventCallback<bool> OnPopupToggle { get; set; }

    /// <summary>
    /// Gets or sets how the overflow popup is opened and closed.
    /// Defaults to <see cref="OverflowTriggerMode.Click"/>.
    /// In <see cref="OverflowTriggerMode.MouseOver"/> mode, a short closing delay lets the mouse move
    /// between the button and the popup. It closes when the mouse leaves both (unless the focus is inside the popup),
    /// or when Escape is pressed.
    /// Clicking and keyboard activation remain available in both modes.
    /// In <see cref="OverflowTriggerMode.Manual"/> mode, the overflow button only raises <see cref="OnMoreClick"/>:
    /// use <see cref="ShowPopupAsync"/>, <see cref="HidePopupAsync"/> or <see cref="TogglePopupAsync"/> to open or close the popup.
    /// </summary>
    [Parameter]
    public OverflowTriggerMode TriggerMode { get; set; } = OverflowTriggerMode.Click;

    /// <summary>
    /// Gets or sets whether overflow changes are automatically synchronized with Blazor. Defaults to <see langword="true"/>.
    /// When <see langword="false"/>, JavaScript still updates the default presentation and an empty <c>target="count"</c> element,
    /// but C# state and custom templates only update when <see cref="OverflowContext{TItem}.RefreshAsync"/> is called explicitly.
    /// </summary>
    [Parameter]
    public bool OverflowSync { get; set; } = true;

    /// <summary>
    /// Gets or sets the orientation of the items flow.
    /// </summary>
    [Parameter]
    public Orientation Orientation { get; set; } = Orientation.Horizontal;

    /// <summary>
    /// Gets or sets the source items, in display order.
    /// </summary>
    [Parameter]
    public IEnumerable<TItem>? Items { get; set; }

    /// <summary>
    /// Gets or sets the maximum number of source items rendered for measurement when <see cref="Items"/> is supplied.
    /// Remaining source items are included in the typed overflow context without being rendered.
    /// Values less than or equal to zero are unlimited. Defaults to zero.
    /// </summary>
    [Parameter]
    public int MaxRenderedItems { get; set; }

    /// <summary>
    /// Gets or sets the CSS selector of direct children to include in overflow.
    /// Applies only when Items is not supplied. Null or empty selects all direct children.
    /// </summary>
    [Parameter]
    public string? Selector { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the item template. Each item must produce exactly one root HTML element.
    /// Used when <see cref="Items"/> is supplied.
    /// </summary>
    [Parameter]
    public RenderFragment<TItem>? ItemTemplate { get; set; }

    /// <summary>
    /// Gets or sets the text displayed by the default popup for the items not rendered (see <see cref="MaxRenderedItems"/>).
    /// Defaults to the string representation of each source item. Rendered items display their text content.
    /// </summary>
    [Parameter]
    public Func<TItem, string>? ItemText { get; set; }

    /// <summary>
    /// Event raised when overflow items change.
    /// Not raised when <see cref="OverflowSync"/> is <see langword="false"/>, including during an explicit context refresh.
    /// </summary>
    [Parameter]
    public EventCallback<IEnumerable<OverflowItem>> OnOverflowRaised { get; set; }

    /// <summary>
    /// Gets or sets direct child content, rendered once when Items is not supplied.
    /// </summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>
    /// Gets the rendered overflow records returned by the web component.
    /// Typed source items, including those omitted from the DOM, are available through the template context's Items.
    /// When <see cref="OverflowSync"/> is false, this is the last synchronized snapshot.
    /// </summary>
    public IReadOnlyList<OverflowItem> ItemsOverflow => _renderedOverflowItems;

    /// <summary>
    /// Gets the total number of overflowed items.
    /// When <see cref="OverflowSync"/> is false, this is the last synchronized snapshot.
    /// </summary>
    public int OverflowCount => Items is null ? _measuredOverflowCount : _overflowItems.Count;

    /// <summary>
    /// Gets the unique identifier associated to the more button ([Id]-more).
    /// </summary>
    public string IdMoreButton => $"{Id}-more";

    /// <summary>
    /// Obsolete: Overflow no longer requires the TooltipService.
    /// </summary>
    [Parameter]
    [Obsolete("UseTooltipService is no longer needed.")]
    public bool UseTooltipService { get; set; }

    /// <summary>
    /// Obsolete: Overflow recalculation is automatic.
    /// </summary>
    [Obsolete("Overflow recalculation is automatic.")]
    public Task RefreshAsync() => Task.CompletedTask;

    /// <summary>
    /// Refreshes the overflow context by retrieving the latest overflow state from the web component.
    /// Called by OverflowContext.RefreshAsync().
    /// </summary>
    internal async Task<OverflowContext<TItem>> RefreshContextAsync()
    {
        var state = await JSRuntime.InvokeAsync<OverflowChangedEventArgs>($"{JsOverflowPopup}.getOverflowState", Id);
        ApplyOverflowState(state);
        await InvokeAsync(StateHasChanged);
        return OverflowContext;
    }

    /// <summary>
    /// Opens the overflow popup. Nothing happens while no item overflows.
    /// Requires an interactive render mode.
    /// </summary>
    public async Task ShowPopupAsync()
    {
        await JSRuntime.InvokeVoidAsync($"{JsOverflowPopup}.showPopup", Id);
    }

    /// <summary>
    /// Closes the overflow popup.
    /// Requires an interactive render mode.
    /// </summary>
    public async Task HidePopupAsync()
    {
        await JSRuntime.InvokeVoidAsync($"{JsOverflowPopup}.hidePopup", Id);
    }

    /// <summary>
    /// Opens the overflow popup if it is closed, or closes it if it is opened.
    /// Requires an interactive render mode.
    /// </summary>
    public async Task TogglePopupAsync()
    {
        await JSRuntime.InvokeVoidAsync($"{JsOverflowPopup}.togglePopup", Id);
    }

    /// <summary />
    protected virtual string? ClassValue => DefaultClassBuilder
        .AddClass("fluent-overflow-popup")
        .Build();

    /// <summary />
    protected virtual string? StyleValue => DefaultStyleBuilder
        .Build();

    private string IdPopup => $"{Id}-popup";

    private int RenderedItemCount => MaxRenderedItems > 0 ? Math.Min(MaxRenderedItems, _sourceItems.Count) : _sourceItems.Count;

    private int PreOverflowCount => _sourceItems.Count - RenderedItemCount;

    // The web component replaces the "{0}" placeholder by the number of hidden items.
    private string HiddenItemsLabel => Localizer[LanguageResource.OverflowPopup_MoreButtonLabel, "{0}"];

    // Same announcement as FluentOverflow. The web component replaces the "{0}" placeholder by the number of hidden items.
    private string StatusLabel => Localizer[LanguageResource.Overflow_StatusItemCount, "{0}"];

    private OverflowContext<TItem> OverflowContext => new(_overflowItems, ItemsOverflow, OverflowCount, IdMoreButton, this);

    private EventCallback<OverflowChangedEventArgs> OverflowChangedHandler => OverflowSync
        ? EventCallback.Factory.Create<OverflowChangedEventArgs>(this, OnOverflowChangedAsync)
        : default;

    // Handlers are only attached when a callback is supplied, to avoid useless round trips to .NET.
    private EventCallback<MouseEventArgs> MoreClickHandler => OnMoreClick.HasDelegate
        ? EventCallback.Factory.Create<MouseEventArgs>(this, OnMoreClickAsync)
        : default;

    private EventCallback<DialogToggleEventArgs> PopupToggleHandler => OnPopupToggle.HasDelegate
        ? EventCallback.Factory.Create<DialogToggleEventArgs>(this, OnPopupToggledAsync)
        : default;

    private string? MoreButtonStyleValue => new StyleBuilder()
        .AddStyle("anchor-name", $"--{IdMoreButton}")
        .Build();

    private string? PopupStyleValue => new StyleBuilder()
        .AddStyle("position-anchor", $"--{IdMoreButton}")
        .Build();

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        var items = Items;
        if (items is null)
        {
            if (_itemsWereSupplied)
            {
                _sourceItems = [];
                _overflowItems = [];
                _renderedOverflowItems = [];
                _overflowIndices = [];
                _measuredOverflowCount = 0;
            }

            _itemsWereSupplied = false;
            return;
        }

        _itemsWereSupplied = true;
        _sourceItems = items.ToArray();
        _overflowIndices = _overflowIndices.Where(index => index < RenderedItemCount).ToArray();
        UpdateOverflowItems();
    }

    private void UpdateOverflowItems()
    {
        _overflowItems = _overflowIndices
            .Where(index => index >= 0 && index < RenderedItemCount)
            .Distinct()
            .Order()
            .Select(index => _sourceItems[index])
            .Concat(_sourceItems.Skip(RenderedItemCount))
            .ToArray();
    }

    private string GetItemText(TItem item) => ItemText is null ? $"{item}" : ItemText(item);

    private async Task OnOverflowChangedAsync(OverflowChangedEventArgs args)
    {
        if (!string.Equals(args.Id, Id, StringComparison.Ordinal))
        {
            return;
        }

        ApplyOverflowState(args);

        if (OnOverflowRaised.HasDelegate)
        {
            await OnOverflowRaised.InvokeAsync(ItemsOverflow);
        }

        await InvokeAsync(StateHasChanged);
    }

    private void ApplyOverflowState(OverflowChangedEventArgs args)
    {
        _renderedOverflowItems = args.Items?.Select(item => new OverflowItem
        {
            Id = item.Id,
            Text = item.Text,
            Index = item.Index,
        }).ToArray() ?? [];
        _measuredOverflowCount = Math.Max(0, args.OverflowCount);
        _overflowIndices = _renderedOverflowItems.Select(item => item.Index).ToArray();
        UpdateOverflowItems();
    }

    private async Task OnMoreClickAsync(MouseEventArgs args)
    {
        await OnMoreClick.InvokeAsync(new OverflowMoreClickEventArgs<TItem>(this, args, OverflowContext));
    }

    private async Task OnPopupToggledAsync(DialogToggleEventArgs args)
    {
        if (!string.Equals(args.Id, Id, StringComparison.Ordinal))
        {
            return;
        }

        var opened = string.Equals(args.NewState, "open", StringComparison.OrdinalIgnoreCase);
        await OnPopupToggle.InvokeAsync(opened);
    }
}
