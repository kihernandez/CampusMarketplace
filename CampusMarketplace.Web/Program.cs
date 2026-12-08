
using CampusMarketplace.Web.Components;
using CampusMarketplace.Web.Data;
using CampusMarketplace.Web.Listings;
using CampusMarketplace.Web.Services;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;

var builder = WebApplication.CreateBuilder(args);

// Configure PostgreSQL database.
var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Database connection string 'DefaultConnection' was not found.");

builder.Services.AddDbContextFactory<ApplicationDbContext>(options =>
    options.UseNpgsql(connectionString));
builder.Services.AddTransient(services =>
    services.GetRequiredService<IDbContextFactory<ApplicationDbContext>>().CreateDbContext());

// Configure ASP.NET Core Identity.
builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
        options.Password.RequireNonAlphanumeric = false;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

// Configure authentication cookies.
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/login";
    options.AccessDeniedPath = "/login";
});

// Register application services.
builder.Services.AddScoped<ListingService>();
builder.Services.AddScoped<ContactFormState>();
builder.Services.AddScoped<CartService>();
builder.Services.AddScoped<CartState>();

// Configure authorization and authentication state.
builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute(
    "/not-found",
    createScopeForStatusCodePages: true);

app.UseHttpsRedirection();

// Enable authentication and authorization.
app.UseAuthentication();
app.UseAuthorization();

app.UseAntiforgery();

// Map marketplace endpoints.
app.MapMarketplaceEndpoints();

// Serve protected listing images.
app.MapGet(
    "/listings/{id:int}/image/{imageId:int?}",
    async (
        int id,
        int? imageId,
        HttpContext context,
        ListingService listings) =>
    {
        var image = await listings.GetImageAsync(
            context.User,
            id,
            imageId);

        if (image is not { Content: not null, ContentType: not null })
        {
            return Results.NotFound();
        }

        context.Response.Headers.CacheControl = "private, no-store";
        context.Response.Headers.XContentTypeOptions = "nosniff";

        return Results.File(image.Content, image.ContentType);
    })
    .RequireAuthorization();

// Logout endpoint.
app.MapPost("/logout", async (
    HttpContext context,
    IAntiforgery antiforgery,
    SignInManager<IdentityUser> signInManager) =>
{
    if (!await antiforgery.IsRequestValidAsync(context))
    {
        return Results.BadRequest();
    }

    await signInManager.SignOutAsync();
    return Results.Redirect("/");
}).RequireAuthorization();

app.MapStaticAssets();

var legacyUploads = Path.Combine(app.Environment.WebRootPath, "uploads");
if (Directory.Exists(legacyUploads))
{
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new PhysicalFileProvider(legacyUploads),
        RequestPath = "/uploads"
    });
}

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
