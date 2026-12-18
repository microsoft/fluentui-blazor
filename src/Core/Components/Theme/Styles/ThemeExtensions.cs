// ------------------------------------------------------------------------
// This file is licensed to you under the MIT License.
// ------------------------------------------------------------------------

using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

#pragma warning disable FLUENTUI0001

namespace Microsoft.FluentUI.AspNetCore.Components;

/// <summary />
public static class ThemeExtensions
{
    /// <summary>
    /// Converts the current theme custom object to a dictionary, excluding properties with null, empty string, or zero values.
    /// </summary>
    /// <param name="theme"></param>
    /// <returns>A dictionary using ordinal, case-sensitive key comparison.</returns>
    public static IDictionary<string, object?> ToCompactDictionary(this Theme theme)
    {
        return theme.ToDictionary().Where(i => !IsEmptyValue(i.Value)).ToDictionary(StringComparer.Ordinal);

        static bool IsEmptyValue(object? value)
        {
            if (value is null)
            {
                return true;
            }

            if (value is string strValue)
            {
                return string.IsNullOrEmpty(strValue);
            }

            if (value is int intValue)
            {
                return intValue == 0;
            }

            return false;
        }
    }

    /// <summary>
    /// Converts the current theme custom object to a JSON string.
    /// </summary>
    /// <returns></returns>
    public static string ToJson(this Theme theme)
    {
        var dico = theme.ToCompactDictionary();
        var data = System.Linq.Enumerable.ToDictionary(dico, x => x.Key, x => x.Value!, StringComparer.Ordinal);
        return JsonSerializer.Serialize(data, FluentUIJsonSerializerContext.Default.DictionaryStringObject);
    }

    /// <summary>
    /// Populates the theme custom object with values from a JSON string.
    /// </summary>
    /// <param name="Theme"></param>
    /// <param name="json"></param>
    /// <returns></returns>
    public static Theme FromJson(this Theme Theme, string json)
    {
        var data = JsonSerializer.Deserialize(json, FluentUIJsonSerializerContext.Default.DictionaryStringObject);
        if (data is not null)
        {
            Theme.FromDictionary(data.ToDictionary(x => x.Key, x => (object?)x.Value, StringComparer.Ordinal));
        }

        return Theme;
    }
}

[SuppressMessage("Design", "MA0048:File name must match type name", Justification = "Extension methods for Theme should be in the same file as the class.")]
public partial class Theme
{
    /// <summary>
    /// Initializes a new empty instance of the <see cref="Theme"/> class
    /// </summary>
    public Theme()
    {

    }

    /// <summary>
    /// Initializes a new instance of the <see cref="Theme"/> class with values from a JSON string.
    /// </summary>
    /// <param name="json">The JSON string containing the theme custom values.</param>
    public Theme(string json)
    {
        FromJson(json);
    }

    /// <summary>
    /// Converts the current theme custom object to a JSON string.
    /// </summary>
    /// <returns></returns>
    public string ToJson() => ThemeExtensions.ToJson(this);

    /// <summary>
    /// Populates the theme custom object with values from a JSON string.
    /// </summary>
    /// <param name="json"></param>
    /// <returns></returns>
    public Theme FromJson(string json) => ThemeExtensions.FromJson(this, json);
}

#pragma warning restore FLUENTUI0001
