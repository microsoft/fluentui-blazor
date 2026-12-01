// ------------------------------------------------------------------------
// This file is licensed to you under the MIT License.
// ------------------------------------------------------------------------

using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.FluentUI.AspNetCore.Components.Extensions;
using Microsoft.FluentUI.AspNetCore.Components.Utilities;

namespace Microsoft.FluentUI.AspNetCore.Components;

/// <summary>
/// FluentSlider component, a slider control that allows users to select from a range of values.    
/// </summary>
/// <typeparam name="TValue"></typeparam>
public partial class FluentSlider<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] TValue> : FluentInputBase<TValue>, ITooltipComponent, IFluentComponentElementBase
    where TValue : struct, IComparable<TValue>
{
    private readonly Debounce _debounce = new();

    /// <inheritdoc cref="IFluentComponentElementBase.Element" />
    [Parameter]
    public ElementReference Element { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="FluentSlider{TValue}"/> class.
    /// </summary>
    /// <exception cref="InvalidOperationException"></exception>
    public FluentSlider(LibraryConfiguration configuration) : base(configuration)
    {
        if (typeof(TValue) != typeof(byte) &&
            typeof(TValue) != typeof(sbyte) &&
            typeof(TValue) != typeof(short) &&
            typeof(TValue) != typeof(ushort) &&
            typeof(TValue) != typeof(int) &&
            typeof(TValue) != typeof(uint) &&
            typeof(TValue) != typeof(long) &&
            typeof(TValue) != typeof(ulong) &&
            typeof(TValue) != typeof(float) &&
            typeof(TValue) != typeof(double) &&
            typeof(TValue) != typeof(decimal))
        {
            throw new InvalidOperationException("FluentSlider only supports numeric types.");
        }
    }

    /// <inheritdoc />
    protected override string? StyleValue => DefaultStyleBuilder
        .AddStyle("width", Width)
        .Build();

    /// <summary>
    /// Gets or sets the width of the slider (e.g., <c>Width="300px"</c>).
    /// </summary>
    [Parameter]
    public string? Width { get; set; }

    /// <summary>
    /// Gets or sets the size for the slider.
    /// </summary>
    [Parameter]
    public SliderSize? Size { get; set; }

    /// <summary>
    /// Gets or sets the slider's minimum value (e.g., <c>Min="0"</c>). Default is 0.
    /// See also <see cref="Max"/>.
    /// </summary>
    [Parameter]
    public TValue? Min { get; set; }

    /// <summary>
    /// Gets or sets the slider's maximum value (e.g., <c>Max="100"</c>). Default is 100.
    /// See also <see cref="Min"/>.
    /// </summary>
    [Parameter]
    public TValue? Max { get; set; }

    /// <summary>
    /// Gets or sets the slider's step value. Default is 1.
    /// </summary>
    [Parameter]
    public TValue? Step { get; set; }

    /// <summary>
    /// Gets or sets the orientation of the component.
    /// Default is <see cref="Orientation.Horizontal"/>.
    /// </summary>
    [Parameter]
    public Orientation Orientation { get; set; }

    /// <summary>
    /// Gets or sets the content to be rendered inside the component.
    /// If you add content that is NOT part of `slot="@FluentSlot.Thumb"` section, it will be ignored.
    /// </summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    /// <inheritdoc cref="ITooltipComponent.Tooltip" />
    [Parameter]
    public string? Tooltip { get; set; }

    /// <summary>
    /// Gets or sets the delay, in milliseconds, before raising the change event (e.g., <c>ImmediateDelay="100"</c>).
    /// </summary>
    [Parameter]
    public ushort ImmediateDelay { get; set; } = 60;

    /// <summary />
    protected override async Task OnInitializedAsync()
    {
        await base.RenderTooltipAsync(Tooltip);
    }

    /// <inheritdoc cref="ComponentBase.OnAfterRenderAsync(bool)" />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            await JSRuntime.TryInvokeFluentVoidAsync(
                "Microsoft.FluentUI.Blazor.Utilities.Attributes.syncAttributeFromProperty",
                Element,
                "aria-valuenow",
                "value",
                new[] { "input", "change" });
        }

        await base.OnAfterRenderAsync(firstRender);
    }

    /// <summary>
    /// Formats the value as a string. Derived classes can override this to determine the formatting used for <c>CurrentValueAsString</c>.
    /// </summary>
    /// <param name = "value">The value to format.</param>
    /// <returns>A string representation of the value.</returns>
    protected override string? FormatValueAsString(TValue value)
    {
        return Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Handler for the OnFocus event.
    /// </summary>
    /// <param name="e"></param>
    /// <returns></returns>
    protected virtual Task FocusOutHandlerAsync(FocusEventArgs e)
    {
        FocusLost = true;
        return Task.CompletedTask;
    }

    /// <summary />
    protected override Task ChangeHandlerAsync(ChangeEventArgs e)
    {
        return _debounce.RunAsync(ImmediateDelay, () =>
        {
            return base.ChangeHandlerAsync(e);
        });
    }

    /// <summary>
    /// Parses a string to create the <see cref="Microsoft.AspNetCore.Components.Forms.InputBase{TValue}.Value"/>.
    /// </summary>
    /// <param name="value">The string value to be parsed.</param>
    /// <param name="result">The result to inject into the Value.</param>
    /// <param name="validationErrorMessage">If the value could not be parsed, provides a validation error message.</param>
    /// <returns>True if the value could be parsed; otherwise false.</returns>
    protected override bool TryParseValueFromString(string? value, [MaybeNullWhen(false)] out TValue result, [NotNullWhen(false)] out string? validationErrorMessage)
    {
        return this.TryParseSelectableValueFromString(value, out result, out validationErrorMessage);
    }

    // Only for Unit Tests
    internal string? FormatValueAsStringOrNull(TValue? value)
    {
        return value is null ? null : FormatValueAsString(value.Value);
    }
}
