using MediatR;

namespace WaAccount.Common.Auth;

public record UserAuthenticatedNotification(string UserId, string UserEmail, string IdentityProvider) : INotification;
