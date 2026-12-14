---
title: Overflow Popup
route: /OverflowPopup
icon: StackAdd
---

# Overflow Popup

The `FluentOverflowPopup<TItem>` component displays as many items as the available space allows.
When items no longer fit, a `+N` button shows how many are hidden. Clicking or tapping this button opens a popup with the hidden items.
The button is hidden when all items fit.

Items flow horizontally by default. Give the component a constrained width so overflow can occur.
For a vertical layout, set `Orientation="Orientation.Vertical"` and constrain the container's height.

The default button and popup also work with static server-side rendering (SSR), without an interactive render mode.

> [!NOTE] Since v5.2, this component replaces [FluentOverflow](/Overflow) to improve accessibility on desktop and mobile devices, with two main differences:
>
> 1. The overflow popup now opens on click or tap by default. To restore mouse-over opening, set `TriggerMode="OverflowTriggerMode.MouseOver"`.
> 2. `MoreTemplate` and `OverflowTemplate` must contain only the **content** of the button and popup, respectively, without adding a button or a tooltip/popover wrapper.
>
> For more details, see [Changes introduced with 5.2.0](#changes-introduced-with-520).

## Simple usage

Resize the container to hide some items, then click the `+N` badge to display the hidden items.
Click the badge again, press **Escape**, or click outside the popup to close it.

{{ OverflowPopupDefault }}

## Avoiding flicker on load

By default, items are visible immediately. Set `VisibleOnLoad="false"` to hide the component until
the available space has been measured, avoiding a brief display of items that will be hidden.
Resize the container, then refresh the page to compare this example with the one above.

{{ OverflowPopupVisibleOnLoad }}

## Mouse-over mode

Set `TriggerMode="OverflowTriggerMode.MouseOver"` to open the popup when the pointer enters the overflow button.
The popup stays open while the pointer is over the button or the popup. A short closing delay lets the user move between them.
It closes when the pointer leaves both (unless the focus is inside the popup), when **Escape** is pressed, or when the user clicks outside it.

Hover over the `+N` badge to display the hidden items.

{{ OverflowPopupTooltipExample }}

Clicking, tapping, and keyboard activation remain available in both modes, including in static SSR.
Use the default `OverflowTriggerMode.Click` for an explicit opening action, particularly on touch devices.

## Manual mode

Set `TriggerMode="OverflowTriggerMode.Manual"` to decide what happens when the user clicks the `+N` button,
for example to display the hidden items in a dialog box. The button no longer opens the popup:
it only raises `OnMoreClick`, whose `OverflowMoreClickEventArgs<TItem>` argument provides:

- `MouseEventArgs`: the mouse event of the click, for example the pressed modifier keys.
- `Context`: the `OverflowContext<TItem>`, with the hidden `Items` and their `OverflowCount`.
- `ShowPopupAsync()`, `HidePopupAsync()`, and `TogglePopupAsync()`: methods to open or close the popup.

The same methods are available on the component (using `@ref`), for example to open the popup from another button.
The popup does not open while no item is hidden.
Use `OnPopupToggle` to know when the popup is opened or closed, including when **Escape** or a click outside closes it.

This example displays the hidden items in a dialog box using `DialogService.ShowInfoAsync`.
Turn off the switch to open the popup instead.

{{ OverflowPopupManualExample }}

> [!NOTE] Manual mode requires an interactive render mode. Without it (static SSR, or before the component becomes interactive),
> the button toggles the popup as in `Click` mode.

## Data-bound items

Supply `Items` and an `ItemTemplate` to display a collection of objects. The template receives each object as `TItem`
and must produce exactly one root HTML element.
When `Items` is supplied, `ChildContent` and `Selector` are not used.

By default, all source items are rendered. To limit rendering for a large collection, set `MaxRenderedItems`.
For example, `MaxRenderedItems="20"` allows only the first 20 items to appear in the main layout.
The remaining items are always included among the hidden items, even if more space is available.

This example supplies 100 `ResourceUrl` objects. Its custom popup displays only the first 10 hidden objects
using `overflow.Items.Take(10)`; the button still counts all hidden items.

{{ OverflowPopupItemsExample }}

The default popup displays text only; it does not reproduce the original badges, links, or buttons.
For rendered hidden items, it uses their text content. For source items excluded by `MaxRenderedItems`,
it uses `ItemText`, or the string representation of the object if `ItemText` is not set.
Use an `OverflowTemplate` when hidden items need custom formatting or actions.

## Custom templates

`MoreTemplate` customizes the content of the overflow button, and `OverflowTemplate` the content of the popup.
The component handles opening, closing, and positioning; you do not need to add another button or popup.

Both templates receive an `OverflowContext<TItem>`:

- `Items`: all hidden source objects when `Items` is supplied, including those excluded by `MaxRenderedItems`.
- `ItemsOverflow`: records for rendered hidden items, with their `Text`, `Id`, and `Index`. Use these with `ChildContent`.
- `OverflowCount`: the total number of hidden items.
- `IdMoreButton`: the button identifier, which you can use to name popup content with `aria-labelledby`.

These values are updated after measurement in an interactive render mode. See the static SSR limitations below.
This example customizes the button content and displays the hidden labels as a named list.

{{ OverflowPopupCustomExample }}

> [!NOTE]
> The `MoreTemplate` content is rendered inside a native `<button>`: do not add interactive elements (buttons, links).
> The component provides the button's localized accessible name automatically, even when the template only contains an icon or a count such as `+3`.
> No additional visually hidden text is needed. Customize the name using the `OverflowPopup_MoreButtonLabel` resource.

## Dynamic items

Add or remove items in an interactive render mode to update the layout. Overflow is recalculated automatically.
Use `OnOverflowRaised` to react to changes in the rendered hidden items.
Use `OnMoreClick` to react to button activation. To decide yourself whether the popup opens, use the [Manual mode](#manual-mode).

{{ OverflowPopupDynamicItemsExample }}

## Selector-based overflow

With `ChildContent`, set `Selector=".overflow-item"` to choose which direct children can overflow.
Nonmatching children remain in the layout. Without a selector, all direct items are managed.
Set `behavior="fixed"` on an item to keep it visible at its full size.

{{ OverflowPopupSelectorExample }}

## Multiple items with ellipsis behavior

Set `behavior="ellipsis"` on a direct child to keep it in the layout while allowing its text to shrink with an ellipsis.
Unlike normal items, items with `fixed` or `ellipsis` behavior are not moved into the popup.
Ensure there is enough space for fixed items and the overflow button.

This example combines multiple items with ellipsis behavior and normal overflowed items.

{{ OverflowPopupMultipleFixedItemsExample }}

## Reducing Blazor exchanges

By default, `OverflowSync="true"` keeps the C# state synchronized after each overflow change.

Set `OverflowSync="false"` to let JavaScript update the default counter and popup without notifying Blazor
after each measurement. A custom `MoreTemplate` can use an **empty** `<span target="count"></span>` for its live count:
JavaScript owns this element's text, so do not put a Razor expression inside it.

{{ OverflowPopupManualSyncExample }}

Resize the container: the count and default popup update entirely in the browser, without an overflow notification to Blazor.
The button's accessible name and screen-reader announcements also remain managed by JavaScript.

When synchronization is disabled, C# properties, template contexts, and `OnMoreClick` contain the last synchronized state.
Neither custom templates nor callbacks automatically enable synchronization. `OnOverflowRaised` is not raised.
To retrieve the current hidden items when needed, explicitly refresh the context in `OnMoreClick`.
This example calls `RefreshAsync()` only when the button is clicked, then displays the hidden labels in a custom popup:

{{ OverflowPopupRefreshExample }}

`RefreshAsync()` updates that same context and the component's C# state in one interop call, without raising `OnOverflowRaised`.
It requires an interactive render mode. Button activation and popup toggle callbacks work independently of `OverflowSync`.
Set `OverflowSync` back to `true` to resume automatic synchronization, including the current state.

## Accessibility

- In all trigger modes, use **Tab** to reach the button and **Enter** or **Space** to activate it.
  **Escape** or a click outside the popup closes it.
- The button exposes its expanded state to assistive technologies. Its automatically provided accessible name includes the hidden count,
  for example *3 hidden items*, including with a custom `MoreTemplate`. Customize this label using the `OverflowPopup_MoreButtonLabel` resource.
- The default popup is a named list. In `Click` and `Manual` modes, opening it also announces the hidden item text to screen readers.
- Every change to the hidden count (items added or removed, resizing) is announced to screen readers,
  for example *Overflow item count:3*. Translate this message using the `Overflow_StatusItemCount` resource.
- With a custom `OverflowTemplate`, provide accessible popup content.
  Custom `OverflowTemplate` content is not automatically announced on opening.
  If you include links or buttons in the popup, ensure they can be reached and used with the keyboard.

## Static server-side rendering

- The default button count and popup content update automatically, and both trigger modes work without an interactive render mode.
- Custom templates do not receive updates for items hidden after measurement. Use an interactive render mode if your templates
  depend on `Items`, `ItemsOverflow`, or `OverflowCount` reflecting the available space.
- A custom `MoreTemplate` can display the live count in static SSR using `<span target="count"></span>`.
  The button's localized accessible name also updates automatically.
- `OnMoreClick`, `OnPopupToggle`, and `OnOverflowRaised` callbacks require an interactive render mode.
  In `Manual` mode without an interactive render mode, the button toggles the popup as in `Click` mode.

## Changes introduced with 5.2.0

- The popup opens on click by default. Set `TriggerMode="OverflowTriggerMode.MouseOver"` if you want hover opening.

- Remove buttons or links nested in `MoreTemplate`: it now customizes only the content of the provided button.
  
Examples:

**Before**

```csharp
<MoreTemplate>
  <FluentButton Appearance="ButtonAppearance.Subtle" Style="min-width: 32px; max-width:32px;">
      @($"+{context.ItemsOverflow.Count()}")
  </FluentButton>
</MoreTemplate>
```

**After**

```csharp
<MoreTemplate>
  <span aria-hidden="true" style="min-width: 32px; max-width:32px;">
    @($"+{context.ItemsOverflow.Count()}")
  </span>
</MoreTemplate>
```  

- Remove external tooltip or popover wrappers around `OverflowTemplate`, and any state used to open or close them.

- `ItemText` applies only to source items excluded by `MaxRenderedItems`. To customize all hidden items, use `OverflowTemplate`.

- `OnMoreClick` receives an `OverflowMoreClickEventArgs<TItem>` instead of a `MouseEventArgs`.
  Use `args.MouseEventArgs` to access the mouse event, and `args.Context` to access the hidden items.

- Remove calls to `RefreshAsync()` and `OverflowRaisedAsync(...)`, and the `UseTooltipService` parameter.
  Overflow recalculation is automatic.

## API FluentOverflowPopup

{{ API Type=FluentOverflowPopup }}
