using K21CNT2_NguyenHaiDang_2110900067_DATN.Data;
using K21CNT2_NguyenHaiDang_2110900067_DATN.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace K21CNT2_NguyenHaiDang_2110900067_DATN.Controllers
{
    public class AdvancedSearchController : Controller
    {
        private readonly K21CNT2_NguyenHaiDang_2110900067_DATNContext _context;

        public AdvancedSearchController(K21CNT2_NguyenHaiDang_2110900067_DATNContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? keyword, int[] genres, int? nationId, string? status, string? sortCreated)
        {
            var query = _context.Comics
                .Include(c => c.ComicGenres).ThenInclude(g => g.Genre)
                .Include(c => c.Nation)
                .Include(c => c.Chapters)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(keyword))
                query = query.Where(c => c.ComicName.Contains(keyword) || c.ComicAuthor.Contains(keyword));

            if (genres != null && genres.Length > 0)
                query = query.Where(c => c.ComicGenres.Any(g => genres.Contains(g.GenreId)));

            if (nationId.HasValue)
                query = query.Where(c => c.NationId == nationId);

            if (!string.IsNullOrWhiteSpace(status))
                query = query.Where(c => c.Status == status);

            if (sortCreated == "newest")
            {
                query = query.OrderByDescending(c => c.CreatedDate);
            }
            else if (sortCreated == "oldest")
            {
                query = query.OrderBy(c => c.CreatedDate);
            }
            else
            {
                query = query.OrderByDescending(c => c.CreatedDate);
            }

            var comicsWithChapter = await query
                .Select(c => new ComicChapterViewModel
                {
                    Comic = c,
                    LatestChapter = c.Chapters
                        .OrderByDescending(ch => ch.CreatedAt)
                        .FirstOrDefault()
                })
                .ToListAsync();

            var viewModel = new ComicSearchViewModel
            {
                Keyword = keyword,
                Genres = genres,
                NationId = nationId,
                Status = status,
                SortCreated = sortCreated,
                ComicsWithChapters = comicsWithChapter,
                AvailableGenres = await _context.Genres.ToListAsync(),
                AvailableNations = await _context.Nations.ToListAsync()
            };

            return View(viewModel);
        }

    }
}
