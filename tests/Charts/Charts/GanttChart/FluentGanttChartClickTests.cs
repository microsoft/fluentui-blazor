// ------------------------------------------------------------------------
// This file is licensed to you under the MIT License.
// ------------------------------------------------------------------------

using Microsoft.AspNetCore.Components;
using Microsoft.FluentUI.AspNetCore.Components.Charts;
using Xunit;

namespace Microsoft.FluentUI.AspNetCore.Components.Tests.Charts.GanttChart;

public class FluentGanttChartClickTests
{
    [Fact]
    public async Task OnDataPointClick_ValidIndex_InvokesCallbackWithMatchingPoint()
    {
        GanttChartDataPoint? clickedPoint = null;
        var data = new List<GanttChartDataPoint>
        {
            new()
            {
                X = new GanttChartXRange
                {
                    Start = new DateTime(2024, 1, 1),
                    End = new DateTime(2024, 1, 15),
                },
                Y = "Task A",
            },
            new()
            {
                X = new GanttChartXRange
                {
                    Start = new DateTime(2024, 1, 10),
                    End = new DateTime(2024, 1, 25),
                },
                Y = "Task B",
            },
        };

#pragma warning disable BL0005
        var chart = new FluentGanttChart(new LibraryConfiguration())
        {
            ChartData = data,
            OnDataPointClick = EventCallback.Factory.Create<GanttChartDataPoint>(
                this,
                point =>
                {
                    clickedPoint = point;
                    return Task.CompletedTask;
                }),
        };
#pragma warning restore BL0005

        await chart.HandleDataPointClickAsync(1);

        Assert.Same(data[1], clickedPoint);
    }

    [Fact]
    public async Task OnDataPointClick_InvalidIndex_DoesNotInvokeCallback()
    {
        var callbackInvoked = false;
        var data = new List<GanttChartDataPoint>
        {
            new()
            {
                X = new GanttChartXRange
                {
                    Start = new DateTime(2024, 1, 1),
                    End = new DateTime(2024, 1, 15),
                },
                Y = "Task A",
            },
        };

#pragma warning disable BL0005
        var chart = new FluentGanttChart(new LibraryConfiguration())
        {
            ChartData = data,
            OnDataPointClick = EventCallback.Factory.Create<GanttChartDataPoint>(
                this,
                _ =>
                {
                    callbackInvoked = true;
                    return Task.CompletedTask;
                }),
        };
#pragma warning restore BL0005

        await chart.HandleDataPointClickAsync(-1);
        await chart.HandleDataPointClickAsync(data.Count);

        Assert.False(callbackInvoked);
    }
}
