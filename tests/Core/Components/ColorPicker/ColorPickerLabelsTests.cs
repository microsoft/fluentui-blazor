// ------------------------------------------------------------------------
// This file is licensed to you under the MIT License.
// ------------------------------------------------------------------------

using Xunit;

namespace Microsoft.FluentUI.AspNetCore.Components.Tests.Components.ColorPicker;

public class ColorPickerLabelsTests
{
    [Theory]
    [InlineData("#FF0000", "red")]
    [InlineData("#B61C1C", "dark red")]
    [InlineData("#E57373", "light red")]
    [InlineData("#FFE4E9", "pale red")]
    [InlineData("#E91E63", "pink")]
    [InlineData("#FF9800", "orange")]
    [InlineData("#FFEB3B", "yellow")]
    [InlineData("#795548", "brown")]
    [InlineData("#4CAF50", "dark green")]
    [InlineData("#00BCD4", "cyan")]
    [InlineData("#0000FF", "blue")]
    [InlineData("#003366", "dark blue")]
    [InlineData("#607D8B", "muted blue")]
    [InlineData("#9C27B0", "dark purple")]
    [InlineData("#FFFFFF", "white")]
    [InlineData("#BDBDBD", "light gray")]
    [InlineData("#757575", "gray")]
    [InlineData("#212121", "black")]
    public void ColorPickerLabels_GetLabel_ReturnsReadableLabel(string hexColor, string expected)
    {
        // Arrange
        var labels = new ColorPickerLabels();

        // Act
        var label = labels.GetLabel(hexColor);

        // Assert
        Assert.Equal(expected, label);
    }

    [Fact]
    public void ColorPickerLabels_GetLabel_CustomWordsAndFormat()
    {
        // Arrange
        var labels = new ColorPickerLabels { ColorRed = "rouge", ShadeDark = "foncé", Format = "{1} {0}" };

        // Act
        var label = labels.GetLabel("#B61C1C");

        // Assert
        Assert.Equal("rouge foncé", label);
    }

    [Theory]
    [InlineData("red")]
    [InlineData("#F00")]
    [InlineData("#GGGGGG")]
    public void ColorPickerLabels_GetLabel_InvalidColor_ReturnsInput(string hexColor)
    {
        // Arrange
        var labels = new ColorPickerLabels();

        // Act
        var label = labels.GetLabel(hexColor);

        // Assert
        Assert.Equal(hexColor, label);
    }
}
