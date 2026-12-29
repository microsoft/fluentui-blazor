import { Microsoft as LoggerFile } from './Utilities/Logger';
import { Microsoft as ThemeFile } from './Utilities/Theme';
import { Microsoft as FluentUIComponentsFile } from './FluentUIWebComponents';
import { Microsoft as FluentUIWebComponentsOverrideFile } from './FluentUIWebComponentsOverride';
import { Microsoft as FluentPageScriptFile } from './Components/PageScript/FluentPageScript';
import { Microsoft as FluentPopoverFile } from './Components/Popover/FluentPopover';
import { Microsoft as FluentOverlayFile } from './Components/Overlay/FluentOverlay';
import { Microsoft as FluentOverflowFile } from './Components/Overflow/FluentOverflow';
import { Microsoft as FluentOverflowPopupFile } from './Components/Overflow/FluentOverflowPopup';
import { Microsoft as FluentToastFile } from './Components/Toast/FluentToast';
import { Microsoft as FluentUIStylesFile } from './FluentUIStyles';
import { Microsoft as FluentUICustomEventsFile } from './FluentUICustomEvents';
import { Microsoft as FluentLayoutFile } from './Components/Layout/FluentLayout';
import { StartedMode } from './d-ts/StartedMode';

export namespace Microsoft.FluentUI.Blazor.Startup {

  // Alias
  import Logger = LoggerFile.FluentUI.Blazor.Utilities.Logger;
  import FluentUIComponents = FluentUIComponentsFile.FluentUI.Blazor.FluentUIWebComponents;
  import FluentUIOverride = FluentUIWebComponentsOverrideFile.FluentUI.Override;
  import FluentPageScript = FluentPageScriptFile.FluentUI.Blazor.Components.PageScript;
  import FluentPopover = FluentPopoverFile.FluentUI.Blazor.Components.Popover;
  import FluentOverlay = FluentOverlayFile.FluentUI.Blazor.Components.Overlay;
  import FluentOverflow = FluentOverflowFile.FluentUI.Blazor.Components.Overflow;
  import FluentOverflowPopup = FluentOverflowPopupFile.FluentUI.Blazor.Components.OverflowPopup;
  import FluentToast = FluentToastFile.FluentUI.Blazor.Components.Toast;
  import FluentUIStyles = FluentUIStylesFile.FluentUI.Blazor.FluentUIStyles;
  import FluentUICustomEvents = FluentUICustomEventsFile.FluentUI.Blazor.FluentUICustomEvents;
  import FluentLayout = FluentLayoutFile.FluentUI.Blazor.Components.Layout;

  var beforeStartCalled = false;
  var afterStartedCalled = false;

  /**
   * Function to run before the Blazor application starts. This function is called only once.
   */
  export function beforeStart(options: WebStartOptions, mode: StartedMode) {
    if (beforeStartCalled) return;
    Logger.debug(`beforeStart mode "${mode}"`, options);

    // Apply theme as early as possible to reduce FOUC
    ThemeFile.FluentUI.Blazor.Utilities.Theme.initializeThemeSettings();
    ThemeFile.FluentUI.Blazor.Utilities.Theme.addSystemThemeChangeListener();

    // Define Fluent UI components
    FluentUIComponents.defineComponents();

    // Override Fluent UI components to use Blazor's features
    FluentUIOverride.overrideComponents();

    // Finishing
    beforeStartCalled = true;
  }

  /**
   * Function to run after the Blazor application starts. This function is called only once.
   */
  export function afterStarted(blazor: Blazor, mode: StartedMode) {
    if (afterStartedCalled) return;
    Logger.debug(`afterStarted mode "${mode}"`, blazor);

    // Update the default FluentUI Blazor styles to the document
    FluentUIStyles.applyStyles();

    // Wire up hamburger menus even when statically rendered (no interactive render mode)
    FluentLayout.LayoutAutoInitialize();

    // Initialize Fluent UI theme
    blazor.theme = ThemeFile.FluentUI.Blazor.Utilities.Theme;
    ThemeFile.FluentUI.Blazor.Utilities.Theme.addMediaQueriesListener();

    // Initialize all custom components
    FluentPageScript.registerComponent(blazor, mode);
    FluentPopover.registerComponent(blazor, mode);
    FluentOverlay.registerComponent(blazor, mode);
    FluentOverflow.registerComponent(blazor, mode);
    FluentOverflowPopup.registerComponent(blazor, mode);
    FluentToast.registerComponent(blazor, mode);
    // [^^ Add your other custom components before this line ^^]

    // Register all custom events
    FluentUICustomEvents.Accordion(blazor);
    FluentUICustomEvents.DialogToggle(blazor);
    FluentUICustomEvents.PopoverToggle(blazor);
    FluentUICustomEvents.MenuItem(blazor);
    FluentUICustomEvents.DropdownList(blazor);
    FluentUICustomEvents.Tabs(blazor);
    FluentUICustomEvents.RadioGroup(blazor);
    FluentUICustomEvents.TreeView(blazor);
    FluentUICustomEvents.TextInput(blazor);
    FluentUICustomEvents.CloseColumnHeaderUI(blazor);
    FluentUICustomEvents.Overflow(blazor);
    // [^^^ Add your other custom events before this line ^^^]

    if (blazor.addEventListener && typeof blazor.addEventListener === 'function') {
      blazor.addEventListener('enhancedload', () => {
        FluentUIStyles.reapplyStyles();
        FluentLayout.LayoutAutoInitialize();
      });
    }

    // Finishing
    afterStartedCalled = true;
  }

  /**
   * Blazor methods: don't use these directly, use the beforeStart or afterStart methods instead.
   */
  export const beforeWebStart = (options: WebStartOptions) => beforeStart(options, StartedMode.Web);
  export const beforeWebAssemblyStart = (options: WebStartOptions) => beforeStart(options, StartedMode.Wasm);
  export const beforeServerStart = (options: WebStartOptions) => beforeStart(options, StartedMode.Server);
  export const afterWebStarted = (blazor: Blazor) => afterStarted(blazor, StartedMode.Web);
  export const afterWebAssemblyStarted = (blazor: Blazor) => afterStarted(blazor, StartedMode.Wasm);
  export const afterServerStarted = (blazor: Blazor) => afterStarted(blazor, StartedMode.Server);
}
