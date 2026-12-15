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
