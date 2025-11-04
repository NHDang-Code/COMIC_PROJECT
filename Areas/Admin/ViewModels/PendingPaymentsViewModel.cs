using K21CNT2_NguyenHaiDang_2110900067_DATN.Models;

namespace K21CNT2_NguyenHaiDang_2110900067_DATN.Areas.Admin.ViewModels
{
    public class PendingPaymentsViewModel
    {
        public List<MomoPayModel> MomoPays { get; set; }
        public Paginate Paginate { get; set; }
        public string SearchTerm { get; set; }
    }
}
