// ------------------------------------------------------------------------
// This file is licensed to you under the MIT License.
// ------------------------------------------------------------------------

using Microsoft.AspNetCore.Components;
using Microsoft.FluentUI.AspNetCore.Components.ColorPicker;
using Microsoft.FluentUI.AspNetCore.Components.Utilities;
using Microsoft.JSInterop;

namespace Microsoft.FluentUI.AspNetCore.Components;

/// <summary>
/// The ColorPicker component is used to select a color from a palette.
/// </summary>
public partial class FluentColorPicker : FluentComponentBase
{
    private static readonly ColorPickerLabels DefaultColorLabels = new();

    private bool _isHsvInitialized;
    private HsvColor _hsv = HsvColor.Default;
    private DotNetObjectReference<FluentColorPicker>? _dotNetHelper;
    private string? _highlightedColor;

    /// <summary />
    public FluentColorPicker(LibraryConfiguration configuration) : base(configuration)
    {
        Id = Identifier.NewId();
    }

    /// <summary />
    protected string? ClassValue => DefaultClassBuilder
        .AddClass("fluent-color-picker")
        .Build();

    /// <summary />
    protected string? StyleValue => DefaultStyleBuilder
        .AddStyle("width", Width, when: Width is not null)
        .AddStyle("height", Height, when: Height is not null)

        // ColorPickerView.SwatchPalette
        .AddStyle("width", "calc(19 * 20px)", when: Width is null && View == ColorPickerView.SwatchPalette && Orientation == Orientation.Horizontal)
        .AddStyle("width", "calc(10 * 20px)", when: Width is null && View == ColorPickerView.SwatchPalette && Orientation == Orientation.Vertical)
        .AddStyle("height", "calc(10 * 20px)", when: Height is null && View == ColorPickerView.SwatchPalette && Orientation == Orientation.Horizontal)
        .AddStyle("height", "calc(19 * 20px)", when: Height is null && View == ColorPickerView.SwatchPalette && Orientation == Orientation.Vertical)

        // ColorPickerView.ColorWheel
        .AddStyle("width", "300px", when: Width is null && View == ColorPickerView.ColorWheel)
        .AddStyle("height", "260px", when: Height is null && View == ColorPickerView.ColorWheel)

        // ColorPickerView.HsvSquare
        .AddStyle("width", "300px", when: Width is null && View == ColorPickerView.HsvSquare)
        .AddStyle("height", "200px", when: Height is null && View == ColorPickerView.HsvSquare)
        .Build();

    /// <summary>
    /// Gets or sets the view of the color picker.
    /// </summary>
    [Parameter]
    public ColorPickerView View { get; set; } = ColorPickerView.SwatchPalette;

    /// <summary>
    /// Gets or sets the orientation of the color items in the swatch palette view.
    /// Default is <see cref="Orientation.Horizontal"/>.
    /// </summary>
    [Parameter]
    public Orientation Orientation { get; set; } = Orientation.Horizontal;

    /// <summary>
    /// Gets or sets the width of the color picker.
    /// </summary>
    [Parameter]
    public string? Width { get; set; }

    /// <summary>
    /// Gets or sets the height of the color picker.
    /// </summary>
    [Parameter]
    public string? Height { get; set; }

    /// <summary>
    /// Gets or sets the currently selected color.
    /// </summary>
    [Parameter]
    public string? SelectedColor { get; set; }

    /// <summary>
    /// Gets or sets the callback that is invoked when the selected color changes.
    /// </summary>
    [Parameter]
    public EventCallback<string> SelectedColorChanged { get; set; }

