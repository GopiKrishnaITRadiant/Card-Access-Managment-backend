using Azure.Core;
using CardAccessManagement.Application.Auth.Common;
using CardAccessManagement.Application.Auth.Login;
using CardAccessManagement.Application.Auth.Logout;
using CardAccessManagement.Application.Auth.Me;
using CardAccessManagement.Application.Auth.MicrosoftLogin;
using CardAccessManagement.Application.Auth.Refresh;
using CardAccessManagement.Application.Common.Interfaces;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using CardAccessManagement.Web.Common;


namespace CardAccessManagement.Web.Endpoints;

public class Auth : IEndpointGroup
{
    public static void Map(RouteGroupBuilder groupBuilder)
    {
        groupBuilder.MapPost(Login, "login")
            .AllowAnonymous()
            .Produces<ApiResponse<object?>>(StatusCodes.Status400BadRequest)
            .Produces<ApiResponse<object?>>(StatusCodes.Status401Unauthorized)
            .Produces<ApiResponse<object?>>(StatusCodes.Status403Forbidden);

        groupBuilder.MapPost(Refresh, "refresh")
            .AllowAnonymous()
            .Produces<ApiResponse<object?>>(StatusCodes.Status400BadRequest)
            .Produces<ApiResponse<object?>>(StatusCodes.Status401Unauthorized)
            .Produces<ApiResponse<object?>>(StatusCodes.Status403Forbidden);

        groupBuilder.MapPost(Logout, "logout")
            .AllowAnonymous()
            .Produces<ApiResponse<object?>>(StatusCodes.Status400BadRequest);

        groupBuilder.MapPost(MicrosoftLogin, "microsoft")
            .AllowAnonymous()
            .Produces<ApiResponse<object?>>(StatusCodes.Status400BadRequest)
            .Produces<ApiResponse<object?>>(StatusCodes.Status401Unauthorized)
            .Produces<ApiResponse<object?>>(StatusCodes.Status403Forbidden);

        groupBuilder.MapGet(Me, "me")
            .RequireAuthorization();
    }

    [EndpointSummary("Sign in with email and password")]
    [EndpointDescription("Authenticates a local AppUser and issues a JWT access token and rotating refresh token.")]
    public static async Task<Ok<ApiResponse<AuthResponse>>> Login(
        [FromBody] LoginRequest request,
        HttpContext httpContext,
        ICommandHandler<AppUserLoginCommand, AuthResponse> handler,
        CancellationToken cancellationToken)
    {
        var command = new AppUserLoginCommand(
            request.Email,
            request.Password,
            GetClientIp(httpContext),
            GetUserAgent(httpContext));

        var result = await handler.Handle(command, cancellationToken);
        httpContext.Response.Cookies.Append("refreshToken", result.RefreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Expires = result.RefreshTokenExpiresAt
        });
        return TypedResults.Ok(ApiResponse.Ok(result, "Signed in successfully.", StatusCodes.Status200OK, httpContext.TraceIdentifier));
    }

    [EndpointSummary("Refresh access token")]
    [EndpointDescription("Validates and rotates the refresh token stored in the refreshToken cookie.")]
    public static async Task<Results<
    Ok<ApiResponse<AuthResponse>>,
    UnauthorizedHttpResult>> Refresh(
    HttpContext httpContext,
    IWebHostEnvironment environment,
    ICommandHandler<RefreshTokenCommand, AuthResponse> handler,
    CancellationToken cancellationToken)
    {
        var refreshToken = httpContext.Request.Cookies["refreshToken"];

        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return TypedResults.Unauthorized();
        }

        var command = new RefreshTokenCommand(refreshToken, GetClientIp(httpContext), GetUserAgent(httpContext));
        var result = await handler.Handle(command, cancellationToken);

        httpContext.Response.Cookies.Append("refreshToken", result.RefreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Expires = result.RefreshTokenExpiresAt,
            IsEssential = true
        });

        return TypedResults.Ok(ApiResponse.Ok(result, "Token refreshed successfully.", StatusCodes.Status200OK, httpContext.TraceIdentifier));
    }

    [EndpointSummary("Log out and revoke refresh token")]
    [EndpointDescription("Revokes the supplied refresh token, or all active sessions for that user when RevokeAllSessions is true.")]

    public static async Task<Ok<ApiResponse<object?>>> Logout(
    HttpContext httpContext,
    ICommandHandler<LogoutCommand> handler,
    IWebHostEnvironment environment,
    CancellationToken cancellationToken)
    {
        var refreshToken = httpContext.Request.Cookies["refreshToken"];

        if (!string.IsNullOrWhiteSpace(refreshToken))
        {
            var command = new LogoutCommand(
                refreshToken,
                false,
                GetClientIp(httpContext));

            await handler.Handle(command, cancellationToken);
        }

        httpContext.Response.Cookies.Delete("refreshToken", CookieOptionsHelper.ClearRefreshToken(isProduction: environment.IsProduction()));
        return TypedResults.Ok(ApiResponse.OkMessage("Logged out successfully.", StatusCodes.Status200OK, httpContext.TraceIdentifier));
    }

    [EndpointSummary("Sign in with Microsoft Entra ID")]
    [EndpointDescription("Validates a Microsoft Entra ID token and issues an application JWT access token and refresh token.")]
    public static async Task<Ok<ApiResponse<AuthResponse>>> MicrosoftLogin(
        [FromBody] MicrosoftLoginRequest request,
        HttpContext httpContext,
        ICommandHandler<MicrosoftLoginCommand, AuthResponse> handler,
        CancellationToken cancellationToken)
    {
        var command = new MicrosoftLoginCommand(
            request.IdToken,
            GetClientIp(httpContext),
            GetUserAgent(httpContext));

        var result = await handler.Handle(command, cancellationToken);
        return TypedResults.Ok(ApiResponse.Ok(result, "Signed in with Microsoft successfully.", StatusCodes.Status200OK, httpContext.TraceIdentifier));
    }

    [EndpointSummary("Get current authenticated user")]
    [EndpointDescription("Returns the profile of the currently authenticated AppUser.")]
    public static async Task<Ok<ApiResponse<AuthUserDto>>> Me(
        HttpContext httpContext,
        IQueryHandler<GetCurrentUserQuery, AuthUserDto> handler,
        CancellationToken cancellationToken)
    {
        var user = await handler.Handle(new GetCurrentUserQuery(), cancellationToken);
        return TypedResults.Ok(ApiResponse.Ok(user, "Current user retrieved successfully.", StatusCodes.Status200OK, httpContext.TraceIdentifier));
    }

    private static string? GetClientIp(HttpContext httpContext) =>
        httpContext.Connection.RemoteIpAddress?.ToString();

    private static string? GetUserAgent(HttpContext httpContext) =>
        httpContext.Request.Headers.UserAgent.ToString();
}

public sealed record LoginRequest(string Email, string Password);

public sealed record RefreshTokenRequest(string RefreshToken);

public sealed record LogoutRequest(string RefreshToken, bool RevokeAllSessions = false);

public sealed record MicrosoftLoginRequest(string IdToken);
