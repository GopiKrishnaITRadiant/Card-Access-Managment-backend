using CardAccessManagement.Application.Common.Interfaces;
using CardAccessManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CardAccessManagement.Application.AppUsers.Commands.CreateUser;

public sealed class CreateAppUserCommandHandler(
    IApplicationDbContext context,
    IPasswordHasher passwordHasher)
    : ICommandHandler<CreateAppUserCommand, int>
{
    public async Task<int> Handle(
        CreateAppUserCommand request,
        CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var employeeCode = request.EmployeeCode.Trim();

        var emailExists = await context.AppUsers
            .AnyAsync(user => user.Email.ToLower() == email, cancellationToken);

        if (emailExists)
        {
            throw new InvalidOperationException(
                $"An app user with email '{email}' already exists.");
        }


        var user = new AppUser
        {
            Email = email
        };

        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);

        await context.AppUsers.AddAsync(user, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        return user.Id;
    }
}