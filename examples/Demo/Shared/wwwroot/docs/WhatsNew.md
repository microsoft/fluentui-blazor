## V4.14.6

### General

- Several updates related to package management and housekeeping
- IMPORTANT: Implement fix for **CVE-2026-118741** (([#5141](https://github.com/microsoft/fluentui-blazor/pull/5141)))

### Components

- \[AutoComplete\] Port v5 change to focus selected value when opening single-select ([5702](https://github.com/microsoft/fluentui-blazor/pull/5702))

## V4.14.5

### General

- Pin GitHub Actions to full-length commit SHAs ([#5141](https://github.com/microsoft/fluentui-blazor/pull/5141))
- Several updates related to package management and housekeeping

### Components

- \[AnchoredRegion\] Fix focus across shadow DOM and inline popups ([#5041](https://github.com/microsoft/fluentui-blazor/pull/5041))
- \[DataGrid\] Fix column width popup focus on tab navigation ([#5003](https://github.com/microsoft/fluentui-blazor/pull/5003))
- \[Dialog\] Marshal dialog provider Add/Update onto sync context ([#5301](https://github.com/microsoft/fluentui-blazor/pull/5301))

## V4.14.4

### General

- Fix symbol-publish gate in build-all-lib.yml to use a branch allowlist ([#4960](https://github.com/microsoft/fluentui-blazor/pull/4960))
- Bump js-yaml from 4.2.0 to 4.3.0 in /src/Core.Assets ([#5048](https://github.com/microsoft/fluentui-blazor/pull/5048))
- Update devDependencies to latest versions ([#5050](https://github.com/microsoft/fluentui-blazor/pull/5050))

### Components

- \[AnchoredRegion\] Fix focus across shadow DOM and inline popups ([#5041](https://github.com/microsoft/fluentui-blazor/pull/5041))
- \[DataGrid\] Fix column width popup focus on tab navigation ([#5003](https://github.com/microsoft/fluentui-blazor/pull/5003))
- \[DataGrid\] Fix issue #5026 (from Aspire) ([#5028](https://github.com/microsoft/fluentui-blazor/pull/5028))
- \[Dialog\] Add DynamicDependency to prevent trimming ([#5009](https://github.com/microsoft/fluentui-blazor/pull/5009))
- \[Menu\] Unregister disposed menu instances ([#5035](https://github.com/microsoft/fluentui-blazor/pull/5035))

### Icons and Emoji

- Update to Fluent UI System Icons 1.1.334

See the commit history in the Fluent UI System Icons repository [commit history](https://github.com/microsoft/fluentui-system-icons/commits/main/) for the full list of changes.

## V4.14.3

### Components

- \[Chore\] Publish symbols from CI builds to internal symbol server ([#4910](https://github.com/microsoft/fluentui-blazor/pull/4910))
- \[Chore\] Update dependencies in package.json ([#4946](https://github.com/microsoft/fluentui-blazor/pull/4946))
- \[Docs\] Update link to v5 docs ([#4927](https://github.com/microsoft/fluentui-blazor/pull/4927))

### Icons and Emoji

- Update to Fluent UI System Icons 1.1.330

See the commit history in the Fluent UI System Icons repository [commit history](https://github.com/microsoft/fluentui-system-icons/commits/main/) for the full list of changes.

## V4.14.2

### Components

- \[Select\] Fix selected items color ([#4760](https://github.com/microsoft/fluentui-blazor/pull/4760))
- \[DesignTheme\] Tolerate blocked localStorage during startup ([#4857](https://github.com/microsoft/fluentui-blazor/pull/4857))

### Icons and Emoji

- Update to Fluent UI System Icons 1.1.326

See the commit history in the Fluent UI System Icons repository [commit history](https://github.com/microsoft/fluentui-system-icons/commits/main/) for the full list of changes.

## V4.14.1

### General

- \[General\] Fix index.ts section causing "Illegal constructor" on older iOS devices ([#4531](https://github.com/microsoft/fluentui-blazor/pull/4531))
- \[General\] Bump minimatch from 3.1.2 to 3.1.5 in /src/Core.Assets ([#4586](https://github.com/microsoft/fluentui-blazor/pull/4586))
- \[General\] fix: rename `dateselected` custom event to `fluentdateselected` to resolve .NET 11 exception ([#4605](https://github.com/microsoft/fluentui-blazor/pull/4605))
- \[General\] fix: rename custom events matching browserEventName to use fluent prefix ([#4609](https://github.com/microsoft/fluentui-blazor/pull/4609))
- \[General\] Add accent-color in reboot.css ([#4614](https://github.com/microsoft/fluentui-blazor/pull/4614))
- \[General\] Bump flatted from 3.3.1 to 3.4.2 in /src/Core.Assets ([#4638](https://github.com/microsoft/fluentui-blazor/pull/4638))
- \[General\] Bump picomatch from 2.3.1 to 2.3.2 in /src/Core.Assets ([#4646](https://github.com/microsoft/fluentui-blazor/pull/4646))

### Demo site and documentation

- \[Docs\] Update keycode docs to reflect latest interface ([#4522](https://github.com/microsoft/fluentui-blazor/pull/4522))
- \[Docs\] Add note about render mode and required interactivity ([#4540](https://github.com/microsoft/fluentui-blazor/pull/4540))
- \[Docs\] Fix incorrect Icon in search after Navigation ([#4641](https://github.com/microsoft/fluentui-blazor/pull/4641))

### Components

- \[AppBar\] Make OnClick close popover ([#4518](https://github.com/microsoft/fluentui-blazor/pull/4518))
- \[DataGrid\] Add OnSortChanged event callback ([#4573](https://github.com/microsoft/fluentui-blazor/pull/4573))
- \[DataGrid\] Fix SelectedItems getting unselected when using pagination (and virtualization) ([#4623](https://github.com/microsoft/fluentui-blazor/pull/4623))
- \[DataGrid\] Improve initial load performance ([#4680](https://github.com/microsoft/fluentui-blazor/pull/4680))
- \[Dialog\] Update docs ([#4625](https://github.com/microsoft/fluentui-blazor/pull/4625))
- \[MessageBar\] Fix NullReferenceException in MessageService ([#4680](https://github.com/microsoft/fluentui-blazor/pull/4680))
- \[NavGroup\] Fix disabled state for top-level `FluentNavGroup` ([#4647](https://github.com/microsoft/fluentui-blazor/pull/4647))
- \[NavGroup\] Apply font opacity instead of color ([#4648](https://github.com/microsoft/fluentui-blazor/pull/4648))
- \[NavGroup\] Pass CustomColor on to icon for NavGroup ([#4695](https://github.com/microsoft/fluentui-blazor/pull/4695))
- \[Popover\] Allow tabbing inside open anchored regions, support keyboard accessible navigation for popover ([#4561](https://github.com/microsoft/fluentui-blazor/pull/4561))
- \[SplashScreen\] Mark sync methods as Obsolete ([#4644](https://github.com/microsoft/fluentui-blazor/pull/4644))
- \[Tabs\] Call HandleOnTabChange when changing to a tab through the menu ([#4564](https://github.com/microsoft/fluentui-blazor/pull/4564))
- \[Templates\] Fix 404 in WebAssembly templates ([#4578](https://github.com/microsoft/fluentui-blazor/pull/4578))

### Icons and Emoji

- Update to Fluent UI System Icons 1.1.324

See the commit history in the Fluent UI System Icons repository [commit history](https://github.com/microsoft/fluentui-system-icons/commits/main/) for the full list of changes.

## V4.14.0

### General

- \[General\] Pimp the publish local script ([#4363](https://github.com/microsoft/fluentui-blazor/pull/4363))
- \[General\] Apply fix for using latest SDKs when publishing ([#4429](https://github.com/microsoft/fluentui-blazor/pull/4429))

### Demo site and documentation

- Update issue reporting guidelines in README ([#4502](https://github.com/microsoft/fluentui-blazor/pull/4502))
- \[Docs\] Typos on RebootPage ([#4389](https://github.com/microsoft/fluentui-blazor/pull/4389))
- \[Docs\] Fix notification center demo issues ([#4493](https://github.com/microsoft/fluentui-blazor/pull/4493))
- \[Docs\] Update docs for MessageBox result return values ([#4403](https://github.com/microsoft/fluentui-blazor/pull/4403))
- \[Docs\] Add note about multiple parameter in listbox ([#4514](https://github.com/microsoft/fluentui-blazor/pull/4514))

### Components

- \[AppBar\] Fix AppBarItem OnClick not being handled in popover ([#4421](https://github.com/microsoft/fluentui-blazor/pull/4421))
- \[DataGrid\] Add Hierarchical DataGrid functionality ([#4484](https://github.com/microsoft/fluentui-blazor/pull/4484))
- \[DataGrid\] Fix resize indicator height (when ResizeColumnOnAllRows is true) ([#4383](https://github.com/microsoft/fluentui-blazor/pull/4383))
- \[DataGrid\] Fix RTL resize behavior ([#4453](https://github.com/microsoft/fluentui-blazor/pull/4453))
- \[DataGrid\] Fix SelectColumn issue ([#4491](https://github.com/microsoft/fluentui-blazor/pull/4491))
- \[DataGrid\] Improve Script ([#4500](https://github.com/microsoft/fluentui-blazor/pull/4500))
- \[DatePicker\] Prevent silently ignoring date formatting failures ([#4496](https://github.com/microsoft/fluentui-blazor/pull/4496))
- \[MessageBar\] HTML and Script can be injected into MessageBar Title ([#4414](https://github.com/microsoft/fluentui-blazor/pull/4414))
- \[Overlay\] Use CultureInfo.InvariantCulture for background-color and z-index ([#4366](https://github.com/microsoft/fluentui-blazor/pull/4366))
- \[ProfileMenu\] Change tabindex to 0 ([#4398](https://github.com/microsoft/fluentui-blazor/pull/4398))
- \[Templates\] Remove NotFound components from the .NET 10 Microsoft.NET.Sdk.BlazorW… ([#4417](https://github.com/microsoft/fluentui-blazor/pull/4417))

### Icons and Emoji

- Update to Fluent UI System Icons 1.1.318
    See the commit history in the Fluent UI System Icons repository [commit history](https://github.com/microsoft/fluentui-system-icons/commits/main/) for the full list of changes.

--------------

## V4.13.2

### General

- \[Chore\] Use NET 10 GA SDK ([#4279](https://github.com/microsoft/fluentui-blazor/pull/4279))
- \[Chore\] Fix CodeQL ([#4315](https://github.com/microsoft/fluentui-blazor/pull/4315))
- \[Chore\] Configure Dependabot settings ([#4320](https://github.com/microsoft/fluentui-blazor/pull/4320))
- \[Templates\] Fix .net10 web app rename issue ([#4310](https://github.com/microsoft/fluentui-blazor/pull/4310))
- \[Templates\] Fix Client projects in Web App templates ([#4328](https://github.com/microsoft/fluentui-blazor/pull/4328))
- \[Templates\] Adjust _Imports include condition ([#4329](https://github.com/microsoft/fluentui-blazor/pull/4329))
- \[Templates\] Fix icon in Web App 9 and 10 templates ([#4337](https://github.com/microsoft/fluentui-blazor/pull/4337))

### Components

- \[AccordionItem\] Add HeadingTooltip parameter ([#4306](https://github.com/microsoft/fluentui-blazor/pull/4306))
- \[Combobox\] Fix binding to a value not in the list items ([#4353](https://github.com/microsoft/fluentui-blazor/pull/4353))
- \[Dialog\] Fix error when module hasn't finished loading ([#4324](https://github.com/microsoft/fluentui-blazor/pull/4324))
- \[Dialog\] Update methods to accept an IDialogReference interface ([#4316](https://github.com/microsoft/fluentui-blazor/pull/4316))
- \[DataGrid\] Add a SelectColumn Comparer property ([#4344](https://github.com/microsoft/fluentui-blazor/pull/4344))
- \[DataGrid\] Asynchronous IQueryable based loading enhancements ([#4343](https://github.com/microsoft/fluentui-blazor/pull/4343))
- \[Grid\] Use more presice values for width percentages ([#4299](https://github.com/microsoft/fluentui-blazor/pull/4299))
- \[SortableList\] Handle JS errors in a better way ([#4286](https://github.com/microsoft/fluentui-blazor/pull/4286))
- \[Splitter\] Add support for touch events ([#4338](https://github.com/microsoft/fluentui-blazor/pull/4338))

### Icons and Emoji

- Update to Fluent UI System Icons 1.1.315
    See the commit history in the Fluent UI System Icons repository [commit history](https://github.com/microsoft/fluentui-system-icons/commits/main/) for the full list of changes.

--------------

## V4.13.1

### General

- \[General\] Fix ADO pipelines ([#4227](https://github.com/microsoft/fluentui-blazor/pull/4227))  
- \[Templates\] Fix .NET 10 Web App template ([#4242](https://github.com/microsoft/fluentui-blazor/pull/4242))  

### Components

- \[AutoComplete\] Override FocusAsync in FluentAutoComplete ([#4230](https://github.com/microsoft/fluentui-blazor/pull/4230))  
- \[Combobox\] Fix presetting option ([#4255](https://github.com/microsoft/fluentui-blazor/pull/4255))  
- \[Menu\] Add null checks for modules on DisposeAsync ([#4249](https://github.com/microsoft/fluentui-blazor/pull/4249))  
- \[Menu\] Fix dispose error ([#4256](https://github.com/microsoft/fluentui-blazor/pull/4256))  
- \[Menu\] More fixes for dispose error ([#4258](https://github.com/microsoft/fluentui-blazor/pull/4258))  

### Icons and Emoji

- Update to Fluent UI System Icons 1.1.311
    See the commit history in the Fluent UI System Icons repository [commit history](https://github.com/microsoft/fluentui-system-icons/commits/main/) for the full list of changes.

-------------

## V4.13.0

### General

- \[General\] Add ReDoS protection for regex matching and nit fixes. ([#4124](https://github.com/microsoft/fluentui-blazor/pull/4124))
- \[General\] Re-add net10.0 TFM and update to latest SDKs/NuGet packages ([#4141](https://github.com/microsoft/fluentui-blazor/pull/4141))
- \[General\] Update GH Actions ([#4016](https://github.com/microsoft/fluentui-blazor/pull/4016))
- \[General\] Workflow maintenance ([#4130](https://github.com/microsoft/fluentui-blazor/pull/4130))
- \[General\] Add es metadata ([#4131](https://github.com/microsoft/fluentui-blazor/pull/4131))
- \[General\] Add PDB config ([#4079](https://github.com/microsoft/fluentui-blazor/pull/4079))
- \[General\] CodeQL - Update .NET SDK ([#4199](https://github.com/microsoft/fluentui-blazor/pull/4199))
- \[General\] Pipeline - Add PublishSymbols ([#4076](https://github.com/microsoft/fluentui-blazor/pull/4076))
- \[General\] Update codeql-analysis.yml ([#4075](https://github.com/microsoft/fluentui-blazor/pull/4075))
- \[General\] Update README.md ([#4065](https://github.com/microsoft/fluentui-blazor/pull/4065))
- \[General\] Update VSCode settings and add demo server configuration ([#4115](https://github.com/microsoft/fluentui-blazor/pull/4115))

### Components

- \[AppBar\] Add TryGetValue and Apps.ContainsKey ([#4146](https://github.com/microsoft/fluentui-blazor/pull/4146))
- \[Autocomplete\] Add a ShowProgressIndicator parameter + Breaking change ([#4042](https://github.com/microsoft/fluentui-blazor/pull/4042))
- \[AutoComplete\] Invalid aria-controls reference in Autocomplete popup rendering ([#4117](https://github.com/microsoft/fluentui-blazor/pull/4117))
- \[AutoComplete\] Override FocusAsync in FluentAutoComplete ([#4230](https://github.com/microsoft/fluentui-blazor/pull/4230))
- \[DataGrid\] Add MinWidth parameter to ColumnBase  ([#4112](https://github.com/microsoft/fluentui-blazor/pull/4112))
- \[DataGrid\] Add public Columns property to DataGridRow and Column property to DataGridCell for easier column access ([#4036](https://github.com/microsoft/fluentui-blazor/pull/4036))
- \[DataGrid\] Asynchronous IQueryable based loading and error handling UI feedback ([#4177](https://github.com/microsoft/fluentui-blazor/pull/4177))
- \[DataGrid\] Fix invalid optimization when using Virtualize icw ItemsProvider ([#4172](https://github.com/microsoft/fluentui-blazor/pull/4172))
- \[DataGrid\] Fix potential RTL error ([#4048](https://github.com/microsoft/fluentui-blazor/pull/4048))
- \[DataGrid\] Make resize menu work in 'Table' mode ([#4116](https://github.com/microsoft/fluentui-blazor/pull/4116))
- \[DataGrid\] Optimize style for rendering cell ([#4178](https://github.com/microsoft/fluentui-blazor/pull/4178))
- \[DatePicker & TimePicker\] Fix FocusAsync throwing null exception ([#4167](https://github.com/microsoft/fluentui-blazor/pull/4167))
- \[DatePicker\] Allow to prevent scrolling on focus ([#4168](https://github.com/microsoft/fluentui-blazor/pull/4168))
- \[DesignTheme\] Only write data-theme when mode is changed ([#4105](https://github.com/microsoft/fluentui-blazor/pull/4105))
- \[Dialog\] Add way to specify header title typography ([#4132](https://github.com/microsoft/fluentui-blazor/pull/4132))
- \[Dialog\] Return focus when dialog is closed to element focused before open ([#4095](https://github.com/microsoft/fluentui-blazor/pull/4095))
- \[Drag&Drop\] Add stopPropagation to DropZone ([#4045](https://github.com/microsoft/fluentui-blazor/pull/4045))
- \[FluentKeyCode\] Fix DisposeAsync issue in MAUI ([#4088](https://github.com/microsoft/fluentui-blazor/pull/4088))
- \[Inputs\] Fix wrong active size for mobile devices ([#4122](https://github.com/microsoft/fluentui-blazor/pull/4122))
- \[Internal\] Update CodeQL ([#4210](https://github.com/microsoft/fluentui-blazor/pull/4210))
- \[List\] Add an `OptionTitle` attribute ([#4147](https://github.com/microsoft/fluentui-blazor/pull/4147))
- \[List\] Fix for default selection options ([#4135](https://github.com/microsoft/fluentui-blazor/pull/4135))
- \[MenuButton\] Accessibility fixes and allow custom button content ([#4093](https://github.com/microsoft/fluentui-blazor/pull/4093))
- \[MenuButton\] Add `UseMenuService` parameter to configure Menu ([#4219](https://github.com/microsoft/fluentui-blazor/pull/4219))
- \[MenuButton\] Finalize work on a11y fixes and custom button content ([#4221](https://github.com/microsoft/fluentui-blazor/pull/4221))
- \[MenuButton\] Pass through Class ([#4038](https://github.com/microsoft/fluentui-blazor/pull/4038))
- \[MenuItem\] trigger OnClick on FluentMenuItem when enter is pressed onkeydown ([#4032](https://github.com/microsoft/fluentui-blazor/pull/4032))
- \[NavMenu\] Fix display of submenu in collapsed state ([#4171](https://github.com/microsoft/fluentui-blazor/pull/4171))
- \[NumberField\] Make it work with data-enhance in SSR mode ([#4181](https://github.com/microsoft/fluentui-blazor/pull/4181))
- \[Paginator\] Fix for not applying custom classes ([#4207](https://github.com/microsoft/fluentui-blazor/pull/4207))
- \[ProfileMenu\] Toggle open on enter/space key press ([#4104](https://github.com/microsoft/fluentui-blazor/pull/4104))
- \[Property Column\] Remove boxing when formatting the property. ([#4070](https://github.com/microsoft/fluentui-blazor/pull/4070))
- \[Templates\] Updates and add .NET 10 versions ([#4025](https://github.com/microsoft/fluentui-blazor/pull/4025))
- \[Toast\] Add Class & Style properties ([#4170](https://github.com/microsoft/fluentui-blazor/pull/4170))
- \[Toast\] Change DynamicDependency  ([#4106](https://github.com/microsoft/fluentui-blazor/pull/4106))

### Demo site and documentation

- \[Docs\] Add documentation for nested drag & drop containers ([#4050](https://github.com/microsoft/fluentui-blazor/pull/4050))
- \[Docs\] Add extra info for list selection. ([#4192](https://github.com/microsoft/fluentui-blazor/pull/4192))
- \[Docs\] Update NodeJS version and fix note ([#4083](https://github.com/microsoft/fluentui-blazor/pull/4083))
- \[Docs\] Update README.md ([#4021](https://github.com/microsoft/fluentui-blazor/pull/4021))
- \[Docs\] Use https instead of http for GitHub link ([#4121](https://github.com/microsoft/fluentui-blazor/pull/4121))

### Icons and Emoji

- \[Icons\] Allow GetInstance to find icons regardless of casing ([#4179](https://github.com/microsoft/fluentui-blazor/pull/4179))
- Update to Fluent UI System Icons 1.1.311
    See the commit history in the Fluent UI System Icons repository [commit history](https://github.com/microsoft/fluentui-system-icons/commits/main/) for the full list of changes.

--------------

## V4.12.1

### General

- \[General\] Add file header to all .cs files ([#3946](https://github.com/microsoft/fluentui-blazor/pull/3946))
- \[General\] Update the issue template ([#3995](https://github.com/microsoft/fluentui-blazor/pull/3995))
- \[General\] Update to latest SDKs and NuGet packages ([#4006](https://github.com/microsoft/fluentui-blazor/pull/4006))

### Components

- \[Autocomplete\] Fix keyboard usage in Single mode ([#3930](https://github.com/microsoft/fluentui-blazor/pull/3930))
- \[AutoComplete\] Only render placeholder attribute when the parameter is provided ([#3919](https://github.com/microsoft/fluentui-blazor/pull/3919))
- \[DataGrid\] Add IsFixed parameter ([#3927](https://github.com/microsoft/fluentui-blazor/pull/3927))
- \[DataGrid\] Add parameter to configure full column resize ([#3903](https://github.com/microsoft/fluentui-blazor/pull/3903))
- \[DataGrid\] Fix header not being sticky in certain situations ([#3890](https://github.com/microsoft/fluentui-blazor/pull/3890))
- \[DataGrid\] Make SelectColumn respond to programmatic changes in grid data ([#3949](https://github.com/microsoft/fluentui-blazor/pull/3949))
- \[DataGrid\] Set correct initial height for resize indicator ([#3965](https://github.com/microsoft/fluentui-blazor/pull/3965))
- \[MAUI\] Add DynamicDependency to DesignToken constructor ([#4005](https://github.com/microsoft/fluentui-blazor/pull/4005))
- \[NavLink\] Track active state for menu items with an OnClick handler ([#3999](https://github.com/microsoft/fluentui-blazor/pull/3999))
- \[NavLink\] Fix keyboard navigation not working for FluentNavLink inside a FluentNavGroup ([#3998](https://github.com/microsoft/fluentui-blazor/pull/3998))
- \[Select\] Use correct CSS variable for placeholder color ([#3941](https://github.com/microsoft/fluentui-blazor/pull/3941))
- \[SortableList\] Extend sortable list parameters ([#3891](https://github.com/microsoft/fluentui-blazor/pull/3891))
- \[Tabs\] Implement proper tab sizing ([#4002](https://github.com/microsoft/fluentui-blazor/pull/4002))
- \[Templates\] Updates to Aspire and WebAssembly templates ([#3945](https://github.com/microsoft/fluentui-blazor/pull/3945))
- \[TimePicker\] Fix the Time format when another culture is used, add TimeDisplay enum ([#3961](https://github.com/microsoft/fluentui-blazor/pull/3961))
- \[Toast\] Add DynamicDependency to prevent trimming errors ([#3994](https://github.com/microsoft/fluentui-blazor/pull/3994))

### Demo site and documentation

- \[Docs\] Add documentation for possible placeholder autocomplete conflicts ([#3923](https://github.com/microsoft/fluentui-blazor/pull/3923))
- \[Docs\] ComponentBase page add MultiLine to DataGrid ([#3983](https://github.com/microsoft/fluentui-blazor/pull/3983))
- \[Docs\] Fix mismatch in accordion docs between the code and the description. ([#3932](https://github.com/microsoft/fluentui-blazor/pull/3932))
- \[Docs\] Fix typo in AppBar demo ([#3924](https://github.com/microsoft/fluentui-blazor/pull/3924))
- \[Docs\] Remove Autofocus parameter to prevent scrolling ([#3922](https://github.com/microsoft/fluentui-blazor/pull/3922))
- \[Docs\] Update Card example ([#3909](https://github.com/microsoft/fluentui-blazor/pull/3909))

### Icons and Emoji

- Update to Fluent UI System Icons 1.1.306.
    See the commit history in the Fluent UI System Icons repository [commit history](https://github.com/microsoft/fluentui-system-icons/commits/main/) for the full list of changes.

-------------

## V4.12.0

### General

- \[General\] Use latest .NET SDKs (including .NET 10 preview 4)([#3789](https://github.com/microsoft/fluentui-blazor/pull/3789))

### Components

- \[AutoComplete\] Do not show previous/next when no option is selected ([#3780](https://github.com/microsoft/fluentui-blazor/pull/3780))
- \[Autocomplete\] Fix active highlight size for single-select mode ([#3819](https://github.com/microsoft/fluentui-blazor/pull/3819))
- \[AutoComplete\] Fix using different height for MaxAutoHeight (#3793) ([#3796](https://github.com/microsoft/fluentui-blazor/pull/3796))
- \[DataGrid\] Add UseMenuService parameter to override menu behavior ([#3862](https://github.com/microsoft/fluentui-blazor/pull/3862))
- \[DataGrid\] Make Select/Deselect all more robust ([#3866](https://github.com/microsoft/fluentui-blazor/pull/3866))
- \[DataGrid\] Refine logic that determines if the DataGrid data needs to be reloaded ([#3864](https://github.com/microsoft/fluentui-blazor/pull/3864))
- \[DataGrid\] Resize enhancements ([#3767](https://github.com/microsoft/fluentui-blazor/pull/3767))
- \[DataGrid\] Tweak new resize behavior ([#3787](https://github.com/microsoft/fluentui-blazor/pull/3787))
- \[DataGrid\] Use ColumnOptionsLabels.Icon in more places ([#3865](https://github.com/microsoft/fluentui-blazor/pull/3865))
- \[DataGrid\] Add `HeaderCellTitleTemplate` to `ColumnBase` ([#3860](https://github.com/microsoft/fluentui-blazor/pull/3860))
- \[DesignTheme\] Store selected color in GlobalState ([#3833](https://github.com/microsoft/fluentui-blazor/pull/3833))
- \[Lists\] Do not set internal value when using multiple ([#3835](https://github.com/microsoft/fluentui-blazor/pull/3835))
- \[MainLayout\] Remove double header reduction ([#3841](https://github.com/microsoft/fluentui-blazor/pull/3841))
- \[MenuButton\] Pass through AdditionalAttributes ([#3798](https://github.com/microsoft/fluentui-blazor/pull/3798))
- \[MenuProvider\] Pass through class and style from menu's. ([#3809](https://github.com/microsoft/fluentui-blazor/pull/3809))
- \[MultiSplitter\] Remove position from panel CSS ([#3870](https://github.com/microsoft/fluentui-blazor/pull/3870))
- \[SortableList\] Extend the CSS class with more predefined variables([#3877](https://github.com/microsoft/fluentui-blazor/pull/3877))
- \[Tabs\] Make initialization logic more robust ([#3878](https://github.com/microsoft/fluentui-blazor/pull/3878))

### Demo site and documentation

- \[Docs\] Add docs about `FluentEditForm` ([#3832](https://github.com/microsoft/fluentui-blazor/pull/3832))
- \[Docs\] Fix typo in InputFile documentation ([#3769](https://github.com/microsoft/fluentui-blazor/pull/3769))
- \[Docs\] Fix typo in Card documentation ([#3839](https://github.com/microsoft/fluentui-blazor/pull/3839))
- \[Docs\] Remove Autofocus to prevent scrolling in the docs (#3826) ([#3828](https://github.com/microsoft/fluentui-blazor/pull/3828))
- \[Docs\] Update reboot section for IIS hosting workaround ([#3788](https://github.com/microsoft/fluentui-blazor/pull/3788))

### Icons and Emoji

- Update to Fluent UI System Icons 1.1.302.
    See the commit history in the Fluent UI System Icons repository [commit history](https://github.com/microsoft/fluentui-system-icons/commits/main/) for the full list of changes.

## Before v4.12.0

For versions before 4.12, see the [What's New? (v4.0 - v4.11.9)](/WhatsNew-Before412) page.

## Archives

For versions before 4.0, see [What's new? (archives)](/WhatsNew-Archive) page.
