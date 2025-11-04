using System.ComponentModel.DataAnnotations;

namespace K21CNT2_NguyenHaiDang_2110900067_DATN.Models
{
    public class MomoPayModel
    {

        [Key]
        public int MomoId { get; set; }

        public int UserId { get; set; }

        public decimal AmountMomo { get; set; }

        public string TransferContent { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime ApprovedAt { get; set; }

        public bool IsApproved { get; set; }

        public UserModel? User { get; set; }
    }
}
