using K21CNT2_NguyenHaiDang_2110900067_DATN.Areas.Admin.ViewModels;
using K21CNT2_NguyenHaiDang_2110900067_DATN.Data;
using K21CNT2_NguyenHaiDang_2110900067_DATN.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Security.Claims;
using System.Text;

namespace K21CNT2_NguyenHaiDang_2110900067_DATN.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(AuthenticationSchemes = "AdminScheme", Roles = "Admin, Translator")]
    public class ProfileController : Controller
    {
        private readonly K21CNT2_NguyenHaiDang_2110900067_DATNContext _context;

        public ProfileController(K21CNT2_NguyenHaiDang_2110900067_DATNContext context)
        {
            _context = context;

        }
        public async Task<IActionResult> Index(int page = 1, string search = "")
        {
            const int PageSize = 8;
            var email = User.FindFirstValue(ClaimTypes.Email);

            if (string.IsNullOrEmpty(email))
            {
                TempData["error"] = "Không tìm thấy thông tin người dùng.";
                return RedirectToAction("Login", "Account", new { area = "Admin" });
            }

            var user = await _context.Users
                .Include(u => u.Role)
                .Include(u => u.LevelType)
                .Include(u => u.CurrentFrame)
                .Include(u => u.UserFrames)
                    .ThenInclude(uf => uf.Frame)
                .Include(u => u.Members)
                    .ThenInclude(m => m.TranslationTeam)
                .FirstOrDefaultAsync(u => u.UserEmail == email);

            if (user == null)
            {
                return NotFound();
            }

            var userTeamIds = user.Members
                .Where(m => m.TranslationTeam != null)
                .Select(m => m.TranslationTeam.TeamId)
                .ToList();

            var allComics = _context.Comics
                .Include(c => c.TranslationTeam)
                .Include(c => c.Nation)
                .Where(c => c.TeamId != null && userTeamIds.Contains(c.TeamId.Value));

            if (!string.IsNullOrEmpty(search))
            {
                allComics = allComics.Where(c => c.ComicName.Contains(search));
            }

            ViewBag.Search = search;
            ViewBag.Suggestions = await _context.Comics
                .Where(c => c.TeamId != null && userTeamIds.Contains(c.TeamId.Value))
                .OrderByDescending(c => c.CreatedDate)
                .Select(c => c.ComicName)
                .Distinct()
                .Take(5)
                .ToListAsync();

            int totalComics = await allComics.CountAsync();
            var paginate = new Paginate(totalComics, page, PageSize);

            var pagedComics = await allComics
                .OrderByDescending(c => c.CreatedDate)
                .Skip((page - 1) * PageSize)
                .Take(PageSize)
                .ToListAsync();

            ViewBag.TeamComics = pagedComics;
            ViewBag.Paginate = paginate;
            ViewBag.TeamId = user.Members.FirstOrDefault(m => m.TranslationTeam != null)?.TranslationTeam.TeamId;

            return View(user);
        }

        
        [HttpGet]
        public async Task<IActionResult> SuggestComic(string term)
        {
            var email = User.FindFirstValue(ClaimTypes.Email);
            var user = await _context.Users
                .Include(u => u.Members)
                    .ThenInclude(m => m.TranslationTeam)
                        .ThenInclude(t => t.Comics)
                .FirstOrDefaultAsync(u => u.UserEmail == email);

            if (user == null) return Json(new { success = false });

            var suggestions = user.Members
                .Where(m => m.TranslationTeam != null)
                .SelectMany(m => m.TranslationTeam.Comics)
                .Where(c => c.ComicName.Contains(term))
                .Select(c => c.ComicName)
                .Distinct()
                .Take(10)
                .ToList();

            return Json(new { success = true, data = suggestions });
        }

        [HttpGet]
        public async Task<IActionResult> Details(int? id, string searchTerm, int page = 1)
        {
            if (id == null)
            {
                return NotFound();
            }

            var comic = await _context.Comics
                .FirstOrDefaultAsync(m => m.ComicId == id);

            if (comic == null)
            {
                return NotFound();
            }

            int pageSize = 5;

            
            var chapterQuery = _context.Chapters
                .Where(c => c.ComicId == id);

            
            if (!string.IsNullOrEmpty(searchTerm))
            {
                chapterQuery = chapterQuery.Where(c => c.ChapterNumber.ToString().Contains(searchTerm));
            }

            
            var totalChapters = await chapterQuery.CountAsync();

        
            var chapters = await chapterQuery
                .OrderBy(c => c.ChapterNumber)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            
            var pagination = new Paginate(totalChapters, page, pageSize);

           
            ViewData["ComicName"] = comic.ComicName;
            ViewData["ComicId"] = comic.ComicId;

           
            var viewModel = new ComicDetailsViewModel
            {
                Comic = comic,
                Chapters = chapters,
                Pagination = pagination,
                ChapterSearchTerm = searchTerm,
            };

            return View(viewModel);
        }



        [HttpGet]
        public async Task<IActionResult> AddComic(int? teamId)
        {
            var genres = await _context.Genres.ToListAsync();

            var comicModel = new ComicModel
            {
                AvailableGenres = genres
            };

            ViewBag.TeamId = teamId;

            if (teamId != null)
            {
                var team = await _context.TranslationTeams
                    .Where(t => t.TeamId == teamId)
                    .Select(t => new { t.TeamId, t.TeamName })
                    .FirstOrDefaultAsync();

                ViewBag.TeamId = team?.TeamId ?? 0;
                ViewBag.TeamName = team?.TeamName ?? "Không xác định";
            }

            ViewBag.NationId = new SelectList(_context.Nations, "NationId", "NationName");

            return View(comicModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddComic(ComicModel comics, int? teamId)
        {
            
            if (ModelState.IsValid)
            {
                var existingComic = await _context.Comics
                    .FirstOrDefaultAsync(p => p.ComicName == comics.ComicName && p.ComicId != comics.ComicId);

                if (existingComic != null)
                {
                    ModelState.AddModelError("ComicName", "Truyện này đã tồn tại.");
                }
            }

            
            if (!ModelState.IsValid)
            {
                
                var genres = await _context.Genres.ToListAsync();
                comics.AvailableGenres = genres;

                ViewBag.NationId = new SelectList(_context.Nations, "NationId", "NationName", comics.NationId);

                if (teamId != null)
                {
                    var team = await _context.TranslationTeams
                        .Where(t => t.TeamId == teamId)
                        .Select(t => new { t.TeamId, t.TeamName })
                        .FirstOrDefaultAsync();

                    ViewBag.TeamId = team?.TeamId;
                    ViewBag.TeamName = team?.TeamName ?? "Không xác định";
                }
                else
                {
                    ViewBag.TeamId = null;
                    ViewBag.TeamName = "Không xác định";
                    ViewBag.TeamMembers = new SelectList(Enumerable.Empty<object>());
                }

                return View(comics);
            }

            comics.TeamId = comics.TeamId ?? teamId;

            // Xử lý ảnh
            var files = HttpContext.Request.Form.Files;
            var comicImageFile = files.FirstOrDefault(f => f.Name == "ComicImage");
            if (comicImageFile != null && comicImageFile.Length > 0)
            {
                var comicImageFileName = Path.GetFileName(comicImageFile.FileName);
                var comicImagePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "media", "comic_image", comicImageFileName);

                if (System.IO.File.Exists(comicImagePath))
                {
                    ModelState.AddModelError("ComicImage", "Hình ảnh truyện đã tồn tại trên hệ thống.");
                    return View(comics);
                }

                using (var stream = new FileStream(comicImagePath, FileMode.Create))
                {
                    await comicImageFile.CopyToAsync(stream);
                    comics.ComicImage = "media/comic_image/" + comicImageFileName;
                }
            }

            comics.Views = 0;
            comics.CreatedDate = DateTime.Now;
            comics.Slug = ComicSlug(comics.ComicName);

            _context.Add(comics);
            await _context.SaveChangesAsync();

            // Lưu thể loại
            if (comics.SelectedGenreIds != null && comics.SelectedGenreIds.Any())
            {
                foreach (var genreId in comics.SelectedGenreIds)
                {
                    var comicGenre = new ComicGenreModel
                    {
                        ComicId = comics.ComicId,
                        GenreId = genreId
                    };

                    _context.ComicGenres.Add(comicGenre);
                }

                await _context.SaveChangesAsync();
            }

            TempData["success"] = "Thêm truyện thành công";

            return RedirectToAction("Index", "Profile", new { id = comics.TeamId });
        }


        private string ComicSlug(string phrase)
        {
            string str = RemoveDiacritics(phrase).ToLower();
            str = System.Text.RegularExpressions.Regex.Replace(str, @"[^a-z0-9\s-]", "");
            str = System.Text.RegularExpressions.Regex.Replace(str, @"\s+", " ").Trim();
            str = str.Replace(" ", "-");
            return str;
        }

        private string RemoveDiacritics(string text)
        {
            text = text.Replace("Đ", "D").Replace("đ", "d");

            var normalized = text.Normalize(NormalizationForm.FormD);
            var chars = normalized.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark);
            return new string(chars.ToArray()).Normalize(NormalizationForm.FormC);
        }

        
        [HttpGet]
        public async Task<IActionResult> EditComic(int id)
        {
            var existingComic = await _context.Comics
                .Include(c => c.ComicGenres)
                .Include(c => c.TranslationTeam)
                .FirstOrDefaultAsync(c => c.ComicId == id);

            if (existingComic == null)
            {
                return NotFound();
            }

            
            ViewBag.AvailableGenres = await _context.Genres.ToListAsync();

            
            ViewBag.SelectedGenreIds = existingComic.ComicGenres.Select(g => g.GenreId).ToList();

            ViewBag.TeamName = existingComic.TranslationTeam?.TeamName;

            ViewBag.NationId = new SelectList(_context.Nations, "NationId", "NationName", existingComic.NationId);

            return View(existingComic);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditComic(int id, [Bind("ComicId,ComicName,ComicImage,ComicAuthor,Slug,ComicDescription,Views,Status,SelectedGenreIds,TeamId,NationId")] ComicModel comics)
        {
            if (id != comics.ComicId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    
                    var existingComic = await _context.Comics
                        .Include(c => c.ComicGenres)
                        .FirstOrDefaultAsync(c => c.ComicId == id);

                    if (existingComic == null)
                    {
                        return NotFound();
                    }

                    
                    var files = HttpContext.Request.Form.Files;
                    var comicImageFile = files.FirstOrDefault(f => f.Name == "ComicImage");

                    if (comicImageFile != null && comicImageFile.Length > 0)
                    {
                        var comicImageFileName = comicImageFile.FileName;
                        var comicImagePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "media", "comic_image", comicImageFileName);

                        
                        if (System.IO.File.Exists(comicImagePath))
                        {
                            ModelState.AddModelError("ComicImage", "Hình ảnh truyện đã tồn tại trên hệ thống.");

                            await PopulateEditViewData(comics);
                            return View(comics);
                        }

                        
                        using (var stream = new FileStream(comicImagePath, FileMode.Create))
                        {
                            await comicImageFile.CopyToAsync(stream);
                            comics.ComicImage = "media/comic_image/" + comicImageFileName;
                        }
                    }

                    else
                    {
                        comics.ComicImage = existingComic.ComicImage;
                    }

                    comics.CreatedDate = existingComic.CreatedDate;
                    comics.TeamId = existingComic.TeamId;
                    comics.Slug = ComicSlug(comics.ComicName);

                    _context.ComicGenres.RemoveRange(existingComic.ComicGenres);
                    if (comics.SelectedGenreIds != null && comics.SelectedGenreIds.Any())
                    {
                        foreach (var genreId in comics.SelectedGenreIds.Distinct())
                        {
                            _context.ComicGenres.Add(new ComicGenreModel
                            {
                                ComicId = comics.ComicId,
                                GenreId = genreId
                            });
                        }
                    }

                    existingComic.Slug = comics.Slug;
                    existingComic.ComicName = comics.ComicName;
                    existingComic.ComicAuthor = comics.ComicAuthor;
                    existingComic.ComicDescription = comics.ComicDescription;
                    existingComic.Views = comics.Views;
                    existingComic.Status = comics.Status;
                    existingComic.ComicImage = comics.ComicImage;
                    existingComic.NationId = comics.NationId;

                    _context.Update(existingComic);
                    await _context.SaveChangesAsync();

                    TempData["success"] = "Cập nhật truyện thành công";
                    return RedirectToAction("Index", "Profile", new { id = comics.TeamId });
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ComicExists(comics.ComicId))
                        return NotFound();
                    else
                        throw;
                }
            }

            await PopulateEditViewData(comics);
            return View(comics);
        }

        private async Task PopulateEditViewData(ComicModel comics)
        {
            ViewBag.AvailableGenres = await _context.Genres.ToListAsync(); 
            ViewBag.SelectedGenreIds = comics.SelectedGenreIds ?? new List<int>();
            ViewBag.TeamName = await _context.TranslationTeams
                                    .Where(t => t.TeamId == comics.TeamId)
                                    .Select(t => t.TeamName)
                                    .FirstOrDefaultAsync();
            ViewBag.NationId = new SelectList(
                                await _context.Nations.ToListAsync(),
                                "NationId",
                                "NationName",
                                comics.NationId
                            );
        }
        private bool ComicExists(int id)
        {
            return _context.Comics.Any(e => e.ComicId == id);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }
            var story = await _context.Comics
                .FirstOrDefaultAsync(m => m.ComicId == id);
            if (story == null)
            {
                return NotFound();
            }

            return View(story);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var comic = await _context.Comics.FindAsync(id);
            if (comic != null)
            {
                // Xóa ComicImage nếu có
                if (!string.IsNullOrEmpty(comic.ComicImage))
                {
                    var comicImagePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "media", "comic_image", Path.GetFileName(comic.ComicImage));

                    if (System.IO.File.Exists(comicImagePath))
                    {
                        System.IO.File.Delete(comicImagePath); // Xóa ComicImage khỏi thư mục
                    }
                }

                // Xóa truyện trong cơ sở dữ liệu
                _context.Comics.Remove(comic);
                await _context.SaveChangesAsync();

                TempData["success"] = "Xóa truyện thành công";
            }
            else
            {
                TempData["error"] = "Không tìm thấy truyện để xóa";
            }

            return RedirectToAction(nameof(Index));
        }

    }
}
