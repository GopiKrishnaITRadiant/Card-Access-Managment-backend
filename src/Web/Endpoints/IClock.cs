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
            .ExcludeFromDescription();

        groupBuilder.MapPost(ReceiveData, "cdata")
            .ExcludeFromDescription();

        groupBuilder.MapGet(GetCommands, "getrequest")
            .ExcludeFromDescription();

        groupBuilder.MapPost(CommandAck, "devicecmd")
            .ExcludeFromDescription();
    }

    public static async Task<IResult> Handshake(
        [FromQuery(Name = "SN")] string? sn,
        IAdmsDeviceService admsService,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(sn))
        {
            return UnknownDevice();
        }

        var response = await admsService.GetHandshakeOptionsAsync(sn, cancellationToken);
        return response is null
            ? UnknownDevice()
            : Results.Text(response, "text/plain", Encoding.UTF8);
    }

    public static async Task<IResult> ReceiveData(
        [FromQuery(Name = "SN")] string? sn,
        [FromQuery(Name = "table")] string? table,
        HttpContext httpContext,
        IAdmsDeviceService admsService,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(sn))
        {
            return UnknownDevice();
        }

        var body = await ReadBodyAsync(httpContext.Request, cancellationToken);
        var response = await admsService.IngestDataAsync(sn, table, body, cancellationToken);

        return response is null
            ? UnknownDevice()
            : Results.Text(response, "text/plain", Encoding.UTF8);
    }

    public static async Task<IResult> GetCommands(
        [FromQuery(Name = "SN")] string? sn,
        IAdmsDeviceService admsService,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(sn))
        {
            return UnknownDevice();
        }

        var response = await admsService.GetPendingCommandsAsync(sn, cancellationToken);
        return response is null
            ? UnknownDevice()
            : Results.Text(response, "text/plain", Encoding.UTF8);
    }

    public static async Task<IResult> CommandAck(
        [FromQuery(Name = "SN")] string? sn,
        HttpContext httpContext,
        IAdmsDeviceService admsService,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(sn))
        {
            return UnknownDevice();
        }

        var body = await ReadBodyAsync(httpContext.Request, cancellationToken);
        var response = await admsService.ProcessCommandAckAsync(sn, body, cancellationToken);

        return response is null
            ? UnknownDevice()
            : Results.Text(response, "text/plain", Encoding.UTF8);
    }

    private static IResult UnknownDevice() =>
        Results.Text("UNKNOWN DEVICE", "text/plain", Encoding.UTF8, StatusCodes.Status401Unauthorized);

    private static async Task<string> ReadBodyAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(request.Body, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        return await reader.ReadToEndAsync(cancellationToken);
    }
}
