// ------------------------------------------------------------------------
// This file is licensed to you under the MIT License.
// ------------------------------------------------------------------------

using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Microsoft.FluentUI.AspNetCore.Components.IntegrationTests.WebServer;
public class Program
{
    public static WebApplication CreateApplication(string contentRoot, ILoggerProvider logProvider)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ContentRootPath = contentRoot,
            EnvironmentName = Environments.Development
        });

        builder.Logging.ClearProviders();
        builder.Logging.AddProvider(logProvider);

        // Add services to the container.
        builder.Services.AddRazorComponents()
                        .AddInteractiveServerComponents();

        // Add FluentUI Blazor services
        builder.Services.AddHttpClient();
        builder.Services.AddFluentUIComponents();

        var app = builder.Build();

        // Configure the HTTP request pipeline.
        if (!app.Environment.IsDevelopment())
        {
            app.UseExceptionHandler("/Error");
            // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
            app.UseHsts();
        }

        app.UseHttpsRedirection();
        app.UseAntiforgery();
        app.MapStaticAssets();
        app.MapRazorComponents<App>()
           .AddInteractiveServerRenderMode();

        return app;
    }
}
