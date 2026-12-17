using CruzRojaSyE.UI.Services;
using CruzRojaSyE.Web.Components;
using CruzRojaSyE.Web.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Servicios de la interfaz compartida (CruzRojaSyE.UI).
var urlApi = new Uri(builder.Configuration["Api:BaseUrl"] ?? "http://localhost:5080/");
builder.Services.AddCruzRojaSyEUI(urlApi);
builder.Services.AddScoped<IAlmacenTokens, AlmacenTokensNavegador>();
builder.Services.AddSingleton<IFormFactor, FormFactor>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
    app.UseHttpsRedirection();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);

app.UseAntiforgery();

app.MapStaticAssets();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddAdditionalAssemblies(typeof(CruzRojaSyE.UI._Imports).Assembly);

app.Run();
