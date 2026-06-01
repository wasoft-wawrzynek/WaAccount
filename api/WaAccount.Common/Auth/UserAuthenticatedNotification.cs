using MediatR;

namespace WaAccount.Common.Auth;

public record UserAuthenticatedNotification(string UserId, string UserName, string IdentityProvider) : INotification;
