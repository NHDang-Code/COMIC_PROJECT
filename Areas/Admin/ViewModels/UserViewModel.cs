using K21CNT2_NguyenHaiDang_2110900067_DATN.Models;

namespace K21CNT2_NguyenHaiDang_2110900067_DATN.Areas.Admin.ViewModels
{
    public class UserViewModel
    {
        public List<UserModel> Users { get; set; }
        public Paginate Pagination { get; set; } = new();
        public string SearchQuery { get; set; }
    }
}
