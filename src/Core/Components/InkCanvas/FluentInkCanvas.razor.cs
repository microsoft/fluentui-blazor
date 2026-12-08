// ------------------------------------------------------------------------
// This file is licensed to you under the MIT License.
// ------------------------------------------------------------------------

using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Components;
using Microsoft.FluentUI.AspNetCore.Components.Extensions;
using Microsoft.FluentUI.AspNetCore.Components.Utilities;
using Microsoft.JSInterop;

namespace Microsoft.FluentUI.AspNetCore.Components;

/// <summary>
/// A drawing surface to collect freeform ink with a pen, touch or mouse.
/// Use <see cref="ToolbarTemplate"/> to add buttons that choose the drawing tool.
/// </summary>
public partial class FluentInkCanvas : FluentComponentBase
{
    private const string JAVASCRIPT_NAMESPACE = "Microsoft.FluentUI.Blazor.Components.InkCanvas";

    private ElementReference _canvas;
    private DotNetObjectReference<FluentInkCanvas>? _selfReference;
    private IJSObjectReference? _controller;
    private InkToolType _tool;
    private string? _color;
    private double _strokeWidth;
    private InkToolType _lastToolParameter;
    private string? _lastColorParameter;
    private double _lastStrokeWidthParameter;
    private IReadOnlyList<InkStroke>? _pendingStrokes;

