// ------------------------------------------------------------------------
// This file is licensed to you under the MIT License.
// ------------------------------------------------------------------------

using System.Linq.Expressions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.FluentUI.AspNetCore.Components.Extensions;
using Microsoft.FluentUI.AspNetCore.Components.Utilities;

namespace Microsoft.FluentUI.AspNetCore.Components;

/// <summary>
/// Field adds a label, validation message, and hint text to a control.
/// </summary>
public partial class FluentField : FluentComponentBase, IFluentField
{
    private readonly string _defaultId = Identifier.NewId();
    private EditContext? _previousEditContext;
    private LambdaExpression? _previousFieldAccessor;
    private readonly EventHandler<ValidationStateChangedEventArgs> _validationStateChangedHandler;
    private FieldIdentifier _fieldIdentifier;
    private bool _hasFieldIdentifier;

    /// <summary />
    public FluentField(LibraryConfiguration configuration) : base(configuration)
    {
        _validationStateChangedHandler = (_, _) => StateHasChanged();
    }

    [Inject]
    private LibraryConfiguration Configuration { get; set; } = default!;

    /// <summary />
    protected string? ClassValue => DefaultClassBuilder
        .AddClass(Configuration.DefaultStyles.FluentFieldClass, when: HasLabel)
        .AddClass("invalid", when: HasValidationMessages)
        .Build();

    /// <summary />
    protected string? StyleValue => DefaultStyleBuilder
        .Build();

    private string? LabelStyle => new StyleBuilder()
        .AddStyle("width", Parameters.LabelWidth)
        .Build();

    /// <summary>
    /// Gets or sets a value indicating whether the Fluent field should be hidden. For internal use only.
    /// </summary>
    [CascadingParameter(Name = "HideFluentField")]
    internal bool HideFluentField { get; set; }

    /// <summary>
    /// Gets or sets the current <see cref="EditContext"/>.
    /// </summary>
    [CascadingParameter]
    private EditContext? CurrentEditContext { get; set; }

    /// <summary>
    /// Gets or sets an existing FieldInput component to use in the field.
    /// Setting this parameter will define the parameters
    /// Label, LabelTemplate, FieldStartTemplate, FieldEndTemplate, LabelPosition, LabelWidth,
    /// Required, Disabled,
    /// Message, MessageIcon, MessageTemplate, and MessageCondition.
    /// </summary>
    [Parameter]
    public IFluentField? InputComponent { get; set; }

    /// <summary>
    /// Gets or sets the field expression for which validation messages should be displayed.
    /// </summary>
    [Parameter]
    public LambdaExpression? ValueExpression { get; set; }

    /// <inheritdoc cref="IFluentField.ValueExpression" />
    LambdaExpression? IFluentField.ValueExpression => ValueExpression;

    /// <summary>
    /// Gets or sets the ID of the FieldInput component to associate with the field.
    /// </summary>
    [Parameter]
    public string? ForId { get; set; }

    /// <inheritdoc cref="IFluentField.FocusLost"/>
    public bool FocusLost { get; internal set; }

    /// <inheritdoc cref="IFluentField.Label"/>
    [Parameter]
    public string? Label { get; set; }

    /// <inheritdoc cref="IFluentField.LabelTemplate"/>
    [Parameter]
    public RenderFragment? LabelTemplate { get; set; }

    /// <inheritdoc cref="IFluentField.FieldStartTemplate"/>
    [Parameter]
    public RenderFragment? FieldStartTemplate { get; set; }

    /// <inheritdoc cref="IFluentField.FieldEndTemplate"/>
    [Parameter]
    public RenderFragment? FieldEndTemplate { get; set; }

    /// <inheritdoc cref="IFluentField.LabelPosition"/>
    [Parameter]
    public LabelPosition? LabelPosition { get; set; }

    /// <inheritdoc cref="IFluentField.LabelWidth"/>
    [Parameter]
    public string? LabelWidth { get; set; }

    /// <inheritdoc cref="IFluentField.Required"/>
    [Parameter]
    public bool? Required { get; set; }

