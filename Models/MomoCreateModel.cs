using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace K21CNT2_NguyenHaiDang_2110900067_DATN.Models
{
    public class MomoCreateModel
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int UserId { get; set; }
        public virtual UserModel User { get; set; }

        [Required]
        public string OrderId { get; set; }

        [Required]
        public string RequestId { get; set; }

        public string? TransId { get; set; }

        public string? PayType { get; set; }

        [Required]
        public decimal Amount { get; set; }

        public string Message { get; set; }

        public bool IsSuccess { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
