
using CampusMarketplace.Web.Components;
using CampusMarketplace.Web.Data;
using CampusMarketplace.Web.Listings;
using CampusMarketplace.Web.Services;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;

var builder = WebApplication.CreateBuilder(args);

// ------------------------------------------------------------
// Database configuration
// ------------------------------------------------------------

// Retrieve the PostgreSQL connection string from application
// configuration or environment variables. Stop startup if it is missing.
var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Database connection string 'DefaultConnection' was not found.");

// Register the DbContext factory for services that create database
// contexts as needed. Registering the context itself also supports
// components and ASP.NET Identity services that request ApplicationDbContext.
builder.Services.AddDbContextFactory<ApplicationDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddTransient(services =>
    services.GetRequiredService<IDbContextFactory<ApplicationDbContext>>().CreateDbContext());

// ------------------------------------------------------------
// Authentication and Identity configuration
// ------------------------------------------------------------

// Configure ASP.NET Core Identity for account registration,
// login, password validation, and user management.
builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
        options.Password.RequireNonAlphanumeric = false;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

// Configure where users are redirected when authentication
// or authorization is required.
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/login";
    options.AccessDeniedPath = "/login";
});

// ------------------------------------------------------------
// Application services and dependency injection
// ------------------------------------------------------------

// Register application services so Blazor components can access
// listing information, contact forms, shopping carts, and checkout logic.
builder.Services.AddScoped<ListingService>();
builder.Services.AddScoped<ContactFormState>();

// SellerContactState temporarily shares seller inquiry information
// between the contact form and its confirmation page.
builder.Services.AddScoped<SellerContactState>();

builder.Services.AddScoped<CartService>();
builder.Services.AddScoped<CartState>();

// Enable authorization checks and make authentication information
// available to Blazor components through cascading parameters.
builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();

// ------------------------------------------------------------
// Blazor configuration
// ------------------------------------------------------------

// Register Razor components and enable Interactive Server rendering
// for interactive pages and components.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

// ------------------------------------------------------------
// HTTP request pipeline and error handling
// ------------------------------------------------------------

// Use the application's error page and HTTP Strict Transport Security
// outside the development environment.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

// Display the application's custom not-found page for unsuccessful
// HTTP status codes such as 404 responses.
app.UseStatusCodePagesWithReExecute(
    "/not-found",
    createScopeForStatusCodePages: true);

// Redirect HTTP requests to HTTPS.
app.UseHttpsRedirection();

// Authenticate incoming requests before applying authorization rules.
app.UseAuthentication();
app.UseAuthorization();

// Enable antiforgery token validation for supported HTTP requests.
app.UseAntiforgery();

// ------------------------------------------------------------
// Marketplace endpoints
// ------------------------------------------------------------

// Register API and application endpoints used by marketplace features.
app.MapMarketplaceEndpoints();

// ------------------------------------------------------------
// Protected listing image endpoint
// ------------------------------------------------------------

// Serve listing images only to authenticated users who are authorized
// to access the associated listing. The service checks the user's access.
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

        // Return 404 when the image does not exist or cannot be accessed.
        if (image is not { Content: not null, ContentType: not null })
        {
            return Results.NotFound();
        }

        // Prevent private listing images from being stored in shared caches
        // and prevent browsers from interpreting files as a different content type.
        context.Response.Headers.CacheControl = "private, no-store";
        context.Response.Headers.XContentTypeOptions = "nosniff";

        return Results.File(image.Content, image.ContentType);
    })
    .RequireAuthorization();

// ------------------------------------------------------------
// Logout endpoint
// ------------------------------------------------------------

// Sign the current user out after validating the antiforgery token.
// This prevents unauthorized cross-site requests from triggering logout.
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

// ------------------------------------------------------------
// Static files and legacy uploads
// ------------------------------------------------------------

// Map static assets such as stylesheets, scripts, and images.
app.MapStaticAssets();

// Continue serving files from the legacy uploads directory when it exists.
// This supports previously uploaded content stored outside the standard
// static web asset locations.
var legacyUploads = Path.Combine(app.Environment.WebRootPath, "uploads");

if (Directory.Exists(legacyUploads))
{
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new PhysicalFileProvider(legacyUploads),
        RequestPath = "/uploads"
    });
}

// ------------------------------------------------------------
// Blazor application endpoint
// ------------------------------------------------------------

// Map the root Blazor application and enable Interactive Server rendering.
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

// Start the web application.
app.Run();
