using System.Text;
using CardAccessManagement.Application.Devices.Adms;
using CardAccessManagement.Infrastructure.Data;
using CardAccessManagement.Infrastructure.Data.Seeding;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy
            .WithOrigins("http://localhost:5173")
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials();
    });
});

// Add services to the container.
builder.AddServiceDefaults();

builder.AddKeyVaultIfConfigured();
builder.AddApplicationServices();
builder.AddInfrastructureServices();
builder.AddWebServices();

// NEW: only add this if IAdmsDeviceService isn't already registered elsewhere
builder.Services.AddScoped<IAdmsDeviceService, AdmsDeviceService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();

    var initialiser = scope.ServiceProvider
        .GetRequiredService<ApplicationDbContextInitialiser>();

    await initialiser.InitialiseAsync();
    Console.WriteLine("Database connected successfully.");

    if (args.Contains("--seed"))
    {
        var seedRunner = scope.ServiceProvider
            .GetRequiredService<DatabaseSeedRunner>();

        await seedRunner.RunAsync();
        Console.WriteLine("Database seeding completed.");
        return;
    }
}
else
{
    app.UseHsts();
}

// app.UseHttpsRedirection();

app.Use(async (context, next) =>
{
    var logger = context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("IncomingHttp");
    var remoteIp = context.Connection.RemoteIpAddress?.ToString();
    var method = context.Request.Method;
    var path = context.Request.Path.Value;
    var query = context.Request.QueryString.Value;

    await next();

    logger.LogInformation(
        "[HTTP] {RemoteIp} -> {Method} {Path}{Query} => {StatusCode}",
        remoteIp,
        method,
        path,
        query,
        context.Response.StatusCode);
});

// NEW: ADMS devices call /iclock/cdata.aspx etc. Strip ".aspx" BEFORE routing.
// (The logger above runs first, so your logs still show the original path.)
app.Use(async (context, next) =>
{
    var path = context.Request.Path.Value;
    if (path is not null &&
        path.StartsWith("/iclock/", StringComparison.OrdinalIgnoreCase) &&
        path.EndsWith(".aspx", StringComparison.OrdinalIgnoreCase))
    {
        context.Request.Path = path[..^5];
    }

    await next();
});

// NEW: explicit routing so the rewrite above takes effect
app.UseRouting();

app.UseExceptionHandler(options => { });

app.UseStatusCodePages(async statusCodeContext =>
{
    var httpContext = statusCodeContext.HttpContext;

    if (httpContext.Response.HasStarted)
    {
        return;
    }

    var statusCode = httpContext.Response.StatusCode;

    var message = statusCode switch
    {
        StatusCodes.Status400BadRequest => "Invalid request parameters.",
        StatusCodes.Status401Unauthorized => "Authentication is required.",
        StatusCodes.Status403Forbidden =>
            "You do not have permission to perform this action.",
        StatusCodes.Status404NotFound =>
            "The requested endpoint or resource was not found.",
        StatusCodes.Status405MethodNotAllowed =>
            "HTTP method is not allowed for this endpoint.",
        _ => "Request could not be processed."
    };

    var response = ApiResponse.Fail(
        statusCode,
        message,
        traceId: httpContext.TraceIdentifier);

    await httpContext.Response.WriteAsJsonAsync(
        response,
        httpContext.RequestAborted);
});

app.UseCors("Frontend");

app.UseFileServer();

app.UseAuthentication();
app.UseAuthorization();

app.MapOpenApi();
app.MapScalarApiReference();

app.Map("/", () => Results.Redirect("/scalar"));

app.MapDefaultEndpoints();
app.MapEndpoints(typeof(Program).Assembly);

app.Run();