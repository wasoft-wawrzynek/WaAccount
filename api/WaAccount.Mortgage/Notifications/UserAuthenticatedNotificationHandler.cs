using MediatR;
using WaAccount.Common.Auth;
using WaAccount.Mortgage.Database.Repositories;

namespace WaAccount.Mortgage.Notifications;

public class UserAuthenticatedNotificationHandler(IUserRepository userRepository) : INotificationHandler<UserAuthenticatedNotification>
{
    public async Task Handle(UserAuthenticatedNotification notification, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(notification.UserId, cancellationToken);
        if (user == null)
        {
            await userRepository.AddAsync(notification.UserId, notification.UserEmail, notification.IdentityProvider, cancellationToken);
        }
    }
}
