using CardAccessManagement.Domain.Common;

namespace CardAccessManagement.Domain.Entities;

public class ImportError : BaseEntity
{
    public int ImportBatchId { get; set; }
    public ImportBatch ImportBatch { get; set; } = null!;

    public int RowNumber { get; set; }
    public string? EmployeeCode { get; set; }
    public string? FieldName { get; set; }
    public string ErrorMessage { get; set; } = string.Empty;

    // jsonb column: configure with HasColumnType("jsonb")
    public string? RawData { get; set; }
}
