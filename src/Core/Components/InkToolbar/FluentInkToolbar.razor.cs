// ------------------------------------------------------------------------
// This file is licensed to you under the MIT License.
// ------------------------------------------------------------------------

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.FluentUI.AspNetCore.Components.Localization;
using Microsoft.FluentUI.AspNetCore.Components.Utilities;

namespace Microsoft.FluentUI.AspNetCore.Components;

/// <summary>
/// A toolbar to choose the drawing tool, color and size used by a <see cref="FluentInkCanvas"/>.
/// The ballpoint pen is always available. Clicking the active tool opens its flyout.
/// </summary>
public partial class FluentInkToolbar : FluentComponentBase
{
    private static readonly string[] _penPalette = ["#000000", "#E81123", "#F7630C", "#FFB900", "#107C10", "#0078D4", "#8764B8", "#737373"];
    private static readonly string[] _highlighterPalette = ["#FFFF00", "#00FF00", "#00FFFF", "#FF00FF", "#FFB900", "#FF8C00", "#FF6B6B", "#B4A0FF"];

    private readonly Dictionary<InkToolType, string> _colors = new()
    {
        [InkToolType.BallpointPen] = "#000000",
        [InkToolType.Pencil] = "#000000",
        [InkToolType.Highlighter] = "#FFFF00",
    };

    private readonly Dictionary<InkToolType, double> _widths = new()
    {
        [InkToolType.BallpointPen] = 2,
        [InkToolType.Pencil] = 2,
        [InkToolType.Highlighter] = 4,
    };

    private InkToolType? _flyoutTool;
    private InkToolType _appliedTool;
    private bool _toolApplied;

    /// <summary />
    public FluentInkToolbar(LibraryConfiguration configuration) : base(configuration)
    {
        Id = Identifier.NewId();
    }

    /// <summary />
    protected virtual string? ClassValue => DefaultClassBuilder
        .AddClass("fluent-ink-toolbar")
        .Build();

    /// <summary />
    protected virtual string? StyleValue => DefaultStyleBuilder
        .Build();

    /// <summary>
    /// Gets or sets the text used on the `aria-label` attribute. Defaults to a localized "Ink tools".
    /// </summary>
    [Parameter]
    public string? AriaLabel { get; set; }

    /// <summary>
    /// Gets or sets the <see cref="FluentInkCanvas"/> controlled by this toolbar.
    /// A component reference is only available after the first render of its parent:
    /// prefer <see cref="TargetId"/> when the toolbar is rendered at the same time as the canvas.
    /// </summary>
    [Parameter]
    public FluentInkCanvas? TargetInkCanvas { get; set; }

    /// <summary>
    /// Gets or sets the <see cref="FluentComponentBase.Id"/> of the <see cref="FluentInkCanvas"/> controlled by this toolbar.
    /// Used when <see cref="TargetInkCanvas"/> is not set.
    /// </summary>
    [Parameter]
    public string? TargetId { get; set; }

    /// <summary>
    /// Gets or sets the active tool. Defaults to <see cref="InkToolType.BallpointPen"/>.
    /// </summary>
    [Parameter]
    public InkToolType ActiveTool { get; set; } = InkToolType.BallpointPen;

    /// <summary>
    /// Event raised when the active tool changes.
    /// </summary>
    [Parameter]
    public EventCallback<InkToolType> ActiveToolChanged { get; set; }

    /// <summary>
    /// Gets or sets whether the pencil is available. Defaults to true.
    /// </summary>
    [Parameter]
    public bool ShowPencil { get; set; } = true;

    /// <summary>
    /// Gets or sets whether the highlighter is available. Defaults to true.
    /// </summary>
    [Parameter]
    public bool ShowHighlighter { get; set; } = true;

    /// <summary>
    /// Gets or sets whether the eraser is available. Defaults to true.
    /// </summary>
    [Parameter]
    public bool ShowEraser { get; set; } = true;

