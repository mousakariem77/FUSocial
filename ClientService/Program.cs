using ClientService.Hubs;
using ClientService.Services;
using ClientService.Services.CacheService;
using DotNetEnv;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.SignalR;

var builder = WebApplication.CreateBuilder(args);

// Load environment variables
Env.Load();

// Lấy cấu hình Google OAuth từ configuration
var googleClientId = builder.Configuration["Authentication:Google:ClientId"];
var googleClientSecret = builder.Configuration["Authentication:Google:ClientSecret"];

// Validate Google OAuth configuration
if (string.IsNullOrEmpty(googleClientId) || string.IsNullOrEmpty(googleClientSecret))
    throw new InvalidOperationException("Google OAuth configuration is missing. Please check your configuration.");

// Add services to the container
builder.Services.AddControllersWithViews();
builder.Services.AddHttpClient();
builder.Services.AddHttpContextAccessor();

// Register custom services
builder.Services.AddScoped<TokenHelper>();
builder.Services.AddScoped<ApiResponse>();
builder.Services.AddScoped<ApiService>();
builder.Services.AddScoped<IFriendsCache, FriendsCache>();

// Register SignalR services
builder.Services.AddSingleton<ConnectionService>();
builder.Services.AddSingleton<IUserIdProvider, CustomUserIdProvider>();
builder.Services.AddScoped<ChatHub>(); // Changed from Transient to Scoped

// Add caching services
builder.Services.AddMemoryCache();
builder.Services.AddDistributedMemoryCache();

// Configure SignalR
builder.Services.AddSignalR(options =>
{
    options.EnableDetailedErrors = true;
    options.KeepAliveInterval = TimeSpan.FromSeconds(15);
    options.ClientTimeoutInterval = TimeSpan.FromSeconds(30);
});

// Configure Session
builder.Services.AddSession(options =>
{
    options.Cookie.Name = ".AspNetCore.Session";
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.None;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
});

// Configure Authentication
builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = GoogleDefaults.AuthenticationScheme;
    })
    .AddCookie(options =>
    {
        options.LoginPath = "/Auth/Login";
        options.LogoutPath = "/Auth/Logout";
        options.ExpireTimeSpan = TimeSpan.FromHours(2);
        options.SlidingExpiration = true;
    })
    .AddGoogle(options =>
    {
        options.ClientId = googleClientId;
        options.ClientSecret = googleClientSecret;
        options.CallbackPath = "/auth/google-callback";

        options.Scope.Clear();
        options.Scope.Add("openid");
        options.Scope.Add("profile");
        options.Scope.Add("email");

        options.Events.OnRemoteFailure = context =>
        {
            var loggerFactory = context.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>();
            var logger = loggerFactory.CreateLogger("GoogleAuth");

            logger.LogError("Google authentication failed: {Error}, {Description}",
                context.Failure?.Message,
                context.Properties?.Items);

            context.Response.Redirect("/Auth/Login?error=" +
                                      Uri.EscapeDataString(context.Failure?.Message ?? "Unknown error"));
            context.HandleResponse();

            return Task.CompletedTask;
        };
    });
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowClientApp", policy =>
    {
        policy.WithOrigins("https://localhost:8888")
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials();
    });
});


var app = builder.Build();
app.UseCors("AllowClientApp");
// Configure the HTTP request pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error/Error");
    app.UseHsts();
}

// // Custom authentication middleware
// app.Use(async (context, next) =>
// {
//     var path = context.Request.Path;
//     
//     var isPublicPage =
//         path.StartsWithSegments("/Auth") ||
//         path.StartsWithSegments("/Admin/Login") ||
//         path.StartsWithSegments("/Error") ||
//         path.StartsWithSegments("/lib") ||
//         path.StartsWithSegments("/css") ||
//         path.StartsWithSegments("/js") ||
//         path.StartsWithSegments("/images") ||
//         path.StartsWithSegments("/favicon.ico");
//
//     if (isPublicPage)
//     {
//         await next();
//         return;
//     }
//
//     // Check for authentication token
//     if (!context.Request.Cookies.TryGetValue("AuthToken", out var token) || string.IsNullOrEmpty(token))
//     {
//         context.Response.Redirect("/Auth/Login");
//         return;
//     }
//
//     await next();
// });

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseCookiePolicy(new CookiePolicyOptions
{
    MinimumSameSitePolicy = SameSiteMode.None,
    Secure = CookieSecurePolicy.Always
});

app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

// Map SignalR hubs
app.MapHub<ChatHub>("/chatHub");
app.MapHub<FriendHub>("/friendHub");

// Configure routing
app.MapControllerRoute(
    "default",
    "{controller=Auth}/{action=Login}/{id?}");

app.Run();