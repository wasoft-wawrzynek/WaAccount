using FluentAssertions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WaAccount.Common.Auth;
using WaAccount.Mortgage.Notifications;
using WaAccount.Mortgage.Database;
using WaAccount.Mortgage.Database.Repositories;

namespace WaAccount.Mortgage.Tests.Integration.Notifications;

public class UserAuthenticatedNotificationTests
{
    [Fact]
    public async Task Handle_WhenUserDoesNotExist_CreatesUser()
    {
        await using var sp = BuildServiceProvider();
        await using var scope = sp.CreateAsyncScope();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var userRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();

        await publisher.Publish(new UserAuthenticatedNotification("new-user", "new-user@example.com", "google"));

        var user = await userRepository.GetByIdAsync("new-user");
        user.Should().NotBeNull();
    }

    [Fact]
    public async Task Handle_WhenPublishedTwice_IsIdempotent()
    {
        await using var sp = BuildServiceProvider();
        await using var scope = sp.CreateAsyncScope();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();

        var act = async () =>
        {
            await publisher.Publish(new UserAuthenticatedNotification("repeat-user", "repeat-user@example.com", "google"));
            await publisher.Publish(new UserAuthenticatedNotification("repeat-user", "repeat-user@example.com", "google"));
        };

        await act.Should().NotThrowAsync();
    }

    private static ServiceProvider BuildServiceProvider() =>
        new ServiceCollection()
            .AddLogging()
            .AddDbContext<MortgageDbContext>(o => o.UseInMemoryDatabase($"notifications-{Guid.NewGuid():N}"))
            .AddScoped<IUserRepository, UserRepository>()
            .AddMediatR(cfg => cfg.RegisterServicesFromAssemblyContaining<UserAuthenticatedNotificationHandler>())
            .BuildServiceProvider();
}