    /// <inheritdoc cref="IFluentField.Disabled"/>
    [Parameter]
    public bool? Disabled { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the <see cref="ChildContent" /> should be rendered in an extra `div slot="input"`.
    /// </summary>
    [Parameter]
    public bool IncludeInputSlot { get; set; } = true;

    /// <summary>
    /// Gets or sets the child content of the field.
    /// ⚠️ If the <see cref="InputComponent"/> is not set, you must set the `id="@Id"` and `slot="@FluentSlot.FieldInput"` parameters in YOUR input component.
    /// </summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    /// <inheritdoc cref="IFluentField.Message"/>
    [Parameter]
    public string? Message { get; set; }

    /// <inheritdoc cref="IFluentField.MessageIcon"/>
    [Parameter]
    public Icon? MessageIcon { get; set; }

    /// <inheritdoc cref="IFluentField.MessageTemplate"/>
    [Parameter]
    public RenderFragment? MessageTemplate { get; set; }

    /// <inheritdoc cref="IFluentField.MessageCondition" />
    [Parameter]
    public Func<IFluentField, bool>? MessageCondition { get; set; }

    /// <inheritdoc cref="IFluentField.MessageState"/>
    [Parameter]
    public MessageState? MessageState { get; set; }

    /// <inheritdoc cref="IFluentField.LabelInfo"/>
    [Parameter]
    public ILabelInfo? LabelInfo { get; set; }

    /// <summary>
    /// Gets or sets the <see cref="FieldSize"/> of the label in the field.
    /// </summary>
    [Parameter]
    public FieldSize? Size { get; set; }

    private FluentFieldParameterSelector Parameters => new(this, Localizer);

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        base.OnParametersSet();

        var fieldAccessor = ValueExpression ?? InputComponent?.ValueExpression;

        if (fieldAccessor is null)
        {
            _hasFieldIdentifier = false;
            _previousFieldAccessor = null;
        }
        else
        {
            if (fieldAccessor != _previousFieldAccessor)
            {
                _fieldIdentifier = CreateFieldIdentifier(fieldAccessor);
                _previousFieldAccessor = fieldAccessor;
            }

            _hasFieldIdentifier = true;
        }

        if (CurrentEditContext != _previousEditContext)
        {
            DetachValidationStateChangedListener();
            if (CurrentEditContext is not null)
            {
                CurrentEditContext.OnValidationStateChanged += _validationStateChangedHandler;
            }

            _previousEditContext = CurrentEditContext;
        }
    }

