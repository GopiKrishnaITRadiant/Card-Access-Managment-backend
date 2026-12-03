using CardAccessManagement.Application.Common.Interfaces;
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
        groupBuilder.RequireAuthorization();

        groupBuilder.MapPost(CreateEmployee)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        groupBuilder.MapPatch(InactiveEmployee, "{id:int}/inactive")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    [EndpointSummary("Create employee")]
    [EndpointDescription("Creates a new active employee after validating master references and company-scoped employee code uniqueness.")]
    public static async Task<Created<CreateEmployeeResponse>> CreateEmployee(
        [FromBody] CreateEmployeeCommand command,
        ICommandHandler<CreateEmployeeCommand, CreateEmployeeResponse> handler,
        CancellationToken cancellationToken)
    {
        var response = await handler.Handle(command, cancellationToken);
        return TypedResults.Created($"/api/Employees/{response.Id}", response);
    }

    [EndpointSummary("Deactivate employee")]
    [EndpointDescription("Marks an employee inactive, deactivates active/pending access cards, revokes linked app user access, and queues device user disable jobs.")]
    public static async Task<Ok<InactiveEmployeeResponse>> InactiveEmployee(
        [FromRoute] int id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] InactiveEmployeeRequest? request,
        ICommandHandler<InactiveEmployeeCommand, InactiveEmployeeResponse> handler,
        CancellationToken cancellationToken)
    {
        var command = new InactiveEmployeeCommand(id, request?.DateOfResigning, request?.Status);
        var response = await handler.Handle(command, cancellationToken);
        return TypedResults.Ok(response);
    }
}

public sealed record InactiveEmployeeRequest(
    DateOnly? DateOfResigning = null,
    string? Status = null);
