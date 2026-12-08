using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MYAcademy_IdentityEmail.Context;
using MYAcademy_IdentityEmail.Entities;
using MYAcademy_IdentityEmail.Models;

namespace MYAcademy_IdentityEmail.Controllers
{
    [Authorize]
    public class SettingsController : Controller
    {
        private readonly EmailContext _context;
        private readonly UserManager<AppUser> _userManager;

        public SettingsController(
            EmailContext context,
            UserManager<AppUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            var settings = await _context.UserSettings
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.UserId == user.Id);

            if (settings == null)
            {
                return View(new SettingsViewModel());
            }

            var model = new SettingsViewModel
            {
                Language = settings.Language,
                Theme = settings.Theme,
                MessageNotifications = settings.MessageNotifications,
                SoundNotifications = settings.SoundNotifications,
                DesktopNotifications = settings.DesktopNotifications
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateSettings(
            SettingsViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            if (!ModelState.IsValid)
            {
                return View("Index", model);
            }

            var settings = await _context.UserSettings
                .FirstOrDefaultAsync(x => x.UserId == user.Id);

            if (settings == null)
            {
                settings = new UserSetting
                {
                    UserId = user.Id
                };

                await _context.UserSettings.AddAsync(settings);
            }

            // Dil ayarları
            settings.Language = model.Language;

            // Tema ayarları
            settings.Theme = model.Theme;

            // Bildirim ayarları
            settings.MessageNotifications =
                model.MessageNotifications;

            settings.SoundNotifications =
                model.SoundNotifications;

            settings.DesktopNotifications =
                model.DesktopNotifications;

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Ayarlarınız başarıyla güncellendi.";

            return RedirectToAction("Index", "Dashboard");
        }
    }
}