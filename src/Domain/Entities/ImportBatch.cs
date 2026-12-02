using CardAccessManagement.Domain.Common;
using CardAccessManagement.Domain.Enums;

namespace CardAccessManagement.Domain.Entities;

public class ImportBatch : BaseEntity
{
    public string FileName { get; set; } = string.Empty;
    public string? BlobPath { get; set; }

    public int ImportedBy { get; set; }
    public AppUser Importer { get; set; } = null!;

    public int TotalRows { get; set; }
    public int SuccessRows { get; set; }
    public int FailedRows { get; set; }
    public ImportStatus Status { get; set; } = ImportStatus.Preview;
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }

    public ICollection<ImportError> Errors { get; set; } = new List<ImportError>();
    public ICollection<Employee> Employees { get; set; } = new List<Employee>();
}
