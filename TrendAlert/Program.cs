using TrendAlert.Components;

var builder = WebApplication.CreateBuilder(args);

// Force the app to listen on a specific HTTPS port
builder.WebHost.UseUrls("https://localhost:5001", "http://localhost:5000");

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
  app.UseExceptionHandler("/Error");
  app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
