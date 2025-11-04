namespace K21CNT2_NguyenHaiDang_2110900067_DATN.Models
{
    public class Paginate
    {
        public int TotalItems { get; private set; }
        public int PageSize { get; private set; }
        public int CurrentPage { get; private set; }

        public int TotalPages { get; private set; }
        public int StartPage { get; private set; }
        public int EndPage { get; private set; }

        public Paginate() { }

        public Paginate(int totalItems, int page, int pageSize = 10)
        {
            int totalPages = (int)Math.Ceiling((decimal)totalItems / pageSize);
            int currentPage = page;

            int startPage = currentPage - 5;
            int endPage = currentPage + 4;

            if (startPage <= 0)
            {
                endPage = endPage - (startPage - 1);
                startPage = 1;
            }

            if (endPage > totalPages)
            {
                endPage = totalPages;
                if (endPage > 10)
                {
                    startPage = endPage - 9;
                }
            }

            TotalItems = totalItems;
            CurrentPage = currentPage;
            PageSize = pageSize;
            TotalPages = totalPages;
            StartPage = startPage;
            EndPage = endPage;
        }

        
        public List<object> PagesToDisplay => GetPagesToDisplay();

  
        private List<object> GetPagesToDisplay()
        {
            var pages = new List<object>();

            if (TotalPages <= 7)
            {
                for (int i = 1; i <= TotalPages; i++)
                    pages.Add(i);
            }
            else
            {
                pages.Add(1);

                if (CurrentPage > 4)
                    pages.Add("...");

                int start = Math.Max(2, CurrentPage - 1);
                int end = Math.Min(TotalPages - 1, CurrentPage + 1);

                for (int i = start; i <= end; i++)
                    pages.Add(i);

                if (CurrentPage < TotalPages - 3)
                    pages.Add("...");

                pages.Add(TotalPages);
            }

            return pages;
        }
    }
}
