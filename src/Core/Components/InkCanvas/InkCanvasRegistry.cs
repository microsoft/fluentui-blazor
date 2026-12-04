// ------------------------------------------------------------------------
// This file is licensed to you under the MIT License.
// ------------------------------------------------------------------------

using System.Collections.Concurrent;

namespace Microsoft.FluentUI.AspNetCore.Components;

/// <summary>
/// Lets a <see cref="FluentInkToolbar"/> find its <see cref="FluentInkCanvas"/> by identifier,
/// because a component reference is only available after the first render.
/// </summary>
internal static class InkCanvasRegistry
{
    private static readonly ConcurrentDictionary<string, WeakReference<FluentInkCanvas>> _canvases = new(StringComparer.Ordinal);

    public static void Register(string? id, FluentInkCanvas canvas)
    {
        if (!string.IsNullOrEmpty(id))
        {
            _canvases[id] = new WeakReference<FluentInkCanvas>(canvas);
        }
    }

    public static void Unregister(string? id, FluentInkCanvas canvas)
    {
        if (!string.IsNullOrEmpty(id)
            && _canvases.TryGetValue(id, out var reference)
            && reference.TryGetTarget(out var registered)
            && ReferenceEquals(registered, canvas))
        {
            _canvases.TryRemove(id, out _);
        }
    }

    public static FluentInkCanvas? Find(string? id)
    {
        return !string.IsNullOrEmpty(id) && _canvases.TryGetValue(id, out var reference) && reference.TryGetTarget(out var canvas)
            ? canvas
            : null;
    }
}
