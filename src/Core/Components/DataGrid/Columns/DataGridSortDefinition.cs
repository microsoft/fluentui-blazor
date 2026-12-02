// ------------------------------------------------------------------------
// This file is licensed to you under the MIT License.
// ------------------------------------------------------------------------

namespace Microsoft.FluentUI.AspNetCore.Components;

/// <summary>
/// Defines one level of a <see cref="FluentDataGrid{TGridItem}"/>'s <see cref="FluentDataGrid{TGridItem}.DefaultSort"/>.
/// It names its column rather than referencing it, so a sort can be defined before the grid has rendered its columns.
/// </summary>
/// <param name="ColumnId">The <see cref="ColumnBase{TGridItem}.ColumnId"/> of the column to sort by, or its
/// <see cref="ColumnBase{TGridItem}.Title"/> when it has no identifier. The comparison is case-sensitive.</param>
/// <param name="Direction">The direction to sort in. <see cref="DataGridSortDirection.Auto"/> sorts ascending.</param>
public sealed record DataGridSortDefinition(string ColumnId, DataGridSortDirection Direction = DataGridSortDirection.Ascending);
