namespace EStudy.Application.Identity.Accounts;

public sealed class DuplicateAccountIdentityException(
    Exception? innerException = null
) : Exception("An account with this identity already exists.", innerException);
