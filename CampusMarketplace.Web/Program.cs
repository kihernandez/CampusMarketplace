
using CampusMarketplace.Web.Components;
using CampusMarketplace.Web.Data;
using CampusMarketplace.Web.Listings;
using CampusMarketplace.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Configure PostgreSQL database.
var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Database connection string 'DefaultConnection' was not found.");

builder.Services.AddDbContext<ApplicationDbContext>(
    options => options.UseNpgsql(connectionString),
    contextLifetime: ServiceLifetime.Transient);

// Configure ASP.NET Core Identity.
builder.Services.AddIdentity<IdentityUser, IdentityRole>()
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

        if (image is null)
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
    SignInManager<IdentityUser> signInManager) =>
{
    await signInManager.SignOutAsync();
    return Results.Redirect("/");
});

app.MapStaticAssets();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
