using GestionInventario.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using GestionInventario.Services;
using Rotativa.AspNetCore;

// Licencia Syncfusion (sin marcas de agua)
Syncfusion.Licensing.SyncfusionLicenseProvider.RegisterLicense("Ngo9BigBOggjHTQxAR8/V1JHaF1cXmhMYVF1WmFZfVhgdl9CYlZSQmYuP1ZhSXxVdkFhWn9cdHxWQmReUUd9XEE=");

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// Configuración de Identity con roles
builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;
    options.Password.RequireDigit = true;
    options.Password.RequiredLength = 6;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;

    options.User.AllowedUserNameCharacters = null;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// Configurar cookie de autenticación
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Identity/Account/Login";
    options.LogoutPath = "/Identity/Account/Logout";
    options.AccessDeniedPath = "/Identity/Account/AccessDenied";
});

builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();
builder.Services.AddScoped<NotificacionService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

// ==================== CONFIGURACIÓN DE ROTATIVA ====================
var rotativaPath = Path.Combine(app.Environment.WebRootPath, "Rotativa");
if (!Directory.Exists(rotativaPath))
{
    Directory.CreateDirectory(rotativaPath);
}
RotativaConfiguration.Setup(app.Environment.WebRootPath, "Rotativa");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapRazorPages();

// ==================== CREAR BASE DE DATOS Y APLICAR MIGRACIONES ====================
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<ApplicationDbContext>();

        // Crear la carpeta database si no existe
        var dbPath = Path.Combine(Directory.GetCurrentDirectory(), "database");
        if (!Directory.Exists(dbPath))
        {
            Directory.CreateDirectory(dbPath);
            Console.WriteLine($"Carpeta database creada en: {dbPath}");
        }

        // APLICAR MIGRACIONES (esto crea todas las tablas)
        await context.Database.MigrateAsync();
        Console.WriteLine("Migraciones aplicadas correctamente");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error al crear la base de datos: {ex.Message}");
    }
}

// ==================== CREAR ROLES Y USUARIO ADMIN ====================
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var userManager = services.GetRequiredService<UserManager<IdentityUser>>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

        // Crear roles
        string[] roleNames = { "Admin", "Colaborador" };
        foreach (var roleName in roleNames)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new IdentityRole(roleName));
                Console.WriteLine($"Rol {roleName} creado");
            }
        }

        // Crear usuario admin
        var adminEmail = "admin@supermercado.com";
        var adminUser = await userManager.FindByEmailAsync(adminEmail);

        if (adminUser == null)
        {
            adminUser = new IdentityUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(adminUser, "Admin123!");

            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(adminUser, "Admin");
                Console.WriteLine("Usuario ADMIN creado exitosamente");
            }
            else
            {
                Console.WriteLine("Errores al crear admin:");
                foreach (var error in result.Errors)
                {
                    Console.WriteLine($"- {error.Description}");
                }
            }
        }
        else
        {
            Console.WriteLine("Usuario ADMIN ya existe");
        }

        // Crear usuario colaborador de prueba (opcional)
        var colabEmail = "colaborador@supermercado.com";
        var colabUser = await userManager.FindByEmailAsync(colabEmail);

        if (colabUser == null)
        {
            colabUser = new IdentityUser
            {
                UserName = colabEmail,
                Email = colabEmail,
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(colabUser, "Colab123!");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(colabUser, "Colaborador");
                Console.WriteLine("Usuario COLABORADOR creado exitosamente");
            }
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error en inicialización: {ex.Message}");
    }
}

app.Run();