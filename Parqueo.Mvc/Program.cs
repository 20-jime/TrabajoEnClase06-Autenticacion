using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Parqueo.Mvc.Seguridad;
using Parqueo.Repositorio;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews(o =>
    // Todos los formularios POST deben traer el token antifalsificación
    o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));

// Mismo repositorio que usa el API (BD o JSON según appsettings.json -> "Repositorio")
builder.Services.AddRepositorioParqueo(builder.Configuration, builder.Environment);

// ---------------- Autenticación ----------------
var opcionesAuth = builder.Configuration.GetSection(OpcionesAutenticacion.Seccion).Get<OpcionesAutenticacion>() ?? new();
builder.Services.Configure<OpcionesAutenticacion>(builder.Configuration.GetSection(OpcionesAutenticacion.Seccion));

var autenticacion = builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/Cuenta/IniciarSesion";
        o.AccessDeniedPath = "/Cuenta/AccesoDenegado";
        o.LogoutPath = "/Cuenta/CerrarSesion";
        o.ExpireTimeSpan = TimeSpan.FromHours(8);
        o.SlidingExpiration = true;
    });

if (opcionesAuth.GitHubConfigurado)
    autenticacion.AddGitHub(opcionesAuth);

// ---------------- Autorización por permisos (PRQ_RolPermisos) ----------------
builder.Services.AddAuthorization();
builder.Services.AddSingleton<IAuthorizationPolicyProvider, PermisoPolicyProvider>();
builder.Services.AddScoped<IAuthorizationHandler, PermisoHandler>();
builder.Services.AddScoped<IClaimsTransformation, TransformadorClaims>();

var app = builder.Build();

// Crea la base SQLite (Datos/parqueo.db) con datos de prueba si no existe
await app.Services.InicializarBaseDatosParqueoAsync();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Graficas}/{action=Index}/{id?}");

app.Run();
