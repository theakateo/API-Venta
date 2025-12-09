using Microsoft.EntityFrameworkCore;
using PuntoVenta.API.Data;    // <--- Verifica este namespace
using PuntoVenta.API.Services; // <--- Crearemos esto en el Paso 2
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using System.Net.Sockets;

var result = RunWithFallback(args);
await result;

static async Task RunWithFallback(string[] args)
{
    // Helper to register services and middleware
    WebApplicationBuilder CreateBuilderAndRegister(string[] a)
    {
        var builder = WebApplication.CreateBuilder(a);

        // 1. Configurar conexión a SQL Server
        builder.Services.AddDbContext<PuntoVentaContext>(options =>
            options.UseSqlServer(builder.Configuration.GetConnectionString("CadenaSQL")));

        // 2. Configurar CORS (Para que tu Frontend pueda llamar a esta API después)
        builder.Services.AddCors(options =>
        {
            options.AddPolicy("NuevaPolitica", app =>
            {
                app.AllowAnyOrigin()
                   .AllowAnyHeader()
                   .AllowAnyMethod();
            });
        });

        // Configurar comportamiento de validación para devolver mensajes en español
        builder.Services.Configure<ApiBehaviorOptions>(options =>
        {
            options.InvalidModelStateResponseFactory = context =>
            {
                // Extraer errores del ModelState
                var errores = context.ModelState
                    .Where(kvp => kvp.Value.Errors.Count > 0)
                    .SelectMany(kvp => kvp.Value.Errors.Select(err => new { Field = kvp.Key, Error = err.ErrorMessage }))
                    .ToList();

                // Traducir mensajes simples: "The X field is required." -> "El campo X es obligatorio."
                var mensajes = new List<string>();
                foreach (var e in errores)
                {
                    var msg = e.Error ?? string.Empty;
                    if (msg.Contains("required", StringComparison.OrdinalIgnoreCase) || msg.Contains("obligatorio", StringComparison.OrdinalIgnoreCase))
                    {
                        // Tomar el nombre del campo (después del punto si viene con prefijo) y usarlo
                        var campo = e.Field?.Split('.').Last();
                        if (string.IsNullOrEmpty(campo)) campo = e.Field;
                        mensajes.Add($"El campo {campo} es obligatorio.");
                    }
                    else
                    {
                        // Si no sabemos traducir, devolver el mensaje original
                        mensajes.Add(msg);
                    }
                }

                var mensajeFinal = mensajes.Count > 0 ? string.Join(" ", mensajes) : "Error de validación en la petición.";

                return new BadRequestObjectResult(new { message = mensajeFinal });
            };
        });

        builder.Services.AddControllers().AddJsonOptions(options =>
        {
            // 1. Esto evita el error de ciclos infinitos
            options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;

            // 2. Esto obliga a que el JSON use los nombres exactos de tu código C# (Mayúsculas)
            options.JsonSerializerOptions.PropertyNamingPolicy = null;
        });


        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen(); // Para probar la API visualmente

        // 4. Registrar Servicios de Negocio (Inyección de Dependencias)
        builder.Services.AddScoped<VentaService>(); // <--- Lo crearemos ahora
        builder.Services.AddScoped<AdministracionService>(); // <-- AGREGAR ESTO

        builder.Services.AddScoped<AuthService>();

        return builder;
    }

    WebApplication BuildApp(WebApplicationBuilder builder)
    {
        var app = builder.Build();

        // Configurar el pipeline HTTP
        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }

        app.UseCors("NuevaPolitica"); // Activar CORS
        app.UseAuthorization();
        app.MapControllers();

        return app;
    }

    int GetFreePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    // First attempt: use configured URLs if any (launchSettings or config), otherwise default
    var builder1 = CreateBuilderAndRegister(args);

    // If user defined applicationUrl in config, builder will pick it; otherwise default Kestrel binding.
    var app1 = BuildApp(builder1);

    try
    {
        await app1.RunAsync();
        return;
    }
    catch (IOException ex) when (ex.Message.Contains("address already in use", StringComparison.OrdinalIgnoreCase) || ex.Message.Contains("Only one usage of each socket address", StringComparison.OrdinalIgnoreCase))
    {
        Console.WriteLine("Puerto en uso. Intentando puertos libres...");

        // Choose two free ports (http and https)
        var httpPort = GetFreePort();
        var httpsPort = GetFreePort();

        var urls = $"http://127.0.0.1:{httpPort};https://127.0.0.1:{httpsPort}";
        Console.WriteLine($"Reintentando en: {urls}");

        var builder2 = CreateBuilderAndRegister(args);
        builder2.WebHost.UseUrls(urls);
        var app2 = BuildApp(builder2);

        await app2.RunAsync();
        return;
    }
    catch (Exception ex)
    {
        Console.WriteLine("Error al iniciar la aplicación: " + ex.Message);
        throw;
    }
}