using K21CNT2_NguyenHaiDang_2110900067_DATN.Models;

namespace K21CNT2_NguyenHaiDang_2110900067_DATN.ViewModels
{
    public class LastReadViewModel
    {
        public ComicModel Comic { get; set; }
        public ChapterModel? LatestChapter { get; set; }

        public int ScrollY { get; set; }
    }
}
