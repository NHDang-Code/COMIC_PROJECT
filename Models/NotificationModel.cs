using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace K21CNT2_NguyenHaiDang_2110900067_DATN.Models
{
    public class NotificationModel
    {
        [Key]
        public int NotificationId { get; set; }

        [Required]
        public int UserId { get; set; }

        [StringLength(255)]
        public string? Title { get; set; }

        [StringLength(1000)]
        public string? Content { get; set; }

        public bool IsRead { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [StringLength(500)]
        public string? Link { get; set; }

        [StringLength(50)]
        public string? Type { get; set; }


        public int? CommentId { get; set; }

        [ForeignKey("CommentId")]
        public virtual CommentModel? Comment { get; set; }

        public int? MomoId { get; set; }

        [ForeignKey("MomoId")]
        public virtual MomoPayModel? MomoPay { get; set; }

        [ForeignKey("UserId")]
        public virtual UserModel? User { get; set; }
    }
}
