using System.Text;
using CardAccessManagement.Application.Devices.Adms;
using Microsoft.AspNetCore.Mvc;

namespace CardAccessManagement.Web.Endpoints;

/// <summary>
/// eSSL / ZKTeco ADMS (iClock Push) protocol endpoints.
/// Devices communicate using plain-text payloads at <c>/iclock/*</c>.
/// </summary>
public class IClock : IEndpointGroup
{
    public static string? RoutePrefix => "/iclock";

    public static void Map(RouteGroupBuilder groupBuilder)
    {
        groupBuilder.AllowAnonymous();

        groupBuilder.MapGet(Handshake, "cdata")
            .ExcludeFromDescription().AllowAnonymous();

        groupBuilder.MapPost(ReceiveData, "cdata")
            .ExcludeFromDescription().AllowAnonymous();

        groupBuilder.MapGet(GetCommands, "getrequest")
            .ExcludeFromDescription().AllowAnonymous();

        groupBuilder.MapPost(CommandAck, "devicecmd")
            .ExcludeFromDescription();
    }

    public static async Task<IResult> Handshake(
        [FromQuery(Name = "SN")] string? sn,
        HttpContext httpContext,
        IAdmsDeviceService admsService,
        ILogger<IClock> logger,
        CancellationToken cancellationToken)
    {
        var remoteIp = httpContext.Connection.RemoteIpAddress?.ToString();

        if (string.IsNullOrWhiteSpace(sn))
        {
            logger.LogWarning("[ADMS Handshake] Missing SN from {RemoteIp}. Returning UNKNOWN DEVICE.", remoteIp);
            return UnknownDevice();
        }

        var response = await admsService.GetHandshakeOptionsAsync(sn, cancellationToken);
        if (response is null)
        {
            logger.LogWarning("[ADMS Handshake] Unknown or inactive SN={SerialNumber} from {RemoteIp}.", sn, remoteIp);
            return UnknownDevice();
        }

        logger.LogInformation("[ADMS Handshake] SN={SerialNumber} RemoteIp={RemoteIp} -> Response:\n{Response}", sn, remoteIp, response);
        return Results.Text(response, "text/plain", Encoding.UTF8);
    }

    public static async Task<IResult> ReceiveData(
        [FromQuery(Name = "SN")] string? sn,
        [FromQuery(Name = "table")] string? table,
        HttpContext httpContext,
        IAdmsDeviceService admsService,
        ILogger<IClock> logger,
        CancellationToken cancellationToken)
    {
        var remoteIp = httpContext.Connection.RemoteIpAddress?.ToString();

        if (string.IsNullOrWhiteSpace(sn))
        {
            logger.LogWarning("[ADMS ReceiveData] Missing SN from {RemoteIp}.", remoteIp);
            return UnknownDevice();
        }

        var body = await ReadBodyAsync(httpContext.Request, cancellationToken);
        var response = await admsService.IngestDataAsync(sn, table, body, cancellationToken);

        if (response is null)
        {
            logger.LogWarning("[ADMS ReceiveData] Unknown or inactive SN={SerialNumber} Table={Table} from {RemoteIp}.", sn, table, remoteIp);
            return UnknownDevice();
        }

        logger.LogInformation(
            "[ADMS ReceiveData] SN={SerialNumber} Table={Table} RemoteIp={RemoteIp} Body={Body} -> Response={Response}",
            sn,
            table,
            remoteIp,
            TruncateForLog(body),
            response);

        return Results.Text(response, "text/plain", Encoding.UTF8);
    }

    public static async Task<IResult> GetCommands(
        [FromQuery(Name = "SN")] string? sn,
        HttpContext httpContext,
        IAdmsDeviceService admsService,
        ILogger<IClock> logger,
        CancellationToken cancellationToken)
    {
        var remoteIp = httpContext.Connection.RemoteIpAddress?.ToString();

        if (string.IsNullOrWhiteSpace(sn))
        {
            logger.LogWarning("[ADMS GetCommands] Missing SN from {RemoteIp}.", remoteIp);
            return UnknownDevice();
        }

        var response = await admsService.GetPendingCommandsAsync(sn, cancellationToken);
        if (response is null)
        {
            logger.LogWarning("[ADMS GetCommands] Unknown or inactive SN={SerialNumber} from {RemoteIp}.", sn, remoteIp);
            return UnknownDevice();
        }

        logger.LogInformation("[ADMS GetCommands] SN={SerialNumber} RemoteIp={RemoteIp} -> Response:\n{Response}", sn, remoteIp, response);
        return Results.Text(response, "text/plain", Encoding.UTF8);
    }

    public static async Task<IResult> CommandAck(
        [FromQuery(Name = "SN")] string? sn,
        HttpContext httpContext,
        IAdmsDeviceService admsService,
        ILogger<IClock> logger,
        CancellationToken cancellationToken)
    {
        var remoteIp = httpContext.Connection.RemoteIpAddress?.ToString();

        if (string.IsNullOrWhiteSpace(sn))
        {
            logger.LogWarning("[ADMS CommandAck] Missing SN from {RemoteIp}.", remoteIp);
            return UnknownDevice();
        }

        var body = await ReadBodyAsync(httpContext.Request, cancellationToken);
        var response = await admsService.ProcessCommandAckAsync(sn, body, cancellationToken);

        if (response is null)
        {
            logger.LogWarning("[ADMS CommandAck] Unknown or inactive SN={SerialNumber} from {RemoteIp}.", sn, remoteIp);
            return UnknownDevice();
        }

        logger.LogInformation(
            "[ADMS CommandAck] SN={SerialNumber} RemoteIp={RemoteIp} Body={Body} -> Response={Response}",
            sn,
            remoteIp,
            TruncateForLog(body),
            response);

        return Results.Text(response, "text/plain", Encoding.UTF8);
    }

    private static string TruncateForLog(string value, int maxLength = 500)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "<empty>";
        }

        return value.Length <= maxLength ? value : $"{value[..maxLength]}...(truncated)";
    }

    private static IResult UnknownDevice() =>
        Results.Text("UNKNOWN DEVICE", "text/plain", Encoding.UTF8, StatusCodes.Status401Unauthorized);

    private static async Task<string> ReadBodyAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(request.Body, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        return await reader.ReadToEndAsync(cancellationToken);
    }
}
