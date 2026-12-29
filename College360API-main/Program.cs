using College360API.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;

var builder = WebApplication.CreateBuilder(args);

// Keep API diagnostics on the console when running locally; the Windows
// Event Log provider can fail in restricted development environments.
builder.Logging.ClearProviders();
builder.Logging.AddConsole();

// PostgreSQL database connection
builder.Services.AddDbContext<College360DbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("College360Connection")
    )
);

// CORS - allow Angular frontend
builder.Services.AddCors(options =>
{
    options.AddPolicy("AngularApp", policy =>
    {
        policy.WithOrigins("http://localhost:4200", "http://127.0.0.1:4200")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

// Add controllers
builder.Services.AddControllers();

var app = builder.Build();

app.UseHttpsRedirection();

// Pannellum treats a valid 304 Not Modified response as an image load error.
// Ignore browser validators for panorama files so cached clients receive 200.
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/photoes", StringComparison.OrdinalIgnoreCase))
    {
        context.Request.Headers.Remove("If-None-Match");
        context.Request.Headers.Remove("If-Modified-Since");
    }

    await next();
});

// Enable CORS
app.UseCors("AngularApp");

// Keep the original files in their source directory; PhotoDirectory can be overridden at deployment.
var photoDirectory = builder.Configuration["PhotoDirectory"];
if (string.IsNullOrWhiteSpace(photoDirectory))
{
    photoDirectory = Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath, "..", "..", "New folder"));
}
else if (!Path.IsPathRooted(photoDirectory))
{
    photoDirectory = Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath, photoDirectory));
}

if (Directory.Exists(photoDirectory))
{
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new PhysicalFileProvider(photoDirectory),
        RequestPath = "/photoes"
    });
}

app.UseAuthorization();

app.MapControllers();

app.Run();
