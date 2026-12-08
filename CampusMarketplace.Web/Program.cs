
using CampusMarketplace.Web.Components;
using CampusMarketplace.Web.Data;
using CampusMarketplace.Web.Listings;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using CampusMarketplace.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Configure PostgreSQL database.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContextFactory<ApplicationDbContext>(options =>
    options.UseNpgsql(connectionString));
builder.Services.AddScoped<ListingService>();

builder.Services.AddScoped<ContactFormState>();
builder.Services.AddScoped<CartService>();
builder.Services.AddScoped<CartState>();

// Configure authentication cookies.
builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme)
    .AddIdentityCookies();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/login";
    options.AccessDeniedPath = "/login";
});

// Configure ASP.NET Core Identity.

builder.Services.AddIdentityCore<IdentityUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;

    // Require unique email addresses.
    options.User.RequireUniqueEmail = true;

    // Password requirements.
    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = false;
})

.AddRoles<IdentityRole>()
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddSignInManager();

// Configure authorization.
builder.Services.AddAuthorization();

// Make authentication state available to Blazor components.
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

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);

app.UseHttpsRedirection();

// Enable authentication and authorization.
app.UseAuthentication();
app.UseAuthorization();

app.UseAntiforgery();

app.MapMarketplaceEndpoints();

app.MapGet("/listings/{id:int}/image/{imageId:int?}", async (int id, int? imageId, HttpContext context, ListingService listings) =>
{
    var image = await listings.GetImageAsync(context.User, id, imageId);
    if (image is null)
    {
        return Results.NotFound();
    }

    context.Response.Headers.CacheControl = "private, no-store";
    context.Response.Headers.XContentTypeOptions = "nosniff";
    return Results.File(image.Content, image.ContentType);
}).RequireAuthorization();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
