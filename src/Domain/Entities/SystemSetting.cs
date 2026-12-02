using CardAccessManagement.Domain.Common;

namespace CardAccessManagement.Domain.Entities;

public class SystemSetting : BaseEntity
{
    public string SettingKey { get; set; } = string.Empty;
    public string SettingValue { get; set; } = string.Empty;
    public string? Description { get; set; }

    public int? ModifiedBy { get; set; }
    public DateTimeOffset? ModifiedAt { get; set; }
}
