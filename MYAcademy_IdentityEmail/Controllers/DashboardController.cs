using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MYAcademy_IdentityEmail.Context;
using MYAcademy_IdentityEmail.Entities;

namespace MYAcademy_IdentityEmail.Controllers
{
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly EmailContext _context;
        private readonly UserManager<AppUser> _userManager;

        public DashboardController(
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

            var email = user.Email;

            if (string.IsNullOrWhiteSpace(email))
                return Forbid();

            // Kullanıcıya ait aktif mesajlar
            var messages = await _context.Messages
                .AsNoTracking()
                .Include(x => x.Category)
                .Where(x => !x.IsDraft &&
                    (
                        (x.ReceiverEmail == email &&
                         !x.IsDeletedByReceiver &&
                         !x.IsPermanentlyDeletedByReceiver)

                        ||

                        (x.SenderEmail == email &&
                         !x.IsDeletedBySender &&
                         !x.IsPermanentlyDeletedBySender)
                    ))
                .OrderByDescending(x => x.SendDate)
                .ToListAsync();

            // Yıldızlı mesaj sayısı
            ViewBag.StarredCount = messages.Count(x =>
                (x.SenderEmail == email &&
                 x.IsStarredBySender &&
                 !x.IsDeletedBySender &&
                 !x.IsPermanentlyDeletedBySender)

                ||

                (x.ReceiverEmail == email &&
                 x.IsStarredByReceiver &&
                 !x.IsDeletedByReceiver &&
                 !x.IsPermanentlyDeletedByReceiver));

            // Çöp kutusundaki mesaj sayısı
            ViewBag.TrashCount = await _context.Messages
                .CountAsync(x =>
                    (x.SenderEmail == email &&
                     x.IsDeletedBySender &&
                     !x.IsPermanentlyDeletedBySender)

                    ||

                    (!x.IsDraft &&
                     x.ReceiverEmail == email &&
                     x.IsDeletedByReceiver &&
                     !x.IsPermanentlyDeletedByReceiver));

            // Taslak mesaj sayısı
            ViewBag.DraftCount = await _context.Messages
                .CountAsync(x =>
                    x.SenderEmail == email &&
                    x.IsDraft &&
                    !x.IsDeletedBySender &&
                    !x.IsPermanentlyDeletedBySender);

            ViewBag.CurrentEmail = email;

            return View("Index", messages);
        }
    }
}