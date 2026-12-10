using MediatR;
using WaAccount.Common.Auth;
using WaAccount.Investments.Database.Repositories;

namespace WaAccount.Investments.Notifications;

public class UserAuthenticatedNotificationHandler(IUserRepository userRepository) : INotificationHandler<UserAuthenticatedNotification>
{
    public async Task Handle(UserAuthenticatedNotification notification, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(notification.UserId, cancellationToken);
        if (user is null)
        {
            await userRepository.AddAsync(notification.UserId, notification.UserName, notification.IdentityProvider, cancellationToken);
        }
    }
}
