using System.Net.Http.Json;
using CruzRojaSyE.Contracts;
using CruzRojaSyE.Domain;
using Microsoft.Extensions.DependencyInjection;

namespace CruzRojaSyE.UI.Services;

public class ErrorApi(string mensaje) : Exception(mensaje);

/// <summary>Llamadas a la API de Cruz Roja SyE, ya autenticadas.</summary>
public class ApiClient(SesionService sesion)
{
    public Task<ResumenPanelDto> ResumenPanelAsync() => GetAsync<ResumenPanelDto>("api/panel/resumen");

    public Task<List<ProductoDto>> ProductosAsync(string? texto = null, TipoProducto? tipo = null) =>
        GetAsync<List<ProductoDto>>($"api/productos?q={Uri.EscapeDataString(texto ?? "")}{(tipo is null ? "" : $"&tipo={tipo}")}");

    public Task<List<CategoriaDto>> CategoriasAsync() => GetAsync<List<CategoriaDto>>("api/categorias");

    public Task<ProductoDto> CrearProductoAsync(GuardarProductoRequest req) =>
        SendAsync<ProductoDto>(HttpMethod.Post, "api/productos", req);

    public Task<List<UbicacionDto>> UbicacionesAsync() => GetAsync<List<UbicacionDto>>("api/ubicaciones");

    public Task<List<ItemStockDto>> StockAsync(Guid? ubicacionId = null, Guid? productoId = null, EstadoStock? estado = null)
    {
        var q = new List<string>();
        if (ubicacionId is not null) q.Add($"ubicacionId={ubicacionId}");
        if (productoId is not null) q.Add($"productoId={productoId}");
        if (estado is not null) q.Add($"estado={estado}");
        return GetAsync<List<ItemStockDto>>("api/stock?" + string.Join("&", q));
    }

    public Task<List<MovimientoDto>> MovimientosAsync(int take = 50) => GetAsync<List<MovimientoDto>>($"api/movimientos?take={take}");

    public Task<List<MovimientoDto>> RegistrarMovimientoAsync(CrearMovimientoRequest req) =>
        SendAsync<List<MovimientoDto>>(HttpMethod.Post, "api/movimientos", req);

    private Task<T> GetAsync<T>(string url) => SendAsync<T>(HttpMethod.Get, url, null);

    private async Task<T> SendAsync<T>(HttpMethod metodo, string url, object? cuerpo)
    {
        HttpResponseMessage resp;
        try
        {
            resp = await sesion.EnviarAsync(() => new HttpRequestMessage(metodo, url)
            {
                Content = cuerpo is null ? null : JsonContent.Create(cuerpo, cuerpo.GetType(), options: Json.Opciones),
            });
        }
        catch (HttpRequestException)
        {
            throw new ErrorApi("No se puede conectar con el servidor.");
        }

        if (!resp.IsSuccessStatusCode)
            throw new ErrorApi(await SesionService.LeerProblemaAsync(resp) ?? $"Error del servidor ({(int)resp.StatusCode}).");

        return (await resp.Content.ReadFromJsonAsync<T>(Json.Opciones))!;
    }
}

public static class ExtensionesUI
{
    /// <summary>Registra los servicios de la interfaz. Cada plataforma añade su <see cref="IAlmacenTokens"/>.</summary>
    public static IServiceCollection AddCruzRojaSyEUI(this IServiceCollection services, Uri urlApi)
    {
        services.AddHttpClient("api", c => c.BaseAddress = urlApi);
        services.AddScoped(sp => new SesionService(
            sp.GetRequiredService<IHttpClientFactory>().CreateClient("api"),
            sp.GetRequiredService<IAlmacenTokens>()));
        services.AddScoped<ApiClient>();
        return services;
    }
}
