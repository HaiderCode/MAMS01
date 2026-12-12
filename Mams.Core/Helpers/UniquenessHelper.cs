// UniquenessHelper.cs

using Microsoft.EntityFrameworkCore;

using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;

namespace Mams.Core.Helpers;

/// <summary>
/// Ensures that no existing entity of type T matches the given uniqueness predicate.
/// Throws ValidationException with the provided message if a duplicate is found.
/// </summary>
public static class UniquenessHelper
{
    public static async Task EnsureUniqueAsync<T>(
        DbSet<T> dbSet,
        Expression<Func<T, bool>> uniquenessPredicate,
        string errorMessage,
        CancellationToken cancellationToken = default) where T : class
    {
        var exists = await dbSet.AsNoTracking().AnyAsync(uniquenessPredicate, cancellationToken);
        if (exists)
        {
            // Throw raw ValidationException with the provided message
            throw new ValidationException(errorMessage);
        }
    }
}
