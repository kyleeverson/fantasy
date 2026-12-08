using Aetheria.Game;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<World>();
builder.Services.AddSingleton<GameEngine>();
builder.Services.AddSingleton<GameStore>();
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 4096);
var app = builder.Build();

app.Use(async (context, next) =>
{
    context.Response.Headers.XContentTypeOptions = "nosniff";
    context.Response.Headers.ContentSecurityPolicy = "default-src 'self'; script-src 'self'; style-src 'self'; img-src 'self' data:; connect-src 'self'; object-src 'none'; base-uri 'self'; frame-ancestors 'none'";
    if (context.Request.Method == "POST" && context.Request.Headers["Sec-Fetch-Site"] == "cross-site")
    {
        context.Response.StatusCode = 403;
        return;
    }
    try { await next(); }
    catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
    {
        app.Logger.LogError(ex, "The journey could not be loaded or saved");
        context.Response.StatusCode = 500;
        await context.Response.WriteAsJsonAsync(new { error = ex is InvalidDataException ? ex.Message : "The journey could not be saved. Check the server's save directory permissions and try again." });
    }
});
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapGet("/api/game", async (HttpContext context, GameStore store) => Results.Ok(await store.Execute(PlayerId(context))));
app.MapPost("/api/action", async (HttpContext context, GameAction action, GameStore store) =>
    Results.Ok(await store.Execute(PlayerId(context), action)));
app.MapPost("/api/new", async (HttpContext context, NewJourney request, GameStore store) =>
    Results.Ok(await store.Execute(PlayerId(context), reset: true, name: request.Name)));
app.MapGet("/health", () => Results.Ok(new { status = "ready", game = "Aetheria" }));
app.Run();

static Guid PlayerId(HttpContext context)
{
    if (Guid.TryParseExact(context.Request.Cookies["aetheria-journey"], "N", out var id)) return id;
    id = Guid.NewGuid();
    context.Response.Cookies.Append("aetheria-journey", id.ToString("N"), new CookieOptions
    {
        HttpOnly = true, SameSite = SameSiteMode.Strict, Secure = context.Request.IsHttps,
        MaxAge = TimeSpan.FromDays(365), IsEssential = true
    });
    return id;
}

public sealed record NewJourney(string? Name);
