// ------------------------------------------------------------------------
// This file is licensed to you under the MIT License.
// ------------------------------------------------------------------------

using System.Diagnostics.CodeAnalysis;
using System.Reflection.Metadata;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Microsoft.FluentUI.AspNetCore.Components;

/// <summary>
/// The FluentCheckbox component is used to render a checkbox input
/// </summary>
public partial class FluentCheckbox : FluentInputBase<bool>, IFluentComponentElementBase, ITooltipComponent
{
    private string AriaChecked => (_indeterminate, _checked) switch
    {
        (true, _) => "mixed",
        (_, true) => "true",
        _ => "false",
    };

    /// <summary>
    /// Initializes a new instance of <see cref="FluentCheckbox"/>.
    /// </summary>
    public FluentCheckbox(LibraryConfiguration configuration) : base(configuration)
    {
        LabelPosition = Components.LabelPosition.After;

        MessageCondition ??= CreateRequiredMessageCondition(() => !Value);
    }

    /// <inheritdoc />
    protected override string? StyleValue => DefaultStyleBuilder
        .AddStyle("width", Width)
        .Build();

    /// <summary>
    /// Gets or sets the width of the checkbox (e.g., <c>Width="300px"</c>).
    /// </summary>
    [Parameter]
    public string? Width { get; set; }

    /// <inheritdoc cref="IFluentComponentElementBase.Element" />
    [Parameter]
    public ElementReference Element { get; set; }

    /// <summary>
    /// Gets or sets the three-state value of the checkbox: <see langword="true"/> (checked), <see langword="false"/> (unchecked), or <see langword="null"/> (indeterminate).
    /// Used when <see cref="ThreeState"/> is enabled.
    /// </summary>
    [Parameter]
    public bool? CheckState { get; set; }

    /// <summary>
    /// Gets or sets the shape of the checkbox. See <see cref="CheckboxShape"/>
    /// The default value is `null`. Internally the component uses CheckboxShape.Square.
    /// </summary>
    [Parameter]
    public CheckboxShape? Shape { get; set; }

    /// <summary>
    /// Gets or sets the size of the checkbox. See <see cref="CheckboxSize"/>
    /// The default value is `null`. Internally the component uses CheckboxSize.Medium.
    /// </summary>
    [Parameter]
    public CheckboxSize? Size { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user can display the indeterminate state by clicking the CheckBox.
    /// </summary>
    /// <remarks>If this is not the case, the checkbox can be started in the indeterminate state, but the user cannot activate it with the mouse.</remarks>
    /// <value>true</value>
    [Parameter]
    public bool ShowIndeterminate { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the CheckBox will allow three check states rather than two.
    /// </summary>
    [Parameter]
    public bool ThreeState { get; set; }

    /// <summary>
    /// Gets or sets a value indicating the order of the three states of the CheckBox.
    /// <see langword="false"/> (by default), the order is Unchecked -> Checked -> Intermediate.
    /// <see langword="true"/>: the order is Unchecked -> Intermediate -> Checked.
    /// </summary>
    [Parameter]
    public bool ThreeStateOrderUncheckToIntermediate { get; set; }

    /// <summary>
    /// Action to be called when the CheckBox state changes.
    /// </summary>
    [Parameter]
    public EventCallback<bool?> CheckStateChanged { get; set; }

    /// <inheritdoc cref="ITooltipComponent.Tooltip" />
    [Parameter]
    public string? Tooltip { get; set; }

    /// <summary>
    /// The content to be rendered inside the checkbox component.
    /// This is similar to set the <c>Label</c> or <c>LabelTemplate</c> parameter.
    /// </summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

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

    /// <inheritdoc />
    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();
        await base.RenderTooltipAsync(Tooltip);

        if (ThreeState && CheckState.HasValue)
        {
            await SetValueChangedAsync(CheckState.Value);
        }
    }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender && await JSRuntime.TryInvokeFluentVoidAsync("Microsoft.FluentUI.Blazor.Utilities.Attributes.observeAttributeChange", Element, "checked", "boolean"))
        {
            await JSRuntime.TryInvokeFluentVoidAsync("Microsoft.FluentUI.Blazor.Utilities.Attributes.observeAttributeChange", Element, "indeterminate", "boolean", "", true);
        }

        await base.OnAfterRenderAsync(firstRender);
    }

    private bool _checked => ThreeState ? CheckState ?? Value : Value;

    private bool _indeterminate => ThreeState
        ? !CheckState.HasValue
        : !ShowIndeterminate && !CheckState.HasValue;

    private async Task SetValueChangedAsync(bool newValue)
    {
        if (Value == newValue)
        {
            return;
        }

        Value = newValue;

        if (ValueChanged.HasDelegate)
        {
            await ValueChanged.InvokeAsync(newValue);
        }
    }

    private async Task SetCheckStateChangedAsync(bool? newValue)
    {
        CheckState = newValue;

        await SetValueChangedAsync(newValue ?? false);

        if (CheckStateChanged.HasDelegate)
        {
            await CheckStateChanged.InvokeAsync(newValue);
        }

        EditContext?.NotifyFieldChanged(FieldIdentifier);
    }

    private async Task OnCheckChangedHandlerAsync(ChangeEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);

        if (IsUserInteractionDisabled)
        {
            return;
        }

        if (ThreeState)
        {
            if (_checked)
            {
                // Current Check
                if (ThreeStateOrderUncheckToIntermediate)
                {
                    await SetToUncheckedAsync();
                }
                else
                {
                    await SetToIndeterminateAsync();
                }
            }
            else if (_indeterminate)
            {
                // Current _indeterminate
                if (ThreeStateOrderUncheckToIntermediate)
                {
                    await SetToCheckedAsync();
                }
                else
                {
                    await SetToUncheckedAsync();
                }
            }
            else
            {
                // Current Uncheck
                if (ThreeStateOrderUncheckToIntermediate && ShowIndeterminate)
                {
                    await SetToIndeterminateAsync();
                }
                else
                {
                    await SetToCheckedAsync();
                }
            }
        }
        else
        {
            await SetCheckStateChangedAsync(!_checked);
        }
    }

    private async Task SetToIndeterminateAsync()
    {
        await SetCheckStateChangedAsync(ShowIndeterminate ? null : false);
    }

    private async Task SetToCheckedAsync()
    {
        await SetCheckStateChangedAsync(newValue: true);
    }

    private async Task SetToUncheckedAsync()
    {
        await SetCheckStateChangedAsync(newValue: false);
    }

    /// <summary>
    /// Parses a string to create the <see cref="Microsoft.AspNetCore.Components.Forms.InputBase{TValue}.Value"/>.
    /// </summary>
    /// <param name="value">The string value to be parsed.</param>
    /// <param name="result">The result to inject into the Value.</param>
    /// <param name="validationErrorMessage">If the value could not be parsed, provides a validation error message.</param>
    /// <returns>True if the value could be parsed; otherwise false.</returns>
    protected override bool TryParseValueFromString(string? value, [MaybeNullWhen(false)] out bool result, [NotNullWhen(false)] out string? validationErrorMessage)
    {
        // Overriding mandatory because the parent method is abstract and called via the OnChanged.
        // However, this method is not used in this component because we need to manage the CheckState.
        throw new NotSupportedException();
    }

    internal bool InternalTryParseValueFromString(string? value, [MaybeNullWhen(false)] out bool result, [NotNullWhen(false)] out string? validationErrorMessage)
    {
        return TryParseValueFromString(value, out result, out validationErrorMessage);
    }
}
