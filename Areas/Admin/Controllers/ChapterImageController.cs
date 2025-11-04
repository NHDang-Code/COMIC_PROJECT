using K21CNT2_NguyenHaiDang_2110900067_DATN.Data;
using K21CNT2_NguyenHaiDang_2110900067_DATN.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace K21CNT2_NguyenHaiDang_2110900067_DATN.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(AuthenticationSchemes = "AdminScheme", Roles = "Admin, Translator")]
    public class ChapterImageController : Controller
    {
        private readonly IWebHostEnvironment _webHostEnvironment;

        private readonly K21CNT2_NguyenHaiDang_2110900067_DATNContext _context;

        public ChapterImageController(K21CNT2_NguyenHaiDang_2110900067_DATNContext context, IWebHostEnvironment webHostEnvironment)
        {
            _context = context;
            _webHostEnvironment = webHostEnvironment;
        }

        public async Task<IActionResult> Index()
        {
            var images = await _context.ChapterImages.Include(c => c.Chapter).ToListAsync();
            return View(images);
        }

        [HttpGet]
        public IActionResult Create(int? chapterId)
        {
            var chapters = _context.Chapters.ToList();
            ViewBag.Chapters = chapters;
            // Nếu có chapterId, lấy thông tin chapter
            if (chapterId.HasValue)
            {
                var chapter = _context.Chapters.Find(chapterId.Value);
                if (chapter != null)
                {
                    ViewBag.ChapterId = chapter.ChapterId;
                }
            }
            return View();
        }

        // POST: Thêm ảnh cho một chương truyện
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ChapterImageModel model, int chapterId)
        {
            // Kiểm tra dữ liệu đầu vào hợp lệ theo [DataAnnotations]
            if (ModelState.IsValid)
            {
                var imageUrls = new List<string>();

                // Nếu có ảnh được tải lên
                if (model.UploadedImages != null && model.UploadedImages.Count > 0)
                {
                    // Đường dẫn thư mục nơi lưu ảnh (bạn có thể config thành biến)
                    string uploadPath = Path.Combine("D:", "ASP", "Image_Project", "Chapter_Image");

                    // Nếu thư mục chưa tồn tại → tạo mới
                    if (!Directory.Exists(uploadPath))
                    {
                        Directory.CreateDirectory(uploadPath);
                    }

                    // Duyệt qua từng ảnh
                    foreach (var image in model.UploadedImages)
                    {
                        // Tạo tên file duy nhất bằng Guid + phần mở rộng ảnh
                        string fileName = Guid.NewGuid().ToString() + Path.GetExtension(image.FileName);

                        // Tạo đường dẫn đầy đủ nơi lưu file
                        string filePath = Path.Combine(uploadPath, fileName);

                        // Ghi file ảnh vào server
                        using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            await image.CopyToAsync(stream); // Ghi file bất đồng bộ
                        }

                        // Thêm đường dẫn ảnh để lưu vào CSDL (client dùng)
                        imageUrls.Add("/media/chapter_image/" + fileName);
                    }

                    // Chuyển danh sách đường dẫn ảnh sang chuỗi JSON để lưu CSDL
                    model.ImageUrls = JsonSerializer.Serialize(imageUrls);
                }

                // Nếu không có ảnh nào được upload thành công
                if (string.IsNullOrEmpty(model.ImageUrls))
                {
                    TempData["error"] = "Không có ảnh nào được tải lên.";
                    ViewBag.ChapterId = chapterId;
                    return View(model); // Trả lại view để nhập lại
                }

                // Gán chapterId cho ảnh trước khi lưu
                model.ChapterId = chapterId;

                // Lưu bản ghi ảnh chương vào CSDL
                _context.ChapterImages.Add(model);
                await _context.SaveChangesAsync();

                // Thông báo thành công và chuyển hướng về trang chi tiết chương
                TempData["success"] = "Thêm ảnh thành công!";
                return RedirectToAction("Details", "Chapter", new { id = chapterId });
            }

            // Nếu dữ liệu không hợp lệ → hiển thị lại view để người dùng sửa
            ViewBag.ChapterId = chapterId;
            return View(model);
        }



        //------------------------------------------Sửa Ảnh-------------------------------
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var image = await _context.ChapterImages.FindAsync(id);
            if (image == null) return NotFound();
            // Giải mã danh sách ảnh từ JSON
            ViewBag.ImageUrls = !string.IsNullOrEmpty(image.ImageUrls)
                ? JsonSerializer.Deserialize<List<string>>(image.ImageUrls)
                : new List<string>();
            return View(image);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, List<IFormFile> newImages)
        {
            var image = await _context.ChapterImages.FindAsync(id);
            if (image == null) return NotFound();
            // Lấy danh sách ảnh hiện tại từ JSON
            var imageUrls = JsonSerializer.Deserialize<List<string>>(image.ImageUrls) ?? new List<string>();
            // Xử lý ảnh mới nếu có tải lên
            if (newImages != null && newImages.Count > 0)
            {
                string uploadPath = Path.Combine("D:", "ASP", "Image_Project", "Chapter_Image");
                // Kiểm tra thư mục lưu ảnh có tồn tại không
                if (!Directory.Exists(uploadPath))
                {
                    Directory.CreateDirectory(uploadPath);
                }
                foreach (var file in newImages)
                {
                    string fileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);
                    string filePath = Path.Combine(uploadPath, fileName);
                    // Lưu ảnh vào thư mục
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await file.CopyToAsync(stream);
                    }
                    // Thêm đường dẫn mới vào danh sách JSON
                    imageUrls.Add("/media/chapter_image/" + fileName);
                }
            }
            // Cập nhật JSON trong DB
            image.ImageUrls = JsonSerializer.Serialize(imageUrls);
            await _context.SaveChangesAsync();
            TempData["success"] = "Cập nhật ảnh thành công!";
            return RedirectToAction("Edit", new { id });
        }

        //-----------------------------------------Xóa tất cả ảnh--------------------------
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            // Tìm ảnh chương theo id
            var image = await _context.ChapterImages.FindAsync(id);
            if (image == null)
            {
                TempData["error"] = "Không tìm thấy dữ liệu!";
                return RedirectToAction("Index");
            }

            // Nếu ImageUrls rỗng thì gán là mảng trống để xử lý an toàn
            if (string.IsNullOrEmpty(image.ImageUrls))
            {
                image.ImageUrls = "[]";
            }

            // Chuyển JSON thành danh sách đường dẫn ảnh
            var imageUrls = JsonSerializer.Deserialize<List<string>>(image.ImageUrls) ?? new List<string>();

            // Đường dẫn thư mục chứa ảnh
            string uploadPath = Path.Combine("D:", "ASP", "Image_Project", "Chapter_Image");

            // Xóa từng file trên ổ đĩa nếu tồn tại
            foreach (var imageUrl in imageUrls)
            {
                string filePath = Path.Combine(uploadPath, Path.GetFileName(imageUrl));
                if (System.IO.File.Exists(filePath))
                {
                    System.IO.File.Delete(filePath);
                }
            }

            // Lưu lại id chương để redirect sau khi xóa
            int chapterId = image.ChapterId;

            // Xóa bản ghi ảnh chương khỏi CSDL
            _context.ChapterImages.Remove(image);
            await _context.SaveChangesAsync();

            TempData["success"] = "Xóa tất cả ảnh và dữ liệu thành công!";
            return RedirectToAction("Details", "Chapter", new { id = chapterId });
        }


        /*---------------------------Xóa từng ảnh---------------------------------*/
        [HttpPost]
        public async Task<IActionResult> DeleteImage(int id, string imageUrl)
        {
            // Tìm ảnh chương theo id
            var image = await _context.ChapterImages.FindAsync(id);
            if (image == null)
            {
                return Json(new { success = false, message = "Không tìm thấy ảnh!" });
            }

            // Giải mã JSON ImageUrls thành danh sách
            var imageUrls = JsonSerializer.Deserialize<List<string>>(image.ImageUrls) ?? new List<string>();

            // Nếu danh sách có chứa ảnh cần xóa
            if (imageUrls.Contains(imageUrl))
            {
                // Xóa khỏi danh sách
                imageUrls.Remove(imageUrl);
                image.ImageUrls = JsonSerializer.Serialize(imageUrls);

                // Xóa file trên ổ đĩa
                string uploadPath = Path.Combine("D:", "ASP", "Image_Project", "Chapter_Image");
                string imagePath = Path.Combine(uploadPath, Path.GetFileName(imageUrl));
                if (System.IO.File.Exists(imagePath))
                {
                    System.IO.File.Delete(imagePath);
                }

                // Cập nhật lại CSDL
                _context.Update(image);
                await _context.SaveChangesAsync();

                TempData["success"] = "Xóa ảnh thành công!";
                return Json(new { success = true, message = "Xóa ảnh thành công!" });
            }

            return Json(new { success = false, message = "Ảnh không tồn tại trong danh sách!" });
        }


        //----------------------------------- Cập nhật ảnh đơn----------------------
        [HttpPost]
        public async Task<IActionResult> UpdateImage(int id, string oldImageUrl, IFormFile newImage)
        {
            // Tìm ảnh chương
            var image = await _context.ChapterImages.FindAsync(id);
            if (image == null) return NotFound();

            // Lấy danh sách đường dẫn ảnh từ JSON
            var imageUrls = JsonSerializer.Deserialize<List<string>>(image.ImageUrls) ?? new List<string>();

            // Kiểm tra ảnh cũ có tồn tại trong danh sách không
            if (!imageUrls.Contains(oldImageUrl))
            {
                return Json(new { success = false, message = "Ảnh cũ không tồn tại!" });
            }

            // Nếu có ảnh mới hợp lệ
            if (newImage != null && newImage.Length > 0)
            {
                string uploadPath = Path.Combine("D:", "ASP", "Image_Project", "Chapter_Image");

                // Tạo tên file mới duy nhất
                string newFileName = Guid.NewGuid().ToString() + Path.GetExtension(newImage.FileName);
                string newFilePath = Path.Combine(uploadPath, newFileName);

                // Ghi ảnh mới vào server
                using (var stream = new FileStream(newFilePath, FileMode.Create))
                {
                    await newImage.CopyToAsync(stream);
                }

                // Xóa ảnh cũ trên server
                string oldFilePath = Path.Combine(uploadPath, Path.GetFileName(oldImageUrl));
                if (System.IO.File.Exists(oldFilePath))
                {
                    System.IO.File.Delete(oldFilePath);
                }

                // Cập nhật ảnh mới trong danh sách
                int index = imageUrls.IndexOf(oldImageUrl);
                if (index != -1)
                {
                    imageUrls[index] = "/media/chapter_image/" + newFileName;
                }

                // Cập nhật vào DB
                image.ImageUrls = JsonSerializer.Serialize(imageUrls);
                _context.Update(image);
                await _context.SaveChangesAsync();

                TempData["success"] = "Cập nhật ảnh thành công!";
                return Json(new
                {
                    success = true,
                    newUrl = "/media/chapter_image/" + newFileName,
                    message = "Cập nhật ảnh thành công!"
                });
            }

            return Json(new { success = false, message = "Ảnh mới không hợp lệ!" });
        }


        [HttpPost]
        public async Task<IActionResult> DeleteMultipleImages([FromBody] DeleteImagesRequest request)
        {
            // Kiểm tra request hợp lệ
            if (request.ImageIds == null || request.ImageUrls == null || request.ImageIds.Count == 0)
            {
                Console.WriteLine("Lỗi: Không có ảnh nào được chọn!");
                return Json(new { success = false, message = "Không có ảnh nào được chọn!" });
            }

            bool deletedAny = false;

            // Duyệt qua từng ảnh theo ID
            foreach (var id in request.ImageIds)
            {
                var image = await _context.ChapterImages.FindAsync(id);
                if (image == null) continue;

                var imageUrls = JsonSerializer.Deserialize<List<string>>(image.ImageUrls) ?? new List<string>();

                // Duyệt qua danh sách URL ảnh cần xóa
                foreach (var imageUrl in request.ImageUrls)
                {
                    if (imageUrls.Contains(imageUrl))
                    {
                        imageUrls.Remove(imageUrl);

                        // Xóa ảnh trên server
                        string uploadPath = Path.Combine("D:", "ASP", "Image_Project", "Chapter_Image");
                        string imagePath = Path.Combine(uploadPath, Path.GetFileName(imageUrl));
                        if (System.IO.File.Exists(imagePath))
                        {
                            System.IO.File.Delete(imagePath);
                        }

                        deletedAny = true;
                    }
                }

                // Cập nhật danh sách ảnh đã xóa vào DB
                image.ImageUrls = JsonSerializer.Serialize(imageUrls);
                _context.Update(image);
            }

            // Nếu có ảnh bị xóa thì lưu thay đổi
            if (deletedAny)
            {
                await _context.SaveChangesAsync();
                var response = new { success = true, message = "Xóa ảnh thành công!" };
                Console.WriteLine("Phản hồi từ API: " + JsonSerializer.Serialize(response));
                return Json(response);
            }

            // Nếu không xóa được ảnh nào
            var failResponse = new { success = false, message = "Không tìm thấy ảnh để xóa!" };
            Console.WriteLine("Phản hồi từ API: " + JsonSerializer.Serialize(failResponse));
            return Json(failResponse);
        }


        public class DeleteImagesRequest
        {
            public List<int> ImageIds { get; set; }
            public List<string> ImageUrls { get; set; }
        }
    }
}
