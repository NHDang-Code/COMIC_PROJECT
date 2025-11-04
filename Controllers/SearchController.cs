using K21CNT2_NguyenHaiDang_2110900067_DATN.Data;
using K21CNT2_NguyenHaiDang_2110900067_DATN.Models;
using K21CNT2_NguyenHaiDang_2110900067_DATN.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace K21CNT2_NguyenHaiDang_2110900067_DATN.Controllers
{
    public class SearchController : Controller
    {
        private readonly K21CNT2_NguyenHaiDang_2110900067_DATNContext _context;

        public SearchController(K21CNT2_NguyenHaiDang_2110900067_DATNContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string query)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                return View(new List<ComicChapterViewModel>());
            }

            var results = await _context.Comics
                .Where(c => c.ComicName.Contains(query))
                .OrderByDescending(c => c.CreatedDate)
                .Select(c => new ComicChapterViewModel
                {
                    Comic = new ComicModel
                    {
                        ComicId = c.ComicId,
                        ComicImage = c.ComicImage,
                        ComicName = c.ComicName,
                        Slug = c.Slug,
                        CreatedDate = c.CreatedDate
                    },
                    LatestChapter = c.Chapters
                        .OrderByDescending(ch => ch.CreatedAt)
                        .Select(ch => new ChapterModel
                        {
                            ChapterId = ch.ChapterId,
                            ChapterNumber = ch.ChapterNumber,
                            CreatedAt = ch.CreatedAt
                        })
                        .FirstOrDefault()
                })
                .ToListAsync();

            ViewBag.Query = query;
            return View(results);
        }




        [HttpGet]
        public async Task<IActionResult> SearchAjax(string query)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                return Json(new { success = false });
            }

            var results = await _context.Comics
                .Where(c => c.ComicName.Contains(query))
                .Select(c => new
                {
                    c.ComicId,
                    c.ComicName,
                    c.ComicImage,
                    LatestChapter = c.Chapters
                        .OrderByDescending(ch => ch.CreatedAt)
                        .Select(ch => new
                        {
                            ch.ChapterId,
                            ch.ChapterNumber
                        })
                        .FirstOrDefault()
                })
                .Take(10)
                .ToListAsync();

            return Json(new { success = true, data = results });
        }





    }
}
