// ------------------------------------------------------------------------
// This file is licensed to you under the MIT License.
// ------------------------------------------------------------------------

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.FluentUI.AspNetCore.Components.ColorPicker;
using Microsoft.FluentUI.AspNetCore.Components.Utilities;
using Microsoft.JSInterop;

namespace Microsoft.FluentUI.AspNetCore.Components;

/// <summary>
/// The ColorPicker component is used to select a color from a palette.
/// </summary>
public partial class FluentColorPicker : FluentComponentBase
{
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

    private async Task ColorSelectHandlerAsync(string color)
    {
        if (!string.Equals(SelectedColor, color, StringComparison.OrdinalIgnoreCase))
        {
            SelectedColor = color;
            _highlightedColor = color;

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

    private int GetRovingTabIndex(string color, int index, IReadOnlyList<string> colors)
    {
        if (IsSelectedColor(color))
        {
            return 0;
        }

        if (index == 0)
        {
            var hasSelectedColor = false;
            foreach (var paletteColor in colors)
            {
                if (IsSelectedColor(paletteColor))
                {
                    hasSelectedColor = true;
                    break;
                }
            }

            if (!hasSelectedColor)
            {
                return 0;
            }
        }

        return -1;
    }

    private async Task PaletteKeyDownAsync(KeyboardEventArgs eventArgs, int index)
    {
        var colors = Palette is null ? DefaultColors.SwatchColors : Palette;
        var targetIndex = GetPaletteTargetIndex(eventArgs.Key, index);

        if (targetIndex >= 0)
        {
            await SelectAndFocusColorAsync(colors[targetIndex], targetIndex);
        }
        else if (eventArgs.Key is "Enter" or " ")
        {
            await ColorSelectHandlerAsync(colors[index]);
        }
    }

    private int GetPaletteTargetIndex(string key, int index)
    {
        if (Orientation == Orientation.Horizontal)
        {
            var row = index % 10;
            var column = index / 10;
            return key switch
            {
                "ArrowLeft" => column > 0 ? index - 10 : index,
                "ArrowRight" => column < 18 ? index + 10 : index,
                "ArrowUp" => row > 0 ? index - 1 : index,
                "ArrowDown" => row < 9 ? index + 1 : index,
                "Home" => index - row,
                "End" => index + (9 - row),
                _ => -1,
            };
        }

        var paletteColumn = index % 10;
        var paletteRow = index / 10;
        return key switch
        {
            "ArrowLeft" => paletteColumn > 0 ? index - 1 : index,
            "ArrowRight" => paletteColumn < 9 ? index + 1 : index,
            "ArrowUp" => paletteRow > 0 ? index - 10 : index,
            "ArrowDown" => paletteRow < 18 ? index + 10 : index,
            "Home" => index - paletteColumn,
            "End" => index + (9 - paletteColumn),
            _ => -1,
        };
    }

    private async Task WheelKeyDownAsync(KeyboardEventArgs eventArgs, int index)
    {
        var colors = Palette is null ? DefaultColors.WheelColors : Palette;
        var targetIndex = GetWheelTargetIndex(eventArgs.Key, index);

        if (targetIndex >= 0)
        {
            await SelectAndFocusColorAsync(colors[targetIndex], targetIndex);
        }
        else if (eventArgs.Key is "Enter" or " ")
        {
            await ColorSelectHandlerAsync(colors[index]);
        }
    }

    private static int GetWheelTargetIndex(string key, int index)
    {
        var row = 0;
        var rowStart = 0;
        var rowIndex = index;

        while (row < WheelColor.RowSizes.Length)
        {
            var rowSize = WheelColor.RowSizes[row];
            if (rowIndex < rowSize)
            {
                break;
            }

            rowIndex -= rowSize;
            rowStart += rowSize;
            row++;
        }

        if (row >= WheelColor.RowSizes.Length)
        {
            return -1;
        }

        var rowSizeCurrent = WheelColor.RowSizes[row];
        return key switch
        {
            "ArrowLeft" => rowIndex > 0 ? rowStart + rowIndex - 1 : rowStart,
            "ArrowRight" => rowIndex < rowSizeCurrent - 1 ? rowStart + rowIndex + 1 : rowStart + rowSizeCurrent - 1,
            "ArrowUp" => row > 0 ? GetNearestWheelIndex(row - 1, rowIndex, rowSizeCurrent) : rowStart + rowIndex,
            "ArrowDown" => row < WheelColor.RowSizes.Length - 1 ? GetNearestWheelIndex(row + 1, rowIndex, rowSizeCurrent) : rowStart + rowIndex,
            "Home" => rowStart,
            "End" => rowStart + rowSizeCurrent - 1,
            _ => -1,
        };
    }

    private static int GetNearestWheelIndex(int targetRow, int sourceColumn, int sourceRowSize)
    {
        var sourceCenter = (sourceRowSize - 1) / 2.0;
        var targetRowSize = WheelColor.RowSizes[targetRow];
        var targetCenter = (targetRowSize - 1) / 2.0;
        var targetColumn = (int)Math.Round(targetCenter + (sourceColumn - sourceCenter));
        targetColumn = Math.Max(0, Math.Min(targetRowSize - 1, targetColumn));

        var targetIndex = 0;
        for (var row = 0; row < targetRow; row++)
        {
            targetIndex += WheelColor.RowSizes[row];
        }

        return targetIndex + targetColumn;
    }

    private async Task SelectAndFocusColorAsync(string color, int index)
    {
        await ColorSelectHandlerAsync(color);
        await JSRuntime.InvokeVoidAsync("Microsoft.FluentUI.Blazor.Components.ColorPicker.FocusColor", Id, index);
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
        _hsv = HsvColor.FromHex(hexColor);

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