    /// <summary>
    /// Gets or sets the custom color palette to display in the Swatch or ColorWheel view.
    /// If not set, the default palette will be used.
    /// The palette should contain hex color strings (e.g. "#FF0000").
    /// </summary>
    [Parameter]
    public IReadOnlyList<string>? Palette { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to find the closest color in the palette
    /// when the <see cref="SelectedColor"/> does not exactly match any palette color.
    /// When enabled, the closest matching color will be highlighted in the picker.
    /// Default is true.
    /// </summary>
    [Parameter]
    public bool FindClosestColor { get; set; } = true;

    /// <summary>
    /// Gets or sets the function returning the accessible name of a color (announced by screen readers)
    /// in the Swatch or ColorWheel view. It receives the hex color (e.g. "#B61C1C").
    /// If not set, an English name is computed by <see cref="ColorPickerLabels.GetLabel(string)"/> (e.g. "dark red").
    /// To localize the names, set the words of a <see cref="ColorPickerLabels"/> instance and use its <c>GetLabel</c> method.
    /// </summary>
    [Parameter]
    public Func<string, string>? ColorLabel { get; set; }

    private async Task ColorSelectHandlerAsync(string color)
    {
        if (!string.Equals(SelectedColor, color, StringComparison.OrdinalIgnoreCase))
        {
            SelectedColor = color;

            if (SelectedColorChanged.HasDelegate)
            {
                await SelectedColorChanged.InvokeAsync(color);
            }
        }
    }

    /// <summary>
    /// Determines whether the specified color is the currently selected color.
    /// When <see cref="FindClosestColor"/> is enabled and the selected color is not in the palette,
    /// the closest matching color will be highlighted instead.
    /// </summary>
    private bool IsSelectedColor(string color)
    {
        if (_highlightedColor is not null)
        {
            return string.Equals(_highlightedColor, color, StringComparison.OrdinalIgnoreCase);
        }

        return string.Equals(SelectedColor, color, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Gets the only color reachable with the Tab key (roving tabindex):
    /// the selected color, or the first color when none is selected.
    /// </summary>
    private string GetTabStopColor(IReadOnlyList<string> colors)
    {
        return colors.FirstOrDefault(IsSelectedColor) ?? colors[0];
    }

    /// <summary>
    /// Gets the accessible name of the specified color.
    /// </summary>
    private string GetColorLabel(string color)
    {
        return ColorLabel is null ? DefaultColorLabels.GetLabel(color) : ColorLabel(color);
    }

    /// <summary />
    public override Task SetParametersAsync(ParameterView parameters)
    {
        var view = SetParameters_ResolveView(parameters);

        SetParameters_ValidatePalette(parameters, view);
        SetParameters_UpdateHsvFromSelectedColor(parameters, view);
        SetParameters_UpdateHighlightedColor(parameters, view);

        return base.SetParametersAsync(parameters);
    }

    /// <summary>
    /// Returns the effective <see cref="ColorPickerView"/> for the incoming parameter set
    /// and resets the HSV initialization flag when the view parameter is not explicitly provided.
    /// </summary>
    private ColorPickerView SetParameters_ResolveView(ParameterView parameters)
    {
        if (parameters.TryGetValue<ColorPickerView>(nameof(View), out var view))
        {
            return view;
        }

        _isHsvInitialized = false;
        return View;
    }

    /// <summary>
    /// Ensures the supplied <see cref="Palette"/> contains enough colors for the target view.
    /// </summary>
    private static void SetParameters_ValidatePalette(ParameterView parameters, ColorPickerView view)
    {
        if (!parameters.TryGetValue<IReadOnlyList<string>>(nameof(Palette), out var palette) || palette is null)
        {
            return;
        }

        var requiredCount = view switch
        {
            ColorPickerView.SwatchPalette => 190,
            ColorPickerView.ColorWheel => 127,
            _ => 0,
        };

        if (requiredCount > 0 && palette.Count < requiredCount)
        {
            throw new ArgumentException($"The Palette must contain at least {requiredCount} colors for the {view} view, but only {palette.Count} were provided.");
        }
    }

    /// <summary>
    /// Updates the cached HSV color when the HSV square view receives a new <see cref="SelectedColor"/>.
    /// </summary>
    private void SetParameters_UpdateHsvFromSelectedColor(ParameterView parameters, ColorPickerView view)
    {
        if (view != ColorPickerView.HsvSquare)
        {
            return;
        }

        if (!parameters.TryGetValue<string>(nameof(SelectedColor), out var selectedColor)
            || string.IsNullOrEmpty(selectedColor)
            || string.Equals(selectedColor, SelectedColor, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        _isHsvInitialized = false;
        _hsv = HsvColor.FromHex(selectedColor);
    }

    /// <summary>
    /// Computes the closest palette color highlight when <see cref="FindClosestColor"/> is enabled.
    /// </summary>
    private void SetParameters_UpdateHighlightedColor(ParameterView parameters, ColorPickerView view)
    {
        var findClosest = parameters.TryGetValue<bool>(nameof(FindClosestColor), out var findClosestParam)
            ? findClosestParam
            : FindClosestColor;

        var selected = parameters.TryGetValue<string>(nameof(SelectedColor), out var selectedParam)
            ? selectedParam
            : SelectedColor;

        if (!findClosest || string.IsNullOrEmpty(selected) || view == ColorPickerView.HsvSquare)
        {
            _highlightedColor = null;
            return;
        }

        var palette = parameters.TryGetValue<IReadOnlyList<string>>(nameof(Palette), out var paletteParam)
            ? paletteParam
            : Palette;

        var colors = palette ?? (view == ColorPickerView.ColorWheel
            ? DefaultColors.WheelColors
            : DefaultColors.SwatchColors);

        _highlightedColor = ColorHelper.FindClosestColor(selected, colors);
    }

    /// <summary />
    protected override Task OnAfterRenderAsync(bool firstRender)
    {
        if (View == ColorPickerView.HsvSquare)
        {
            return InitializeHsvAsync();
        }

        return Task.CompletedTask;
    }

    /// <summary>
    /// Initializes the HSV color picker by invoking the JavaScript component and passing the current HSV values.
    /// </summary>
    internal async Task InitializeHsvAsync(bool force = false)
    {
        if (_isHsvInitialized && !force)
        {
            return;
        }

        _isHsvInitialized = true;

        _dotNetHelper ??= DotNetObjectReference.Create(this);
        await JSRuntime.InvokeVoidAsync("Microsoft.FluentUI.Blazor.Components.ColorPicker.Initialize", _dotNetHelper, Id, _hsv.Hue, _hsv.Saturation, _hsv.Value);
    }

    /// <summary>
    /// Called by JavaScript when the user selects a color in the HSV picker.
    /// </summary>
    [JSInvokable("FluentColorPicker.ColorChangedAsync")]
    public async Task HsvColorChangedAsync(string hexColor)
    {
        SelectedColor = hexColor;

        if (SelectedColorChanged.HasDelegate)
        {
            await SelectedColorChanged.InvokeAsync(hexColor);
        }

        await InvokeAsync(StateHasChanged);
    }

    /// <inheritdoc />
    protected override async ValueTask DisposeAsync(IJSObjectReference jsModule)
    {
        await JSModule.ObjectReference.InvokeFluentVoidAsync("Microsoft.FluentUI.Blazor.Components.ColorPicker.Dispose", Id);
        _dotNetHelper?.Dispose();
    }
}
