using CardAccessManagement.Application.Common.Interfaces;
using CardAccessManagement.Application.Employee.Queries.EmployeeList;
using CardAccessManagement.Application.Employees.Commands.CreateEmployee;
using CardAccessManagement.Application.Employees.Commands.InactiveEmployee;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace CardAccessManagement.Web.Endpoints;

public class Employees : IEndpointGroup
{
    public static void Map(RouteGroupBuilder groupBuilder)
    {
        // groupBuilder.RequireAuthorization();

        groupBuilder.MapPost(CreateEmployee)
            .Produces<ApiResponse<object?>>(StatusCodes.Status400BadRequest)
            .Produces<ApiResponse<object?>>(StatusCodes.Status409Conflict);

        groupBuilder.MapPatch(InactiveEmployee, "{id:int}/inactive")
            .Produces<ApiResponse<object?>>(StatusCodes.Status400BadRequest)
            .Produces<ApiResponse<object?>>(StatusCodes.Status404NotFound)
            .Produces<ApiResponse<object?>>(StatusCodes.Status409Conflict);
        
        groupBuilder.MapGet(GetEmployeeList)
            .Produces<ApiResponse<EmployeeListResponse>>(StatusCodes.Status200OK)
            .Produces<ApiResponse<object?>>(StatusCodes.Status400BadRequest);
    }

    [EndpointSummary("Create employee")]
    [EndpointDescription("Creates a new active employee after validating master references and company-scoped employee code uniqueness.")]
    public static async Task<Created<ApiResponse<CreateEmployeeResponse>>> CreateEmployee(
        [FromBody] CreateEmployeeCommand command,
        HttpContext httpContext,
        ICommandHandler<CreateEmployeeCommand, CreateEmployeeResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(command, cancellationToken);
        var response = ApiResponse.Ok(
            result,
            "Employee created successfully.",
            StatusCodes.Status201Created,
            httpContext.TraceIdentifier);

        return TypedResults.Created($"/api/Employees/{result.Id}", response);
    }

    [EndpointSummary("Deactivate employee")]
    [EndpointDescription("Marks an employee inactive, deactivates active/pending access cards, revokes linked app user access, and queues device user disable jobs.")]
    public static async Task<Ok<ApiResponse<InactiveEmployeeResponse>>> InactiveEmployee(
        [FromRoute] int id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] InactiveEmployeeRequest? request,
        HttpContext httpContext,
        ICommandHandler<InactiveEmployeeCommand, InactiveEmployeeResponse> handler,
        CancellationToken cancellationToken)
    {
        var command = new InactiveEmployeeCommand(id, request?.DateOfResigning, request?.Status);
        var result = await handler.Handle(command, cancellationToken);
        return TypedResults.Ok(ApiResponse.Ok(result, "Employee deactivated successfully.", StatusCodes.Status200OK, httpContext.TraceIdentifier));
    }

    [EndpointSummary("Get employee List")]
    [EndpointDescription("Get employee list with pagination and optional filtering by team and search term.")]
    public static async Task<Ok<ApiResponse<EmployeeListResponse>>> GetEmployeeList(
        [AsParameters] EmployeeQuery query,
        HttpContext httpContext,
        IQueryHandler<EmployeeQuery, EmployeeListResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(query, cancellationToken);
        return TypedResults.Ok(ApiResponse.Ok(result, "Employee list retrieved successfully.", StatusCodes.Status200OK, httpContext.TraceIdentifier));
    }
}

public sealed record InactiveEmployeeRequest(
    DateOnly? DateOfResigning = null,
    string? Status = null);
