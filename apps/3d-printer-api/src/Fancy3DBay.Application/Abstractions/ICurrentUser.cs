namespace Fancy3DBay.Application.Abstractions;

/// <summary>Identity of the caller, resolved from the validated access token.</summary>
public interface ICurrentUser
{
    /// <summary>Stable subject identifier issued by the identity provider.</summary>
    string ExternalId { get; }

    string Email { get; }

    string DisplayName { get; }

    bool IsOperator { get; }
}

public static class CurrentUserExtensions
{
    public static void RequireOperator(this ICurrentUser user)
    {
        if (!user.IsOperator)
        {
            throw new ForbiddenException("This action is restricted to operators.");
        }
    }
}
