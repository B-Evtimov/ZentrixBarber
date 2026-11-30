using System.Collections;

namespace ZentrixBarber.Web.ViewModels.Common
{
    public class PaginatedList<T> : PaginationInfo, IEnumerable<T>
    {
        private readonly IReadOnlyList<T> items;

        public PaginatedList(IReadOnlyList<T> items, int pageIndex, int pageSize, int totalCount)
            : base(pageIndex, pageSize, totalCount)
        {
            this.items = items;
        }

        public IEnumerator<T> GetEnumerator()
        {
            return items.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }
    }
}