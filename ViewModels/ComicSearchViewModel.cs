using K21CNT2_NguyenHaiDang_2110900067_DATN.Models;

namespace K21CNT2_NguyenHaiDang_2110900067_DATN.ViewModels
{
    public class ComicSearchViewModel
    {
        public string? Keyword { get; set; }
        public int[] Genres { get; set; } = [];
        public int? NationId { get; set; }
        public string? Status { get; set; }

        public string SortCreated { get; set; }

        public List<GenreModel> AvailableGenres { get; set; } = [];
        public List<NationModel> AvailableNations { get; set; } = [];

        public List<ComicChapterViewModel> ComicsWithChapters { get; set; } = [];
    }

}
