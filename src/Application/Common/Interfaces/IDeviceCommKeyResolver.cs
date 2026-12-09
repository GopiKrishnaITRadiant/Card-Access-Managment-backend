namespace CardAccessManagement.Application.Common.Interfaces;

public interface IDeviceCommKeyResolver
{
    int Resolve(string? secretName);
}
