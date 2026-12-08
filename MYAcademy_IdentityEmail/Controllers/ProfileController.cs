using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MYAcademy_IdentityEmail.Entities;
using MYAcademy_IdentityEmail.Models;

namespace MYAcademy_IdentityEmail.Controllers
{
    [Authorize]
    public class ProfileController : Controller
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly SignInManager<AppUser> _signInManager;
        private readonly IWebHostEnvironment _environment;

        public ProfileController(
            UserManager<AppUser> userManager,
            SignInManager<AppUser> signInManager,
            IWebHostEnvironment environment)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _environment = environment;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            var model = new ProfileEditViewModel
            {
                Name = user.Name,
                Surname = user.Surname,
                UserName = user.UserName,
                Email = user.Email,
                PhoneNumber = user.PhoneNumber,
                ImageUrl = user.ImageUrl
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile(
            string name,
            string surname,
            string userName,
            string? phoneNumber,
            IFormFile? profileImage)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            if (!ModelState.IsValid ||
                string.IsNullOrWhiteSpace(name) ||
                string.IsNullOrWhiteSpace(surname) ||
                string.IsNullOrWhiteSpace(userName))
            {
                TempData["Error"] =
                    "Zorunlu alanları boş bırakamazsınız.";

                return RedirectToAction(nameof(Index));
            }

            userName = userName.Trim();

            var existingUser =
                await _userManager.FindByNameAsync(userName);

            if (existingUser != null &&
                existingUser.Id != user.Id)
            {
                TempData["Error"] =
                    "Bu kullanıcı adı zaten kullanılmaktadır.";

                return RedirectToAction(nameof(Index));
            }

            string? newFilePath = null;

            // Profil fotoğrafı yükleme
            if (profileImage != null &&
                profileImage.Length > 0)
            {
                var extension = Path.GetExtension(
                    profileImage.FileName).ToLowerInvariant();

                var allowedExtensions = new[]
                {
                    ".jpg", ".jpeg", ".png"
                };

                if (!allowedExtensions.Contains(extension))
                {
                    TempData["Error"] =
                        "Sadece JPG, JPEG ve PNG yükleyebilirsiniz.";

                    return RedirectToAction(nameof(Index));
                }

                // Maksimum 2 MB
                if (profileImage.Length > 2 * 1024 * 1024)
                {
                    TempData["Error"] =
                        "Profil fotoğrafı en fazla 2 MB olabilir.";

                    return RedirectToAction(nameof(Index));
                }

                if (!await IsValidImageAsync(
                    profileImage, extension))
                {
                    TempData["Error"] =
                        "Geçersiz fotoğraf dosyası.";

                    return RedirectToAction(nameof(Index));
                }

                var folderPath = Path.Combine(
                    _environment.WebRootPath,
                    "images",
                    "profiles");

                Directory.CreateDirectory(folderPath);

                var fileName =
                    Guid.NewGuid().ToString("N") + extension;

                newFilePath = Path.Combine(
                    folderPath, fileName);

                try
                {
                    using var stream = new FileStream(
                        newFilePath, FileMode.CreateNew);

                    await profileImage.CopyToAsync(stream);
                }
                catch (IOException)
                {
                    TempData["Error"] =
                        "Profil fotoğrafı yüklenemedi.";

                    return RedirectToAction(nameof(Index));
                }

                user.ImageUrl =
                    "/images/profiles/" + fileName;
            }

            // Kullanıcı bilgilerini güncelle
            user.Name = name.Trim();
            user.Surname = surname.Trim();
            user.UserName = userName;
            user.PhoneNumber = phoneNumber?.Trim();

            var result = await _userManager.UpdateAsync(user);

            if (result.Succeeded)
            {
                await _signInManager.RefreshSignInAsync(user);

                TempData["Success"] =
                    "Profil bilgileriniz başarıyla güncellendi.";

                return RedirectToAction("Index", "Dashboard");
            }

            // Veritabanı güncellemesi başarısızsa
            // yeni yüklenen fotoğrafı kaldır.
            if (newFilePath != null &&
                System.IO.File.Exists(newFilePath))
            {
                System.IO.File.Delete(newFilePath);
            }

            TempData["Error"] = string.Join(" ",
                result.Errors.Select(x => x.Description));

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(
            string currentPassword,
            string newPassword,
            string confirmPassword)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            if (string.IsNullOrWhiteSpace(currentPassword) ||
                string.IsNullOrWhiteSpace(newPassword) ||
                string.IsNullOrWhiteSpace(confirmPassword))
            {
                TempData["Error"] =
                    "Şifre alanlarını boş bırakamazsınız.";

                return RedirectToAction(nameof(Index));
            }

            if (newPassword != confirmPassword)
            {
                TempData["Error"] =
                    "Yeni şifreler birbiriyle eşleşmiyor.";

                return RedirectToAction(nameof(Index));
            }

            var result = await _userManager.ChangePasswordAsync(
                user,
                currentPassword,
                newPassword);

            if (result.Succeeded)
            {
                await _signInManager.RefreshSignInAsync(user);

                TempData["Success"] =
                    "Şifreniz başarıyla değiştirildi.";
            }
            else
            {
                TempData["Error"] = string.Join(" ",
                    result.Errors.Select(x => x.Description));
            }

            return RedirectToAction(nameof(Index));
        }

        // Dosyanın başlangıç imzasını kontrol eder.
        private static async Task<bool> IsValidImageAsync(IFormFile file,string extension)
        {
            using var stream = file.OpenReadStream();

            var header = new byte[8];

            int bytesRead = 0;

            while (bytesRead < header.Length)
            {
                int read = await stream.ReadAsync(
                    header,
                    bytesRead,
                    header.Length - bytesRead);

                if (read == 0)
                    return false;

                bytesRead += read;
            }

            if (extension == ".png")
            {
                return header.SequenceEqual(new byte[]
                {
            0x89, 0x50, 0x4E, 0x47,
            0x0D, 0x0A, 0x1A, 0x0A
                });
            }

            return header[0] == 0xFF &&
                   header[1] == 0xD8 &&
                   header[2] == 0xFF;
        }
    }
}