// ------------------------------------------------------------------------
// This file is licensed to you under the MIT License.
// ------------------------------------------------------------------------

using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Components;

namespace Microsoft.FluentUI.AspNetCore.Components;

/// <summary>
/// Add or build conditions for a field.
/// </summary>
public class FluentFieldCondition
{
    // The combined state of the messages built when all true conditions are displayed,
    // with the template it belongs to, per field (see GetCombinedState).
    private static readonly ConditionalWeakTable<IFluentField, CombinedMessage> CombinedMessages = new();

    private readonly IFluentField _value;
    private readonly List<FluentFieldConditionItem> _listOfConditions = [];

    /// <summary>
    /// Gets a condition that is always true.
    /// </summary>
    public static readonly Func<IFluentField, bool> Always = (i) => true;

    /// <summary>
    /// Gets a condition that is always false.
    /// </summary>
    public static readonly Func<IFluentField, bool> Never = (i) => false;

    /// <summary>
    /// Create a new instance of <see cref="FluentFieldCondition"/>.
    /// </summary>
    /// <param name="value"></param>
    internal FluentFieldCondition(IFluentField value)
    {
        _value = value;
    }

    /// <summary>
    /// Add a condition to the field.
    /// </summary>
    /// <param name="condition">The condition to add.</param>
    /// <returns></returns>
    public FluentFieldConditionItem When(Func<bool> condition)
    {
        var item = new FluentFieldConditionItem(this, condition);
        _listOfConditions.Add(item);
        return item;
    }

    /// <summary>
    /// Build the conditions.
    /// </summary>
    /// <returns></returns>
    public bool Build(FluentFieldConditionOptions? options = null)
    {
        options ??= new FluentFieldConditionOptions();

        // Break on the first condition that is true.
        if (options.BreakOnFirst)
        {
            return BuildFirst();
        }

        // Display all conditions that are true.
        var messages = new List<RenderFragment>();
        MessageState? combinedState = null;
        foreach (var item in _listOfConditions)
        {
            if (item.Condition.Invoke())
            {
                combinedState = Combine(combinedState, item.State);
                var coloredMessage = FluentFieldParameterSelector.StateToMessageTemplate(item.State, item.Message);

                messages.Add(builder =>
                {
                    builder.OpenElement(0, "div");
                    builder.AddContent(1, FluentField.CreateIcon(item.Icon ?? FluentFieldParameterSelector.StateToIcon(item.State)));

                    if (item.State is null)
                    {
                        builder.AddContent(2, item.Message);
                    }
                    else
                    {
                        builder.AddContent(2, coloredMessage);
                    }

                    builder.CloseElement();
                });
            }
        }

        RenderFragment template = builder =>
        {
            foreach (var message in messages)
            {
                message(builder);
            }
        };

        _value.MessageTemplate = template;
        CombinedMessages.AddOrUpdate(_value, new CombinedMessage(template, combinedState));

        return messages.Count > 0;
    }

    /// <summary>
    /// Gets the combined state of the messages built for <paramref name="field"/> when all true conditions
    /// are displayed (an error first, then a warning, then a success), as long as <paramref name="template"/>
    /// is still the template they were built into.
    /// </summary>
    internal static MessageState? GetCombinedState(IFluentField field, RenderFragment? template)
        => template is not null
        && CombinedMessages.TryGetValue(field, out var combined)
        && ReferenceEquals(combined.Template, template)
            ? combined.State
            : null;

    private static MessageState? Combine(MessageState? current, MessageState? next)
        => Rank(next) > Rank(current) ? next : current;

    private static int Rank(MessageState? state) => state switch
    {
        MessageState.Error => 3,
        MessageState.Warning => 2,
        MessageState.Success => 1,
        _ => 0,
    };

    private sealed record CombinedMessage(RenderFragment Template, MessageState? State);

    /// <summary>
    /// Displays the message of the first condition that is true.
    /// </summary>
    private bool BuildFirst()
    {
        CombinedMessages.Remove(_value);

        foreach (var item in _listOfConditions)
        {
            if (item.Condition.Invoke())
            {
                _value.MessageState = item.State;
                _value.Message = item.Message;
                _value.MessageIcon = item.Icon;
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Build the conditions.
    /// </summary>
    /// <returns></returns>
    public bool Build(Action<FluentFieldConditionOptions> options)
    {
        var config = new FluentFieldConditionOptions();
        options.Invoke(config);
        return Build(config);
    }
}
