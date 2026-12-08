using Gamefix.Application.Profiles;
using Gamefix.Application.Services.Implementations;
using Gamefix.Application.Services.Interfaces;
using Gamefix.Infraestructure.Data;
using Gamefix.Infraestructure.Repository.Implementations;
using Gamefix.Infraestructure.Repository.Interfaces;
using Gamefix.Web.Middleware;
using Gamefix.Web.BackgroundServices;
using Microsoft.EntityFrameworkCore;
using Serilog;
using Serilog.Events;
using System.Text;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Gamefix.Infraestructure.Models;
using Gamefix.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Paso 1: registrar recursos .resx, vistas localizadas y anotaciones de datos.
builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");
builder.Services.AddControllersWithViews()
    .AddViewLocalization(LanguageViewLocationExpanderFormat.Suffix)
    .AddDataAnnotationsLocalization(options =>
    {
        options.DataAnnotationLocalizerProvider = (_, factory) =>
            factory.Create(typeof(Gamefix.Web.SharedResource));
    });

// Paso 2: conservar es-CR como idioma predeterminado y habilitar inglés (en-US).
builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    var supportedCultures = new[] { "es-CR", "en-US" };
    options.SetDefaultCulture("es-CR")
        .AddSupportedCultures(supportedCultures)
        .AddSupportedUICultures(supportedCultures);
});

builder.Services
.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
.AddCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
});
builder.Services.AddAuthorization();
builder.Services.AddScoped<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();
builder.Services.AddDataProtection();
builder.Services.Configure<SmtpOptions>(builder.Configuration.GetSection("Smtp"));
builder.Services.AddTransient<IEmailSender, SmtpEmailSender>();

// Configurar Repository
builder.Services.AddTransient<IRepositoryProducto, RepositoryProducto>();
builder.Services.AddTransient<IRepositoryFactura, RepositoryFactura>();
builder.Services.AddTransient<IRepositoryReserva, RepositoryReserva>();
builder.Services.AddTransient<IRepositoryServicio, RepositoryServicio>();
builder.Services.AddTransient<IRepositorySucursal, RepositorySucursal>();
builder.Services.AddTransient<IRepositoryAgenda, RepositoryAgenda>();
builder.Services.AddTransient<IRepositoryNotificacion, RepositoryNotificacion>();
builder.Services.AddTransient<IRepositoryUsuario, RepositoryUsuario>();

// Configurar Services
builder.Services.AddTransient<IServiceProducto, ServiceProducto>();
builder.Services.AddTransient<IServiceFactura, ServiceFactura>();
builder.Services.AddTransient<IServiceReserva, ServiceReserva>();
builder.Services.AddTransient<IServiceServicio, ServiceServicio>();
builder.Services.AddTransient<IServiceSucursal, ServiceSucursal>();
builder.Services.AddTransient<IServiceAgenda, ServiceAgenda>();
builder.Services.AddTransient<IServiceDashboard, ServiceDashboard>();
builder.Services.AddTransient<IServiceReporte, ServiceReporte>();
builder.Services.AddTransient<IServiceNotificacion, ServiceNotificacion>();
builder.Services.AddTransient<IServiceUsuario, ServiceUsuario>();

// Registrar la tarea de fondo que procesa los recordatorios de reservas.
builder.Services.AddHostedService<ProcesarRecordatoriosCronService>();

// Configurar AutoMapper
builder.Services.AddAutoMapper(
    config => { },
    typeof(ProductoProfile),
    typeof(FacturaProfile),
    typeof(ReservaProfile),
    typeof(ServicioProfile),
    typeof(MantenimientoProfile)
);

// Configurar conexion a la base de datos SQL
builder.Services.AddDbContext<GameFixContext>(options =>
{
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("SqlServerDataBase")
    );

    if (builder.Environment.IsDevelopment())
    {
        options.EnableSensitiveDataLogging();
    }
});

//Configuraciin de Serilog
var logger = new LoggerConfiguration()
    // Limitar la informaci�n de depuraci�n de Microsoft
    .MinimumLevel.Override("Microsoft", LogEventLevel.Error)
    .Enrich.FromLogContext()

    // Mostrar informaciin en la consola
    .WriteTo.Console(LogEventLevel.Information)

    //Logs informativos
    .WriteTo.Logger(log => log
        .Filter.ByIncludingOnly(e => e.Level == LogEventLevel.Information)
        .WriteTo.File(
            @"Logs\Info-.log",
            shared: true,
            encoding: Encoding.ASCII,
            rollingInterval: RollingInterval.Day
        ))

    //Logs de depuracion
    .WriteTo.Logger(log => log
        .Filter.ByIncludingOnly(e => e.Level == LogEventLevel.Debug)
        .WriteTo.File(
            @"Logs\Debug-.log",
            shared: true,
            encoding: Encoding.ASCII,
            rollingInterval: RollingInterval.Day
        ))

    //Logs de advertencia
    .WriteTo.Logger(log => log
        .Filter.ByIncludingOnly(e => e.Level == LogEventLevel.Warning)
        .WriteTo.File(
            @"Logs\Warning-.log",
            shared: true,
            encoding: Encoding.ASCII,
            rollingInterval: RollingInterval.Day
        ))

    //Logs de error
    .WriteTo.Logger(log => log
        .Filter.ByIncludingOnly(e => e.Level == LogEventLevel.Error)
        .WriteTo.File(
            @"Logs\Error-.log",
            shared: true,
            encoding: Encoding.ASCII,
            rollingInterval: RollingInterval.Day
        ))

    //Logs criticos
    .WriteTo.Logger(log => log
        .Filter.ByIncludingOnly(e => e.Level == LogEventLevel.Fatal)
        .WriteTo.File(
            @"Logs\Fatal-.log",
            shared: true,
            encoding: Encoding.ASCII,
            rollingInterval: RollingInterval.Day
        ))
    .CreateLogger();

builder.Host.UseSerilog(logger);

var app = builder.Build();
//Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

else
{
    //Error control Middleware 
    app.UseMiddleware<ErrorHandlingMiddleware>();
}


// Activar soporte de registro de solicitudes con Serilog
app.UseSerilogRequestLogging();

app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseRouting();

// Paso 3: aplicar la cultura de la cookie antes de ejecutar controladores y vistas.
var localizationOptions = app.Services
    .GetRequiredService<IOptions<RequestLocalizationOptions>>();
app.UseRequestLocalization(localizationOptions.Value);

app.UseAuthentication();
app.UseAuthorization();

//Activar Antiforgery para proteger contra ataques CSRF (Cross-Site Request Forgery)
app.UseAntiforgery();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();