    /// <summary>
    /// Gets or sets the placement of the flyouts. <see cref="InkToolbarFlyoutPlacement.Auto"/> shows them below the buttons.
    /// </summary>
    [Parameter]
    public InkToolbarFlyoutPlacement FlyoutPlacement { get; set; } = InkToolbarFlyoutPlacement.Auto;

    private FluentInkCanvas? Canvas => TargetInkCanvas ?? InkCanvasRegistry.Find(TargetId);

    private IEnumerable<InkToolType> AvailableTools
    {
        get
        {
            yield return InkToolType.BallpointPen;

            if (ShowPencil)
            {
                yield return InkToolType.Pencil;
            }

            if (ShowHighlighter)
            {
                yield return InkToolType.Highlighter;
            }

            if (ShowEraser)
            {
                yield return InkToolType.Eraser;
            }
        }
    }

    /// <summary />
    protected override async Task OnParametersSetAsync()
    {
        if (!IsToolAvailable(ActiveTool))
        {
            ActiveTool = InkToolType.BallpointPen;
            await ActiveToolChanged.InvokeAsync(ActiveTool);
        }

        if (_flyoutTool is { } flyout && !IsToolAvailable(flyout))
        {
            _flyoutTool = null;
        }

        await ApplyToCanvasAsync();
    }

    /// <summary />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            // The canvas can be registered after the first parameters are set.
            await ApplyToCanvasAsync(force: true);
        }
    }

    private bool IsToolAvailable(InkToolType tool) => AvailableTools.Contains(tool);

    private InkToolbarFlyoutPlacement GetPlacement() => FlyoutPlacement == InkToolbarFlyoutPlacement.Auto
        ? InkToolbarFlyoutPlacement.Bottom
        : FlyoutPlacement;

    private string GetToolLabel(InkToolType tool) => tool switch
    {
        InkToolType.Pencil => Localizer[LanguageResource.InkToolbar_Pencil],
        InkToolType.Highlighter => Localizer[LanguageResource.InkToolbar_Highlighter],
        InkToolType.Eraser => Localizer[LanguageResource.InkToolbar_Eraser],
        _ => Localizer[LanguageResource.InkToolbar_BallpointPen],
    };

    private static string[] GetPalette(InkToolType tool) => tool == InkToolType.Highlighter ? _highlighterPalette : _penPalette;

    private string GetColor(InkToolType tool) => _colors.TryGetValue(tool, out var color) ? color : "#000000";

    private double GetWidth(InkToolType tool) => _widths.TryGetValue(tool, out var width) ? width : 2;

    private async Task OnToolClickAsync(InkToolType tool)
    {
        if (tool == ActiveTool)
        {
            _flyoutTool = _flyoutTool == tool ? null : tool;
            return;
        }

        _flyoutTool = null;
        ActiveTool = tool;
        await ActiveToolChanged.InvokeAsync(tool);
        await ApplyToCanvasAsync();
    }

    private async Task OnColorChangedAsync(InkToolType tool, string color)
    {
        _colors[tool] = color;
        await ApplyToCanvasAsync(force: true);
    }

    private async Task OnWidthChangedAsync(InkToolType tool, int width)
    {
        _widths[tool] = width;
        await ApplyToCanvasAsync(force: true);
    }

    private async Task EraseAllAsync()
    {
        _flyoutTool = null;
        if (Canvas is { } canvas)
        {
            await canvas.ClearAsync();
        }
    }

    private Task OnKeyDownAsync(KeyboardEventArgs e)
    {
        if (string.Equals(e.Key, "Escape", StringComparison.Ordinal))
        {
            _flyoutTool = null;
        }

        return Task.CompletedTask;
    }

    private async Task ApplyToCanvasAsync(bool force = false)
    {
        if (Canvas is not { } canvas)
        {
            return;
        }

        if (!force && _toolApplied && _appliedTool == ActiveTool)
        {
            return;
        }

        _toolApplied = true;
        _appliedTool = ActiveTool;
        await canvas.SetToolAsync(ActiveTool, GetColor(ActiveTool), GetWidth(ActiveTool));
    }
}