    /// <inheritdoc />
    public override ValueTask DisposeAsync()
    {
        DetachValidationStateChangedListener();
        GC.SuppressFinalize(this);
        return base.DisposeAsync();
    }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);

        if (firstRender)
        {
            // Only for FluentTextInput, FluentTextArea and FluentNumberInput
            if (InputComponent is IFluentControlAriaLabel)
            {
                // The <label> rendered above targets the wrapped component's host element (e.g. <fluent-text-input>),
                // but the real focusable control lives inside that host's shadow DOM and has no accessible name of its
                // own: light-DOM `for`/`aria-labelledby` cannot cross the shadow boundary. Rather than relying on each
                // component's internal (and inconsistent) shadow-DOM label, push a plain-text `aria-label` directly onto
                // the shadow ".control" element, the same way for every wrapped component.
                var ariaLabel = GetControlAriaLabel();
                var targetId = GetId("input");

                if (string.IsNullOrEmpty(targetId) || string.IsNullOrEmpty(ariaLabel))
                {
                    return;
                }

                await JSRuntime.InvokeFluentVoidAsync("Microsoft.FluentUI.Blazor.Utilities.Attributes.copyToShadow", targetId, ".control", "aria-label", ariaLabel);
            }
        }
    }

    /// <summary>
    /// Computes the plain-text accessible name to apply to the wrapped control, from <see cref="IFluentField.Label"/>
    /// (⚠️ <see cref="IFluentField.LabelTemplate"/> and <see cref="IFluentField.LabelInfo"/> are not plain text and
    /// are not reflected here), suffixed with the localized "required" indicator when applicable.
    /// </summary>
    private string? GetControlAriaLabel()
    {
        var label = (InputComponent as IFluentControlAriaLabel)?.AriaLabel ?? Parameters.Label;

        if (string.IsNullOrWhiteSpace(label))
        {
            return null;
        }

        return label + (Parameters.Required == true ? $", {Localizer[Localization.LanguageResource.FluentInputBase_Required]}" : string.Empty);
    }

    internal string? GetId(string slot)
    {
        // Wrapper of an FieldInput component
        if (Parameters.HasInputComponent)
        {
            var id = (string.IsNullOrEmpty(ForId) ? Id : ForId) ?? _defaultId;
            return slot switch
            {
                "field" => $"{id}-field",
                "input" => $"{id}",
                "label" => $"{id}-label",
                "message" => $"{id}-message",
                _ => throw new ArgumentException($"Invalid slot: {slot}"),
            };
        }

        // Standalone FluentField
        return slot switch
        {
            "field" => Id,
            "input" => string.IsNullOrEmpty(ForId) ? $"{Id ?? _defaultId}-input" : ForId,
            "label" => string.IsNullOrEmpty(Id) ? null : $"{Id}-label",
            "message" => $"{Id ?? _defaultId}-message",
            _ => throw new ArgumentException($"Invalid slot: {slot}"),
        };
    }

    private bool HasLabel
        => !string.IsNullOrWhiteSpace(Parameters.Label)
        || Parameters.LabelTemplate is not null
        || Parameters.HasLabelInfo;

    private bool HasMessage
        => !string.IsNullOrWhiteSpace(Parameters.Message)
        || Parameters.MessageTemplate is not null
        || Parameters.MessageIcon is not null
        || Parameters.MessageState is not null;

    private bool HasValidationMessages => ValidationMessages.Any();

    /// <summary>
    /// Gets the state of the message, from <see cref="IFluentField.MessageState"/> or its icon;
    /// <see langword="null"/> for a message without a state.
    /// </summary>
    private MessageState? CurrentMessageState
        => Parameters.MessageState
        ?? (Parameters.MessageIcon == FluentStatus.ErrorIcon ? Components.MessageState.Error
            : Parameters.MessageIcon == FluentStatus.WarningIcon ? Components.MessageState.Warning
            : Parameters.MessageIcon == FluentStatus.SuccessIcon ? Components.MessageState.Success
            : null);

    /// <summary>
    /// Gets the state used to announce the message and to mark the control as invalid: the state of the message,
    /// or, for messages built from several conditions, the most severe state among them.
    /// </summary>
    private MessageState? AnnouncedMessageState
        => CurrentMessageState
        ?? FluentFieldCondition.GetCombinedState(InputComponent ?? this, Parameters.MessageTemplate);

    /// <summary>
    /// Gets a value indicating whether the message itself is an error, so it is shown in the error color.
    /// </summary>
    private bool IsErrorMessage => CurrentMessageState == Components.MessageState.Error;

    /// <summary>
    /// Gets how assistive technologies announce a message in the given state (see <see cref="LibraryFieldOptions"/>).
    /// </summary>
    private AriaLive GetAnnouncement(MessageState? state)
    {
        var options = Configuration.Field;
        return state switch
        {
            Components.MessageState.Error => options.ErrorMessageAnnouncement,
            Components.MessageState.Warning => options.WarningMessageAnnouncement,
            Components.MessageState.Success => options.SuccessMessageAnnouncement,
            _ => options.InfoMessageAnnouncement,
        };
    }

    /// <summary>
    /// Gets the role of a message announced with <paramref name="announcement"/>:
    /// <c>alert</c> when assertive, <c>status</c> when polite, none when off.
    /// </summary>
    private static string? GetMessageRole(AriaLive announcement) => announcement switch
    {
        AriaLive.Assertive => "alert",
        AriaLive.Polite => "status",
        _ => null,
    };

    /// <summary>
    /// Gets the <c>aria-live</c> value of a message announced with <paramref name="announcement"/>; none when off.
    /// </summary>
    private static string? GetMessageAriaLive(AriaLive announcement)
        => announcement == AriaLive.Off ? null : announcement.ToAttributeValue();

    /// <summary>
    /// Gets the <c>data-message-state</c> value read by the field script (only <c>error</c> marks the control invalid).
    /// </summary>
    private static string? GetMessageStateValue(MessageState? state) => state switch
    {
        Components.MessageState.Error => "error",
        Components.MessageState.Warning => "warning",
        Components.MessageState.Success => "success",
        _ => null,
    };

    private bool HasMessageOrCondition
       => HasMessage || Parameters.MessageCondition is not null;

    private IEnumerable<string> ValidationMessages => _hasFieldIdentifier && CurrentEditContext is not null
        ? CurrentEditContext.GetValidationMessages(_fieldIdentifier)
        : [];

    internal static FieldIdentifier CreateFieldIdentifier(LambdaExpression accessor)
    {
        var accessorBody = accessor.Body;
        while (accessorBody is UnaryExpression { NodeType: ExpressionType.Convert or ExpressionType.ConvertChecked } unaryExpression)
        {
            accessorBody = unaryExpression.Operand;
        }

        // Delegate indexer and array access parsing to Blazor:
        // https://github.com/dotnet/aspnetcore/blob/v8.0.0/src/Components/Forms/src/FieldIdentifier.cs#L139-L147
        return FieldIdentifier.Create(
            Expression.Lambda<Func<object?>>(Expression.Convert(accessorBody, typeof(object))));
    }

    private void DetachValidationStateChangedListener()
    {
        if (_previousEditContext is not null)
        {
            _previousEditContext.OnValidationStateChanged -= _validationStateChangedHandler;
        }
    }

    internal static RenderFragment? CreateIcon(Icon? icon)
    {
        if (icon is null)
        {
            return null;
        }

        return builder =>
        {
            builder.OpenComponent(0, typeof(FluentIcon<Icon>));
            builder.AddAttribute(1, "Value", icon);
            builder.AddAttribute(2, "Width", "12px");
            builder.AddAttribute(3, "Margin", "0px 4px 0 0");
            builder.CloseComponent();
        };
    }
}
