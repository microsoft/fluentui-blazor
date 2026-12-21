// ------------------------------------------------------------------------
// This file is licensed to you under the MIT License.
// ------------------------------------------------------------------------

using System.ComponentModel;

namespace Microsoft.FluentUI.AspNetCore.Components;

/// <summary>
/// Controls live announcements independently of the field's accessible description.
/// </summary>
internal enum FieldMessageAnnouncement
{
    /// <summary>Do not announce messages automatically.</summary>
    [Description("none")]
    None,

    /// <summary>Announce errors only.</summary>
    [Description("errors")]
    Errors,

    /// <summary>Announce errors immediately and other states politely.</summary>
    [Description("all")]
    All,
}
