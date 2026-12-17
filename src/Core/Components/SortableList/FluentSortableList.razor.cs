// ------------------------------------------------------------------------
// This file is licensed to you under the MIT License.
// ------------------------------------------------------------------------
using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Components;
using Microsoft.FluentUI.AspNetCore.Components.Localization;
using Microsoft.FluentUI.AspNetCore.Components.Utilities;
using Microsoft.JSInterop;

namespace Microsoft.FluentUI.AspNetCore.Components;

/// <summary>
/// A sortable list component that allows users to reorder items via drag-and-drop.
/// <typeparam name="TItem">The type of the items in the list.</typeparam>
/// </summary>
public partial class FluentSortableList<TItem> : FluentComponentBase
{
    private ElementReference? _element;
    private DotNetObjectReference<FluentSortableList<TItem>>? _selfReference;
    private string? _statusAnnouncement;

    /// <summary />
    public FluentSortableList(LibraryConfiguration configuration) : base(configuration)
    {
        Id = Identifier.NewId();
    }

    /// <summary />
    protected string? ClassValue => DefaultClassBuilder
        .AddClass("fluent-sortable-list")
        .Build();

    /// <summary />
    protected string? StyleValue => DefaultStyleBuilder
        .Build();

    /// <summary>
    /// Gets or sets the text used on `aria-label` attribute.
    /// </summary>
    [Parameter]
    public string? AriaLabel { get; set; }

    /// <summary>
    /// Gets or sets the template to be used to define each sortable item in the list.
    /// Use the @context parameter to access the item and its properties.
    /// </summary>
    [Parameter, EditorRequired]
    public RenderFragment<TItem>? ItemTemplate { get; set; }

    /// <summary>
    /// Gets or sets the list of items to be displayed in a sortable list.
    /// </summary>
    [Parameter, AllowNull]
    public IEnumerable<TItem>? Items { get; set; }

    /// <summary>
    /// Event callback for when the list is updated.
    /// </summary>
    [Parameter]
    public EventCallback<FluentSortableListEventArgs> OnUpdate { get; set; }

    /// <summary>
    /// Event callback for when an item is removed from the list.
    /// </summary>
    [Parameter]
    public EventCallback<FluentSortableListEventArgs> OnRemove { get; set; }

    /// <summary>
    /// Event callback for when an item is added to the list.
    /// </summary>
    [Parameter]
    public EventCallback<FluentSortableListEventArgs> OnAdd { get; set; }

    /// <summary>
    /// Event callback for when the list of items is updated.
    /// Supports bi-directional binding for the <see cref="Items"/> parameter.
    /// </summary>
    [Parameter]
    public EventCallback<IEnumerable<TItem>?> ItemsChanged { get; set; }

    /// <summary>
    /// Gets or sets the name of the Group used for dragging between lists. Set the group to the same value on every list to enable.
    /// </summary>
    [Parameter]
    public string? Group { get; set; }

    /// <summary>
    /// Gets or sets whether elements are cloned instead of moved when dragged to another list (e.g., <c>Clone="true"</c>).
    /// Requires <see cref="Group"/> to be set to the same value on both lists.
    /// </summary>
    [Parameter]
    public bool Clone { get; set; }

    /// <summary>
    /// Gets or sets whether it is possible to drop items into the current list from another list in the same group.
    /// Set to false to disable dropping from another list onto the current list.
    /// </summary>
    [Parameter]
    public bool Drop { get; set; } = true;

    /// <summary>
    /// Gets or sets whether sorting within this list is enabled. Default is <c>true</c>.
    /// Set to <c>false</c> to disable reordering within this list while still allowing cross-list drag-and-drop.
    /// </summary>
    [Parameter]
    public bool Sort { get; set; } = true;

    /// <summary>
    /// Gets or sets whether drag handles are used instead of dragging the whole item.
    /// When <c>true</c>, only elements with the CSS class <c>sortable-grab</c> can initiate a drag.
    /// </summary>
    [Parameter]
    public bool Handle { get; set; }

    /// <summary>
    /// Gets or sets the function to filter out elements that cannot be sorted or moved.
    /// </summary>
    [Parameter]
    public Func<TItem, bool>? ItemFilter { get; set; }

    /// <summary>
    /// Gets or sets whether to ignore the HTML5 DnD behaviour and force the fallback to kick in.
    /// </summary>
    [Parameter]
    public bool Fallback { get; set; } = false;

