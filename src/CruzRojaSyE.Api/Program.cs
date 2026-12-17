using CruzRojaSyE.Api.Datos;
using CruzRojaSyE.Api.Endpoints;
using CruzRojaSyE.Api.Seguridad;
using CruzRojaSyE.Api.Servicios;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Base de datos: PostgreSQL en producción, SQLite para desarrollo y pruebas.
var proveedor = builder.Configuration["Database:Provider"] ?? "PostgreSQL";
var conexion = builder.Configuration.GetConnectionString("Default");
builder.Services.AddDbContext<AppDbContext>(o =>
{
    if (proveedor.Equals("Sqlite", StringComparison.OrdinalIgnoreCase)) o.UseSqlite(conexion);
    else o.UseNpgsql(conexion);
});

builder.Services.AddSeguridadSyE();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.Configure<InventarioOptions>(builder.Configuration.GetSection("Inventario"));
builder.Services.Configure<DatosInicialesOptions>(builder.Configuration.GetSection("DatosIniciales"));
builder.Services.AddScoped<InventarioService>();
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

var app = builder.Build();

// Crea la base de datos y los datos iniciales.
// TODO: pasar a migraciones de EF Core antes del primer despliegue en producción.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.EnsureCreatedAsync();
    var opt = builder.Configuration.GetSection("DatosIniciales").Get<DatosInicialesOptions>() ?? new();
    if (opt.Crear)
        await DatosIniciales.CrearAsync(scope.ServiceProvider, opt, app.Logger);
}

if (app.Environment.IsDevelopment())
    app.MapOpenApi().AllowAnonymous();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/api/salud", () => Results.Ok(new { estado = "ok" })).AllowAnonymous();
app.MapAuth();
app.MapUsuarios();
app.MapInventario();
app.MapPanel();

app.Run();

public partial class Program;
