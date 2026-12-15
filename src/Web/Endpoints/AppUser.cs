using CardAccessManagement.Application.AppUsers.Dtos;
using CardAccessManagement.Application.AppUsers.Queries;
using CardAccessManagement.Application.Common.Interfaces;
using CardAccessManagement.Domain.Constants;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CardAccessManagement.Web.Endpoints;

public class AppUsers : IEndpointGroup
{
    public static void Map(RouteGroupBuilder groupBuilder)
    {
        groupBuilder.RequireAuthorization();

        groupBuilder.MapGet("/", GetAppUsers);
    }

    public static async Task<Ok<ApiResponse<IReadOnlyList<GetAppUserDto>>>> GetAppUsers(
        HttpContext httpContext,
        IQueryHandler<GetAppUserQuery, IReadOnlyList<GetAppUserDto>> handler,
        CancellationToken cancellationToken)
    {
        var appUsers = await handler.Handle(
            new GetAppUserQuery(),
            cancellationToken);

        return TypedResults.Ok(
            ApiResponse.Ok(
                appUsers,
                "App users retrieved successfully",
                StatusCodes.Status200OK,
                httpContext.TraceIdentifier));
    }
}