// ------------------------------------------------------------------------
// This file is licensed to you under the MIT License.
// ------------------------------------------------------------------------

namespace Microsoft.FluentUI.AspNetCore.Components;

/// <summary>
/// Options for the messages of <see cref="FluentField"/>.
/// </summary>
public class LibraryFieldOptions
{
    /// <summary>
    /// Initializes a new instance of the <see cref="LibraryFieldOptions"/> class.
    /// </summary>
    internal LibraryFieldOptions()
    {
    }

    /// <summary>
    /// Gets or sets how assistive technologies announce an error message
    /// (<see cref="MessageState.Error"/>, the error icon, or a validation message).
    /// Default is <see cref="AriaLive.Assertive"/>.
    /// </summary>
    public AriaLive ErrorMessageAnnouncement { get; set; } = AriaLive.Assertive;

    /// <summary>
    /// Gets or sets how assistive technologies announce a warning message
    /// (<see cref="MessageState.Warning"/> or the warning icon).
    /// Default is <see cref="AriaLive.Polite"/>.
    /// </summary>
    public AriaLive WarningMessageAnnouncement { get; set; } = AriaLive.Polite;

    /// <summary>
    /// Gets or sets how assistive technologies announce a success message
    /// (<see cref="MessageState.Success"/> or the success icon).
    /// Default is <see cref="AriaLive.Polite"/>.
    /// </summary>
    public AriaLive SuccessMessageAnnouncement { get; set; } = AriaLive.Polite;

    /// <summary>
    /// Gets or sets how assistive technologies announce a message without a state (an informational message).
    /// Default is <see cref="AriaLive.Off"/>: the message is still read as the control's description.
    /// </summary>
    public AriaLive InfoMessageAnnouncement { get; set; } = AriaLive.Off;
}
