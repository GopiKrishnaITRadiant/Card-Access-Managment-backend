using CardAccessManagement.Application.Common.Exceptions;
using CardAccessManagement.Application.Common.Interfaces;
using CardAccessManagement.Domain.Common;
using CardAccessManagement.Domain.Entities;
using CardAccessManagement.Domain.Enums;
using FluentValidation.Results;
using EmployeeEntity = CardAccessManagement.Domain.Entities.Employee;
using ValidationException = CardAccessManagement.Application.Common.Exceptions.ValidationException;

namespace CardAccessManagement.Application.Employees.Commands.CreateEmployee;

public sealed class CreateEmployeeCommandHandler(
    IApplicationDbContext context,
    IValidator<CreateEmployeeCommand> validator)
    : ICommandHandler<CreateEmployeeCommand, CreateEmployeeResponse>
{
    public async Task<CreateEmployeeResponse> Handle(
        CreateEmployeeCommand command,
        CancellationToken cancellationToken = default)
    {
        var validationResult = await validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            throw new ValidationException(validationResult.Errors);
        }

        var employeeCode = command.EmployeeCode.Trim();
        var employeeName = command.EmployeeName.Trim();
        var normalizedCode = employeeCode.ToLowerInvariant();

        var duplicateExists = await context.Employees
            .AsNoTracking()
            .AnyAsync(
                e => e.CompanyId == command.CompanyId && e.EmployeeCode.ToLower() == normalizedCode,
                cancellationToken);

        if (duplicateExists)
        {
            throw new ConflictException(
                $"An employee with code '{employeeCode}' already exists in company {command.CompanyId}.");
        }

        var employee = new EmployeeEntity
        {
            EmployeeCode = employeeCode,
            EmployeeName = employeeName,
            CompanyId = command.CompanyId,
            DepartmentId = command.DepartmentId,
            DesignationId = command.DesignationId,
            GradeId = command.GradeId,
            LocationId = command.LocationId,
            TeamId = command.TeamId,
            EmploymentTypeId = command.EmploymentTypeId,
            CategoryId = command.CategoryId,
            HolidayGroupId = command.HolidayGroupId,
            ShiftGroupId = command.ShiftGroupId,
            ShiftRosterId = command.ShiftRosterId,
            Gender = command.Gender,
            DateOfJoining = command.DateOfJoining,
            DateOfConfirmation = command.DateOfConfirmation,
            PhotoBlobPath = string.IsNullOrWhiteSpace(command.PhotoBlobPath) ? null : command.PhotoBlobPath.Trim(),
            Status = "Working",
            Source = EmployeeSource.Manual,
            IsActive = true,
        };

        await context.Employees.AddAsync(employee, cancellationToken);

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsEmployeeCodeUniqueConstraintViolation(ex))
        {
            throw new ConflictException(
                $"An employee with code '{employeeCode}' already exists in company {command.CompanyId}.");
        }

        return new CreateEmployeeResponse(
            employee.Id,
            employee.EmployeeCode,
            employee.EmployeeName,
            employee.CompanyId,
            employee.DepartmentId,
            employee.Status,
            employee.IsActive);
    }

    private static bool IsEmployeeCodeUniqueConstraintViolation(DbUpdateException ex)
    {
        return ex.InnerException?.Message.Contains(
            "UX_Employees_CompanyId_EmployeeCode",
            StringComparison.OrdinalIgnoreCase) == true;
    }
}
