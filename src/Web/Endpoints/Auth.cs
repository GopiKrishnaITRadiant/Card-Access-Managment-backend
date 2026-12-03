using CardAccessManagement.Application.Auth.Common;
using CardAccessManagement.Application.Auth.Login;
using CardAccessManagement.Application.Auth.Logout;
using CardAccessManagement.Application.Auth.Me;
using CardAccessManagement.Application.Auth.MicrosoftLogin;
using CardAccessManagement.Application.Auth.Refresh;
using CardAccessManagement.Application.Common.Interfaces;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CardAccessManagement.Web.Endpoints;

public class Auth : IEndpointGroup
{
    public static void Map(RouteGroupBuilder groupBuilder)
    {
        groupBuilder.MapPost(Login, "login")
            .AllowAnonymous()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        groupBuilder.MapPost(Refresh, "refresh")
            .AllowAnonymous()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        groupBuilder.MapPost(Logout, "logout")
            .AllowAnonymous()
            .ProducesValidationProblem();

        groupBuilder.MapPost(MicrosoftLogin, "microsoft")
            .AllowAnonymous()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        groupBuilder.MapGet(Me, "me")
            .RequireAuthorization();
    }

    [EndpointSummary("Sign in with email and password")]
    [EndpointDescription("Authenticates a local AppUser and issues a JWT access token and rotating refresh token.")]
    public static async Task<Ok<AuthResponse>> Login(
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

        var response = await handler.Handle(command, cancellationToken);
        return TypedResults.Ok(response);
    }

    [EndpointSummary("Refresh access token")]
    [EndpointDescription("Validates and rotates a refresh token, issuing a new JWT access token and refresh token pair.")]
    public static async Task<Ok<AuthResponse>> Refresh(
        [FromBody] RefreshTokenRequest request,
        HttpContext httpContext,
        ICommandHandler<RefreshTokenCommand, AuthResponse> handler,
        CancellationToken cancellationToken)
    {
        var command = new RefreshTokenCommand(
            request.RefreshToken,
            GetClientIp(httpContext),
            GetUserAgent(httpContext));

        var response = await handler.Handle(command, cancellationToken);
        return TypedResults.Ok(response);
    }

    [EndpointSummary("Log out and revoke refresh token")]
    [EndpointDescription("Revokes the supplied refresh token, or all active sessions for that user when RevokeAllSessions is true.")]
    public static async Task<NoContent> Logout(
        [FromBody] LogoutRequest request,
        HttpContext httpContext,
        ICommandHandler<LogoutCommand> handler,
        CancellationToken cancellationToken)
    {
        var command = new LogoutCommand(
            request.RefreshToken,
            request.RevokeAllSessions,
            GetClientIp(httpContext));

        await handler.Handle(command, cancellationToken);
        return TypedResults.NoContent();
    }

    [EndpointSummary("Sign in with Microsoft Entra ID")]
    [EndpointDescription("Validates a Microsoft Entra ID token and issues an application JWT access token and refresh token.")]
    public static async Task<Ok<AuthResponse>> MicrosoftLogin(
        [FromBody] MicrosoftLoginRequest request,
        HttpContext httpContext,
        ICommandHandler<MicrosoftLoginCommand, AuthResponse> handler,
        CancellationToken cancellationToken)
    {
        var command = new MicrosoftLoginCommand(
            request.IdToken,
            GetClientIp(httpContext),
            GetUserAgent(httpContext));

        var response = await handler.Handle(command, cancellationToken);
        return TypedResults.Ok(response);
    }

    [EndpointSummary("Get current authenticated user")]
    [EndpointDescription("Returns the profile of the currently authenticated AppUser.")]
    public static async Task<Ok<AuthUserDto>> Me(
        IQueryHandler<GetCurrentUserQuery, AuthUserDto> handler,
        CancellationToken cancellationToken)
    {
        var user = await handler.Handle(new GetCurrentUserQuery(), cancellationToken);
        return TypedResults.Ok(user);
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
