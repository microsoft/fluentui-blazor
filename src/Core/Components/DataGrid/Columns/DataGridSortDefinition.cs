// ------------------------------------------------------------------------
// This file is licensed to you under the MIT License.
// ------------------------------------------------------------------------

namespace Microsoft.FluentUI.AspNetCore.Components;

/// <summary>
/// Defines one level of a <see cref="FluentDataGrid{TGridItem}"/>'s <see cref="FluentDataGrid{TGridItem}.DefaultSort"/>.
/// It names its column rather than referencing it, so a sort can be defined before the grid has rendered its columns.
/// </summary>
/// <param name="ColumnIdOrTitle">The <see cref="ColumnBase{TGridItem}.ColumnId"/> of the column to sort by, or its
/// <see cref="ColumnBase{TGridItem}.Title"/> when the column has no <see cref="ColumnBase{TGridItem}.ColumnId"/>. A column
/// that has one is not found by its title. The comparison is case-sensitive. It cannot be empty.</param>
/// <param name="Direction">The direction to sort in. <see cref="DataGridSortDirection.Auto"/> sorts ascending.</param>
public sealed record DataGridSortDefinition(string ColumnIdOrTitle, DataGridSortDirection Direction = DataGridSortDirection.Ascending)
{
    /// <summary>
    /// Gets the <see cref="ColumnBase{TGridItem}.ColumnId"/> of the column to sort by, or its
    /// <see cref="ColumnBase{TGridItem}.Title"/> when the column has no <see cref="ColumnBase{TGridItem}.ColumnId"/>.
    /// </summary>
    // A name that matches no column is skipped by the grid, as the column may not be rendered, but an empty one is always
    // a mistake. Without an init accessor, a with expression cannot get around the check.
    public string ColumnIdOrTitle { get; } = !string.IsNullOrWhiteSpace(ColumnIdOrTitle)
        ? ColumnIdOrTitle
        : throw new ArgumentException("A sort definition must name a column by its ColumnId or Title.", nameof(ColumnIdOrTitle));
}
