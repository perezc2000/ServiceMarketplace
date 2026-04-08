using ServiceMarketplace.ServiceDefaults.Hosting;
using ServiceMarketplace.Web.Professional.Components;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceMarketplaceWebDefaults("web-professional");
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseAntiforgery();
app.UseServiceMarketplaceWebDefaults();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();
app.MapDefaultEndpoints("web-professional");

app.Run();
