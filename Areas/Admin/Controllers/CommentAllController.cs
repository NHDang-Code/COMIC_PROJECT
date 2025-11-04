using K21CNT2_NguyenHaiDang_2110900067_DATN.Areas.Admin.ViewModels;
using K21CNT2_NguyenHaiDang_2110900067_DATN.Data;
using K21CNT2_NguyenHaiDang_2110900067_DATN.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace K21CNT2_NguyenHaiDang_2110900067_DATN.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(AuthenticationSchemes = "AdminScheme", Roles = "Admin")]
    public class CommentAllController : Controller
    {
        private K21CNT2_NguyenHaiDang_2110900067_DATNContext _context;
        public CommentAllController(K21CNT2_NguyenHaiDang_2110900067_DATNContext context)
        {
            _context = context;
        }


        public async Task<IActionResult> Index(string search, int page = 1, int pageSize = 5)
        {
            try
            {

                var query = _context.Comments
                    .Include(c => c.User)
                    .Include(c => c.Comic)
                    .Include(c => c.RepliedToUser)
                    .AsQueryable();


                if (!string.IsNullOrEmpty(search))
                {
                    query = query.Where(c => c.Content.Contains(search));
                }


                int totalItems = await query.CountAsync();

                var paginate = new Paginate(totalItems, page, pageSize);


                var comments = await query
                    .OrderByDescending(c => c.CreateAt)
                    .Skip((paginate.CurrentPage - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                var viewModel = new CommentViewModel
                {
                    Comments = comments,
                    Pagination = paginate,
                    SearchTerm = search ?? ""
                };

                return View(viewModel);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Lỗi: {ex.Message}");
                return Content($"Có lỗi xảy ra: {ex.Message}");
            }
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var comment = await _context.Comments
                    .Include(c => c.Replies)
                    .FirstOrDefaultAsync(c => c.CommentId == id);

                if (comment == null)
                {
                    return NotFound("Bình luận không tồn tại.");
                }

              
                _context.Comments.RemoveRange(comment.Replies);

                
                _context.Comments.Remove(comment);

                await _context.SaveChangesAsync();

                TempData["success"] = "Xóa bình luận thành công!";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                TempData["error"] = $"Lỗi khi xóa bình luận: {ex.Message}";
                return RedirectToAction("Index");
            }
        }
    }
}
