using CardAccessManagement.Application.Common.Interfaces;
using CardAccessManagement.Application.Devices.Commands.CreateDevice;
using CardAccessManagement.Application.Devices.Commands.PullUsers;
using CardAccessManagement.Application.Devices.Commands.SyncEmployees;
using CardAccessManagement.Application.Devices.Commands.SyncLogs;
using CardAccessManagement.Application.Devices.Commands.TestConnection;
using CardAccessManagement.Application.Devices.Commands.UpdateDevice;
using CardAccessManagement.Application.Devices.Dtos;
using CardAccessManagement.Application.Devices.Queries;
using CardAccessManagement.Application.Devices.Queries.GetDeviceUsersQuery;
using CardAccessManagement.Application.Devices.Queries.GetDeviceJobs;
using CardAccessManagement.Domain.Enums;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using CardAccessManagement.Domain.Constants;

namespace CardAccessManagement.Web.Endpoints;

public class Devices : IEndpointGroup
{
    public static void Map(RouteGroupBuilder groupBuilder)
    {
        groupBuilder.RequireAuthorization()
            .RequireAuthorization(policy => policy.RequireRole(Roles.ITAdmin));

        groupBuilder.MapGet(GetDevices);

        groupBuilder.MapPost(CreateDevice)
            .Produces<ApiResponse<object?>>(StatusCodes.Status400BadRequest)
            .Produces<ApiResponse<object?>>(StatusCodes.Status409Conflict);

        groupBuilder.MapPut(UpdateDevice, "{id:int}")
            .Produces<ApiResponse<object?>>(StatusCodes.Status400BadRequest)
            .Produces<ApiResponse<object?>>(StatusCodes.Status404NotFound);

        groupBuilder.MapPost(SyncEmployees, "{deviceId:int}/sync-employees")
            .Produces<ApiResponse<object?>>(StatusCodes.Status400BadRequest)
            .Produces<ApiResponse<object?>>(StatusCodes.Status404NotFound)
            .Produces<ApiResponse<object?>>(StatusCodes.Status409Conflict);

        groupBuilder.MapPost(SyncLogs, "{deviceId:int}/sync-logs")
            .Produces<ApiResponse<object?>>(StatusCodes.Status404NotFound)
            .Produces<ApiResponse<object?>>(StatusCodes.Status409Conflict);

        groupBuilder.MapPost(PullUsers, "{deviceId:int}/pull-users")
            .Produces<ApiResponse<object?>>(StatusCodes.Status404NotFound)
            .Produces<ApiResponse<object?>>(StatusCodes.Status409Conflict);

        groupBuilder.MapPost(TestConnection, "{deviceId:int}/test-connection")
            .Produces<ApiResponse<object?>>(StatusCodes.Status404NotFound);

        groupBuilder.MapGet(GetDeviceUsers, "{deviceId:int}/users")
            .Produces<ApiResponse<object?>>(StatusCodes.Status404NotFound);

        groupBuilder.MapGet(GetDeviceJobs, "{deviceId:int}/jobs")
            .Produces<ApiResponse<object?>>(StatusCodes.Status404NotFound);

        groupBuilder.MapGet(GetDeviceLogs, "{deviceId:int}/logs")
            .Produces<ApiResponse<object?>>(StatusCodes.Status404NotFound);
    }

    [EndpointSummary("List registered biometric devices")]
    public static async Task<Ok<ApiResponse<IReadOnlyList<DeviceDto>>>> GetDevices(
        HttpContext httpContext,
        IQueryHandler<GetDevicesQuery, IReadOnlyList<DeviceDto>> handler,
        CancellationToken cancellationToken)
    {
        var devices = await handler.Handle(new GetDevicesQuery(), cancellationToken);
        return TypedResults.Ok(ApiResponse.Ok(devices, "Devices retrieved successfully.", StatusCodes.Status200OK, httpContext.TraceIdentifier));
    }

    [EndpointSummary("Register a biometric device")]
    public static async Task<Created<ApiResponse<DeviceDto>>> CreateDevice(
        [FromBody] CreateDeviceCommand command,
        HttpContext httpContext,
        ICommandHandler<CreateDeviceCommand, DeviceDto> handler,
        CancellationToken cancellationToken)
    {
        var device = await handler.Handle(command, cancellationToken);
        var response = ApiResponse.Ok(device, "Device registered successfully.", StatusCodes.Status201Created, httpContext.TraceIdentifier);
        return TypedResults.Created($"/api/Devices/{device.Id}", response);
    }

    [EndpointSummary("Update device settings")]
    public static async Task<Ok<ApiResponse<DeviceDto>>> UpdateDevice(
        [FromRoute] int id,
        [FromBody] UpdateDeviceRequest request,
        HttpContext httpContext,
        ICommandHandler<UpdateDeviceCommand, DeviceDto> handler,
        CancellationToken cancellationToken)
    {
        var command = new UpdateDeviceCommand(
            id,
            request.Name,
            request.LocationId,
            request.IpAddress,
            request.Port,
            request.Protocol,
            request.CommKeySecretName,
            request.IsActive);

        var device = await handler.Handle(command, cancellationToken);
        return TypedResults.Ok(ApiResponse.Ok(device, "Device updated successfully.", StatusCodes.Status200OK, httpContext.TraceIdentifier));
    }

