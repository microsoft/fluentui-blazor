// ------------------------------------------------------------------------
// This file is licensed to you under the MIT License.
// ------------------------------------------------------------------------

namespace Microsoft.FluentUI.AspNetCore.Components;

/// <summary>
/// Extension methods for the <see cref="KeyCode"/> enumeration.
/// </summary>
public static class KeyCodeExtensions
{
    /// <summary>
    /// Combines a key with modifier keys, e.g. <c>KeyCode.KeyK.With(KeyModifier.Ctrl)</c> for Ctrl+K.
    /// The combination matches only when exactly these modifier keys are pressed.
    /// </summary>
    /// <param name="key">The key to combine.</param>
    /// <param name="modifiers">The modifier keys to press with the key.</param>
    /// <returns>
    /// A value to use in <see cref="FluentKeyCode.Only"/>, <see cref="FluentKeyCode.Ignore"/>
    /// or <see cref="FluentKeyCode.PreventDefaultOnly"/>.
    /// </returns>
    public static KeyCode With(this KeyCode key, KeyModifier modifiers)
    {
        return (KeyCode)((int)key | (int)modifiers);
    }
}
