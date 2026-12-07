// ------------------------------------------------------------------------
// This file is licensed to you under the MIT License.
// ------------------------------------------------------------------------

namespace Microsoft.FluentUI.AspNetCore.Components;

/// <summary>
/// Modifier keys that can be combined with a <see cref="KeyCode"/> using <see cref="KeyCodeExtensions.With"/>.
/// </summary>
/// <remarks>
/// Values are above the <see cref="KeyCode"/> range, and must match the encoding used in FluentKeyCode.ts.
/// </remarks>
[Flags]
public enum KeyModifier
{
    /// <summary>
    /// No modifier key.
    /// </summary>
    None = 0,

    /// <summary>
    /// Control key.
    /// </summary>
    Ctrl = 0x1000,

    /// <summary>
    /// Shift key.
    /// </summary>
    Shift = 0x2000,

    /// <summary>
    /// Alt key. On Windows, AltGr is reported as Ctrl + Alt.
    /// </summary>
    Alt = 0x4000,

    /// <summary>
    /// Meta key (Command key on macOS, Windows key on Windows).
    /// </summary>
    Meta = 0x8000,
}
