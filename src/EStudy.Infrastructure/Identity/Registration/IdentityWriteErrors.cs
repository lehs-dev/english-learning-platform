using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity;

internal static class IdentityWriteErrors
{
    internal static bool IsDuplicateIdentity(IdentityResult result) =>
        result.Errors.Any()
        && result.Errors.All(error =>
            error.Code is "DuplicateEmail" or "DuplicateUserName"
        );

    internal static bool IsDuplicateIdentity(DbUpdateException error) =>
        error.InnerException is SqlException sql
        && sql.Errors.Cast<SqlError>()
            .Any(item =>
                item.Number is 2601 or 2627
                && (
                    item.Message.Contains(
                        "'EmailIndex'",
                        StringComparison.Ordinal
                    )
                    || item.Message.Contains(
                        "'UserNameIndex'",
                        StringComparison.Ordinal
                    )
                )
            );
}
