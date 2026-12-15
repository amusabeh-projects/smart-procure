namespace SmartProcure.Shared.Models
{
    public class PagedList<T>
    {
        public int TotalCount { get; set; }
        public IList<T> PagedResult { get; set; }

        public PagedList()
        {
            PagedResult = new List<T>();
        }
    }
}