    /// <summary />
    [DynamicDependency(nameof(OnStrokeCollectedJSAsync))]
    [DynamicDependency(nameof(OnStrokesChangedJSAsync))]
    [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(InkStroke))]
    [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(InkPoint))]
    public FluentInkCanvas(LibraryConfiguration configuration) : base(configuration)
    {
        Id = Identifier.NewId();
    }

    /// <summary />
    protected virtual string? ClassValue => DefaultClassBuilder
        .AddClass("fluent-ink-canvas")
        .Build();

    /// <summary />
    protected virtual string? StyleValue => DefaultStyleBuilder
        .AddStyle("width", Width)
        .AddStyle("height", Height)
        .Build();

    /// <summary>
    /// Gets or sets the text used on the `aria-label` attribute.
    /// </summary>
    [Parameter]
    public string? AriaLabel { get; set; }

    /// <summary>
    /// Gets or sets the width of the canvas, as any valid CSS size. Defaults to 100%.
    /// </summary>
    [Parameter]
    public string? Width { get; set; }

    /// <summary>
    /// Gets or sets the height of the canvas, as any valid CSS size. Defaults to 100%.
    /// </summary>
    [Parameter]
    public string? Height { get; set; }

    /// <summary>
    /// Gets or sets the input devices that can be used to draw. Defaults to <see cref="InkInputDevices.All"/>.
    /// </summary>
    [Parameter]
    public InkInputDevices InputDevices { get; set; } = InkInputDevices.All;

    /// <summary>
    /// Gets or sets whether drawing is enabled. Defaults to true.
    /// </summary>
    [Parameter]
    public bool InkingEnabled { get; set; } = true;

    /// <summary>
    /// Gets or sets the color of the ink, as any valid CSS color. Defaults to black.
    /// </summary>
    [Parameter]
    public string InkColor { get; set; } = "#000000";

    /// <summary>
    /// Gets or sets the width of the strokes, in pixels. Defaults to 2.
    /// The width of the highlighter is three times this value.
    /// </summary>
    [Parameter]
    public double StrokeWidth { get; set; } = 2;

    /// <summary>
    /// Gets or sets the active drawing tool. Defaults to <see cref="InkToolType.BallpointPen"/>.
    /// The tool can be changed afterwards with <see cref="SetToolAsync"/>.
    /// </summary>
    [Parameter]
    public InkToolType Tool { get; set; } = InkToolType.BallpointPen;

    /// <summary>
    /// Gets or sets the strokes to display when the canvas is first rendered.
    /// Use <see cref="SetStrokesAsync"/> to replace the strokes afterwards.
    /// </summary>
    [Parameter]
    public IEnumerable<InkStroke>? InitialStrokes { get; set; }

    /// <summary>
    /// Event raised when a stroke has been drawn.
    /// </summary>
    [Parameter]
    public EventCallback<InkStroke> OnStrokeCollected { get; set; }

    /// <summary>
    /// Event raised when one or more strokes have been erased. The argument is the number of strokes left on the canvas.
    /// </summary>
    [Parameter]
    public EventCallback<int> OnStrokesErased { get; set; }

    /// <summary>
    /// Event raised each time the strokes change (drawn, erased, cleared or restored).
    /// The argument is the number of strokes on the canvas.
    /// </summary>
    [Parameter]
    public EventCallback<int> OnStrokesChanged { get; set; }

    /// <summary>
    /// Gets or sets a template rendered above the canvas, typically with <see cref="FluentButton"/> elements
    /// that call <see cref="SetToolAsync"/> and <see cref="ClearAsync"/> on the canvas passed as context.
    /// </summary>
    [Parameter]
    public RenderFragment<FluentInkCanvas>? ToolbarTemplate { get; set; }

    /// <summary>
    /// Gets or sets the text used on the `aria-label` attribute of the toolbar.
    /// </summary>
    [Parameter]
    public string? ToolbarAriaLabel { get; set; }

    /// <summary>
    /// Gets the color currently used to draw.
    /// </summary>
    public string ActiveColor => _color ?? InkColor;

    /// <summary>
    /// Gets the stroke width currently used to draw.
    /// </summary>
    public double ActiveStrokeWidth => _strokeWidth;

    /// <summary>
    /// Gets the number of strokes currently on the canvas.
    /// </summary>
    public int StrokeCount { get; private set; }

    /// <summary>
    /// Gets the tool currently used to draw, which can differ from <see cref="Tool"/> when changed with <see cref="SetToolAsync"/>.
    /// </summary>
    public InkToolType ActiveTool => _tool;

    /// <summary />
    protected override void OnInitialized()
    {
        _tool = _lastToolParameter = Tool;
        _color = _lastColorParameter = InkColor;
        _strokeWidth = _lastStrokeWidthParameter = StrokeWidth;
    }

    /// <summary />
    protected override async Task OnParametersSetAsync()
    {
        // A parameter overrides the value set by a toolbar only when the parent changes it.
        if (Tool != _lastToolParameter)
        {
            _tool = _lastToolParameter = Tool;
        }

        if (!string.Equals(InkColor, _lastColorParameter, StringComparison.Ordinal))
        {
            _color = _lastColorParameter = InkColor;
        }

        if (StrokeWidth != _lastStrokeWidthParameter)
        {
            _strokeWidth = _lastStrokeWidthParameter = StrokeWidth;
        }

        await UpdateOptionsAsync();
    }

    /// <summary />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
        {
            return;
        }

        _selfReference = DotNetObjectReference.Create(this);
        _controller = await JSRuntime.InvokeAsync<IJSObjectReference>($"{JAVASCRIPT_NAMESPACE}.initialize", _canvas, GetOptions(), _selfReference);

        var strokes = _pendingStrokes ?? InitialStrokes?.ToList();
        if (strokes is { Count: > 0 })
        {
            await _controller.InvokeVoidAsync("setStrokes", strokes);
        }

        _pendingStrokes = null;
    }

    /// <summary>
    /// Changes the tool, color and width used to draw, as a toolbar does.
    /// </summary>
    /// <param name="tool">The tool to use.</param>
    /// <param name="color">The ink color. Keeps the current color when null.</param>
    /// <param name="strokeWidth">The stroke width. Keeps the current width when null.</param>
    public async Task SetToolAsync(InkToolType tool, string? color = null, double? strokeWidth = null)
    {
        _tool = tool;
        _color = color ?? _color;
        _strokeWidth = strokeWidth ?? _strokeWidth;
        await UpdateOptionsAsync();
        StateHasChanged();
    }

    /// <summary>
    /// Removes all strokes from the canvas.
    /// </summary>
    public async Task ClearAsync()
    {
        if (_controller is not null)
        {
            await _controller.InvokeVoidAsync("clear");
        }
    }

    /// <summary>
    /// Gets a copy of the strokes currently on the canvas.
    /// </summary>
    public async Task<IReadOnlyList<InkStroke>> GetStrokesAsync()
    {
        if (_controller is null)
        {
            return [];
        }

        return await _controller.InvokeAsync<List<InkStroke>>("getStrokes");
    }

    /// <summary>
    /// Replaces the strokes on the canvas.
    /// </summary>
    /// <param name="strokes">The strokes to display.</param>
    public async Task SetStrokesAsync(IEnumerable<InkStroke> strokes)
    {
        ArgumentNullException.ThrowIfNull(strokes);

        if (_controller is null)
        {
            _pendingStrokes = strokes.ToList();
            return;
        }

        await _controller.InvokeVoidAsync("setStrokes", strokes.ToList());
    }

    /// <summary>
    /// Gets the content of the canvas as a data URL (PNG by default), without background.
    /// </summary>
    /// <param name="mimeType">The image format.</param>
    public async Task<string?> ToDataUrlAsync(string mimeType = "image/png")
    {
        return _controller is null ? null : await _controller.InvokeAsync<string>("toDataUrl", mimeType);
    }

    /// <summary>
    /// Invoked from JavaScript when a stroke has been drawn.
    /// </summary>
    [JSInvokable]
    public async Task OnStrokeCollectedJSAsync(InkStroke stroke, int count)
    {
        StrokeCount = count;
        await OnStrokeCollected.InvokeAsync(stroke);
        await OnStrokesChanged.InvokeAsync(count);
    }

    /// <summary>
    /// Invoked from JavaScript when the strokes have been erased, cleared or restored.
    /// </summary>
    [JSInvokable]
    public async Task OnStrokesChangedJSAsync(string reason, int count)
    {
        StrokeCount = count;

        if (string.Equals(reason, "erased", StringComparison.Ordinal))
        {
            await OnStrokesErased.InvokeAsync(count);
        }

        await OnStrokesChanged.InvokeAsync(count);
    }

    /// <inheritdoc />
    public override async ValueTask DisposeAsync()
    {
        if (_controller is not null)
        {
            try
            {
                await _controller.InvokeVoidAsync("dispose");
                await _controller.DisposeAsync();
            }
            catch (Exception ex) when (ex is JSDisconnectedException or TaskCanceledException or ObjectDisposedException)
            {
                // The circuit or the page is already gone.
            }
        }

        _selfReference?.Dispose();
        await base.DisposeAsync();
    }

    private object GetOptions() => new
    {
        tool = _tool.ToAttributeValue(),
        color = _color,
        width = _strokeWidth,
        inputDevices = (int)InputDevices,
        enabled = InkingEnabled,
    };

    private async Task UpdateOptionsAsync()
    {
        if (_controller is not null)
        {
            await _controller.InvokeVoidAsync("update", GetOptions());
        }
    }
}