    private string? Filter => (Items?.Any(GetItemFiltered) ?? false) ? ".filtered" : string.Empty;

    /// <summary />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            _selfReference = DotNetObjectReference.Create(this);
            await JSRuntime.InvokeAsync<IJSObjectReference>("Microsoft.FluentUI.Blazor.Components.SortableList.Initialize", _element, Group, Clone ? "clone" : null, Drop, Sort, Handle ? ".sortable-grab" : null, Filter, Fallback, _selfReference);
        }
    }

    /// <summary />
    protected bool GetItemFiltered(TItem item)
    {
        if (ItemFilter != null)
        {
            return ItemFilter(item);
        }

        return false;
    }

    /// <summary>
    /// Invoked from JavaScript to get an item at a specific index.
    /// </summary>
    [JSInvokable]
    public TItem? GetItemJS(int index)
    {
        return Items != null && index >= 0 && index < Items.Count() ? Items.ElementAt(index) : default;
    }

    /// <summary>
    /// Invoked from JavaScript when an item is grabbed or released with the keyboard.
    /// </summary>
    [JSInvokable]
    public void OnGrabJS(int index, bool grabbed)
    {
        _statusAnnouncement = Localizer[
            grabbed ? LanguageResource.SortableList_ItemGrabbed : LanguageResource.SortableList_ItemDropped,
            index + 1,
            Items?.Count() ?? 0];
        StateHasChanged();
    }

    /// <summary>
    /// Invoked from JavaScript when an item is updated.
    /// </summary>
    [JSInvokable]
    public async Task OnUpdateJSAsync(int oldIndex, int newIndex, string fromListId, string toListId)
    {
        if (string.Equals(fromListId, toListId, StringComparison.OrdinalIgnoreCase) && Items != null)
        {
            var list = Items.ToList();
            var item = list[oldIndex];
            list.RemoveAt(oldIndex);
            list.Insert(newIndex, item);
            Items = list;
            _statusAnnouncement = Localizer[LanguageResource.SortableList_ItemMoved, newIndex + 1, list.Count];
            if (ItemsChanged.HasDelegate)
            {
                await ItemsChanged.InvokeAsync(Items);
            }
        }

        if (OnUpdate.HasDelegate)
        {
            await OnUpdate.InvokeAsync(new FluentSortableListEventArgs(oldIndex, newIndex, fromListId, toListId));
        }

        await InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// Invoked from JavaScript when an item is added to the list.
    /// </summary>
    [JSInvokable]
    public async Task OnAddJSAsync(int oldIndex, int newIndex, string fromListId, string toListId, TItem? item)
    {
        if (item is not null && Items is not null)
        {
            var list = Items.ToList();
            list.Insert(newIndex, item);
            Items = list;
            _statusAnnouncement = Localizer[LanguageResource.SortableList_ItemAdded, newIndex + 1, list.Count];
            if (ItemsChanged.HasDelegate)
            {
                await ItemsChanged.InvokeAsync(Items);
            }
        }

        if (OnAdd.HasDelegate)
        {
            await OnAdd.InvokeAsync(new FluentSortableListEventArgs(oldIndex, newIndex, fromListId, toListId));
        }

        await InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// Invoked from JavaScript when an item is removed.
    /// </summary>
    [JSInvokable]
    public async Task OnRemoveJSAsync(int oldIndex, int newIndex, string fromListId, string toListId, string? pullMode)
    {
        if (Items != null && !string.Equals(pullMode, "clone", StringComparison.OrdinalIgnoreCase))
        {
            var list = Items.ToList();
            list.RemoveAt(oldIndex);
            Items = list;
            _statusAnnouncement = null;
            if (ItemsChanged.HasDelegate)
            {
                await ItemsChanged.InvokeAsync(Items);
            }
        }

        if (OnRemove.HasDelegate)
        {
            await OnRemove.InvokeAsync(new FluentSortableListEventArgs(oldIndex, newIndex, fromListId, toListId));
        }

        await InvokeAsync(StateHasChanged);
    }

    /// <inheritdoc />
    protected override async ValueTask DisposeAsync(IJSObjectReference jsModule)
    {
        await jsModule.InvokeVoidAsync("stop");
        _selfReference?.Dispose();
    }
}
