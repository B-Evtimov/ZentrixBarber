using Microsoft.EntityFrameworkCore;
using ZentrixBarber.Web.ViewModels.Common;

namespace ZentrixBarber.Services.Extensions
{
    public static class QueryableExtensions
    {
        public static async Task<PaginatedList<T>> ToPaginatedListAsync<T>(this IQueryable<T> query, int pageIndex, int pageSize)
        {
            int totalCount = await query.CountAsync();
            int totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));

            pageIndex = Math.Clamp(pageIndex, 1, totalPages);

            List<T> items = await query
                .Skip((pageIndex - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new PaginatedList<T>(items, pageIndex, pageSize, totalCount);
        }
    }
}