    [EndpointSummary("Sync selected employees with card numbers to a biometric device")]
    [EndpointDescription("Validates each card number against active employees, saves it as a Pending card, maps the employees to DeviceUsers and queues asynchronous UpsertUser jobs for the device worker.")]
    public static async Task<Accepted<ApiResponse<SyncEmployeesToDeviceResponse>>> SyncEmployees(
    [FromRoute] int deviceId,
    [FromBody] SyncEmployeesToDeviceRequest request,
    HttpContext httpContext,
    ICommandHandler<SyncEmployeesToDeviceCommand, SyncEmployeesToDeviceResponse> handler,
    CancellationToken cancellationToken)
    {
        var command = new SyncEmployeesToDeviceCommand(
            deviceId,
            request.Employees,
            request.Privilege);

        var result = await handler.Handle(command, cancellationToken);

        var response = ApiResponse.Ok(
            result,
            "Employee sync jobs queued successfully.",
            StatusCodes.Status202Accepted,
            httpContext.TraceIdentifier);

        return TypedResults.Accepted($"/api/Devices/{deviceId}/jobs", response);
    }

    [EndpointSummary("Queue punch log sync from a biometric device")]
    public static async Task<Accepted<ApiResponse<QueueSyncDeviceLogsResponse>>> SyncLogs(
        [FromRoute] int deviceId,
        HttpContext httpContext,
        ICommandHandler<QueueSyncDeviceLogsCommand, QueueSyncDeviceLogsResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(new QueueSyncDeviceLogsCommand(deviceId), cancellationToken);
        var response = ApiResponse.Ok(result, "Device log sync job queued successfully.", StatusCodes.Status202Accepted, httpContext.TraceIdentifier);
        return TypedResults.Accepted($"/api/Devices/{deviceId}/jobs", response);
    }

    [EndpointSummary("Queue existing user pull from a biometric device")]
    [EndpointDescription("Queues an ADMS DATA QUERY USERINFO command so the device uploads enrolled user records to /iclock/cdata.")]
    public static async Task<Accepted<ApiResponse<QueuePullDeviceUsersResponse>>> PullUsers(
        [FromRoute] int deviceId,
        HttpContext httpContext,
        ICommandHandler<QueuePullDeviceUsersCommand, QueuePullDeviceUsersResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(new QueuePullDeviceUsersCommand(deviceId), cancellationToken);
        var response = ApiResponse.Ok(result, "Device user pull job queued successfully.", StatusCodes.Status202Accepted, httpContext.TraceIdentifier);
        return TypedResults.Accepted($"/api/Devices/{deviceId}/jobs", response);
    }

    [EndpointSummary("Test TCP/SDK connectivity to a biometric device")]
    public static async Task<Ok<ApiResponse<TestDeviceConnectionResponse>>> TestConnection(
        [FromRoute] int deviceId,
        HttpContext httpContext,
        ICommandHandler<TestDeviceConnectionCommand, TestDeviceConnectionResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(new TestDeviceConnectionCommand(deviceId), cancellationToken);
        return TypedResults.Ok(ApiResponse.Ok(result, "Device connection tested successfully.", StatusCodes.Status200OK, httpContext.TraceIdentifier));
    }

    [EndpointSummary("Get employee sync status on a device")]
    public static async Task<Ok<ApiResponse<IReadOnlyList<DeviceUserStatusDto>>>> GetDeviceUsers(
        [FromRoute] int deviceId,
        [FromQuery] DeviceUserSyncStatus? syncStatus,
        HttpContext httpContext,
        IQueryHandler<GetDeviceUsersQuery, IReadOnlyList<DeviceUserStatusDto>> handler,
        CancellationToken cancellationToken)
    {
        var users = await handler.Handle(new GetDeviceUsersQuery(deviceId, syncStatus), cancellationToken);
        return TypedResults.Ok(ApiResponse.Ok(users, "Device users retrieved successfully.", StatusCodes.Status200OK, httpContext.TraceIdentifier));
    }

    [EndpointSummary("Get queued/processed sync jobs for a device")]
    public static async Task<Ok<ApiResponse<IReadOnlyList<DeviceJobDto>>>> GetDeviceJobs(
        [FromRoute] int deviceId,
        [FromQuery] DeviceJobStatus? status,
        [FromQuery] int? take,
        HttpContext httpContext,
        IQueryHandler<GetDeviceJobsQuery, IReadOnlyList<DeviceJobDto>> handler,
        CancellationToken cancellationToken)
    {
        var jobs = await handler.Handle(
            new GetDeviceJobsQuery(deviceId, status, take is null or <= 0 ? 50 : take.Value),
            cancellationToken);
        return TypedResults.Ok(ApiResponse.Ok(jobs, "Device jobs retrieved successfully.", StatusCodes.Status200OK, httpContext.TraceIdentifier));
    }

    [EndpointSummary("Get synced attendance punch logs for a device")]
    public static async Task<Ok<ApiResponse<IReadOnlyList<DevicePunchLogDto>>>> GetDeviceLogs(
        [FromRoute] int deviceId,
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        [FromQuery] int? take,
        HttpContext httpContext,
        IQueryHandler<GetDevicePunchLogsQuery, IReadOnlyList<DevicePunchLogDto>> handler,
        CancellationToken cancellationToken)
    {
        var logs = await handler.Handle(
            new GetDevicePunchLogsQuery(deviceId, from, to, take is null or <= 0 ? 100 : take.Value),
            cancellationToken);
        return TypedResults.Ok(ApiResponse.Ok(logs, "Device punch logs retrieved successfully.", StatusCodes.Status200OK, httpContext.TraceIdentifier));
    }
}

public sealed record UpdateDeviceRequest(
    string Name,
    int? LocationId,
    string IpAddress,
    int Port,
    string Protocol,
    string? CommKeySecretName,
    bool IsActive);
