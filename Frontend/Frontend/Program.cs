var builder = WebApplication.CreateBuilder(args);

builder.WebHost.UseUrls("https://0.0.0.0:7000");
// Add services to the container.
builder.Services.AddRazorPages(options =>
{
    options.Conventions.AuthorizeFolder("/");
    options.Conventions.AllowAnonymousToPage("/Login");
});

builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "RequestVerificationToken"; 
    options.SuppressXFrameOptionsHeader = false;
});

builder.Services.AddHttpClient("BackendApi", client =>
{
    var baseUrl = builder.Configuration["ApiSettings:BaseUrl"];
    if (string.IsNullOrEmpty(baseUrl))
    {
        throw new InvalidOperationException("La 'ApiSettings:BaseUrl' n'est pas configurée dans appsettings.json.");
    }
    client.BaseAddress = new Uri(baseUrl);
});

builder.Services.AddAuthentication(options => {
    options.DefaultScheme = "Cookies";
    options.DefaultChallengeScheme = "Cookies";
})
.AddCookie("Cookies", options => {
    options.Cookie.Name = "SDCPSAppJwt";
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.HttpOnly = true;
    options.Cookie.Path = "/";
    options.Cookie.IsEssential = true;

    options.ExpireTimeSpan = TimeSpan.FromHours(1);
    options.SlidingExpiration = true;
    options.LoginPath = "/Login";
    options.AccessDeniedPath = "/AccessDenied";
});

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("Admin", policy =>
        policy.RequireRole("Admin"));
    options.AddPolicy("Utilisateur", policy =>
        policy.RequireRole("Utilisateur"));
    options.AddPolicy("AdminUtilisateur", policy =>
        policy.RequireRole("Utilisateur", "Admin"));
    options.AddPolicy("AdminLecteur", policy =>
        policy.RequireRole("Lecteur", "Admin"));
    options.AddPolicy("All", policy =>
    policy.RequireRole("Lecteur", "Admin","Utilisateur"));
});

var app = builder.Build();

var virtualPath = builder.Configuration["AppSettings:VirtualPath"];
if (!string.IsNullOrEmpty(virtualPath))
{
    app.UsePathBase(virtualPath);
   
}


if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapRazorPages();

app.MapGet("/", context =>
{
    var vPath = virtualPath ?? string.Empty;
    context.Response.Redirect($"{vPath}/Login");
    return Task.CompletedTask;
});

app.Run();
