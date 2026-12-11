using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MYAcademy_IdentityEmail.Context;
using MYAcademy_IdentityEmail.Entities;

namespace MYAcademy_IdentityEmail.Controllers
{
    [Authorize]
    public class MessageController : Controller
    {
        private readonly EmailContext _context;
        private readonly UserManager<AppUser> _userManager;

        public MessageController(EmailContext context, UserManager<AppUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> Inbox(string? search)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null || string.IsNullOrEmpty(user.Email))
                return Challenge();

            var messages = _context.Messages
                .Where(x => x.ReceiverEmail == user.Email
                    && !x.IsDraft
                    && !x.IsDeletedByReceiver
                    && !x.IsPermanentlyDeletedByReceiver);

            ViewBag.TotalCount = await messages.CountAsync();

            ViewBag.UnreadCount = await messages
                .CountAsync(x => !x.IsRead);

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                messages = messages.Where(x =>
                    x.SenderEmail.Contains(search) ||
                    (x.Subject ?? "").Contains(search) ||
                    (x.MessageDetail ?? "").Contains(search) ||
                    _context.Users.Any(u =>
                        u.Email == x.SenderEmail &&
                        (u.Name + " " + u.Surname).Contains(search)));
            }

            var values = await messages
                .Include(x => x.Category)
                .OrderByDescending(x => x.SendDate)
                .AsNoTracking()
                .ToListAsync();

            ViewBag.Search = search;
            ViewBag.ResultCount = values.Count;

            return View(values);
        }

        [HttpGet]
        public async Task<IActionResult> Sendbox(string? search)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null || string.IsNullOrEmpty(user.Email))
                return Challenge();

            var messages = _context.Messages
                .Where(x => x.SenderEmail == user.Email
                    && !x.IsDraft
                    && !x.IsDeletedBySender
                    && !x.IsPermanentlyDeletedBySender);

            ViewBag.TotalCount = await messages.CountAsync();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                messages = messages.Where(x =>
                    (x.ReceiverEmail ?? "").Contains(search) ||
                    (x.Subject ?? "").Contains(search) ||
                    (x.MessageDetail ?? "").Contains(search) ||
                    _context.Users.Any(u =>
                        u.Email == x.ReceiverEmail &&
                        (u.Name + " " + u.Surname).Contains(search)));
            }

            var values = await messages
                .Include(x => x.Category)
                .OrderByDescending(x => x.SendDate)
                .AsNoTracking()
                .ToListAsync();

            ViewBag.Search = search;
            ViewBag.ResultCount = values.Count;

            return View(values);
        }

        [HttpGet]
        public IActionResult CreateMessage()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateMessage(Message message)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null || string.IsNullOrEmpty(user.Email))
                return Challenge();

            if (string.IsNullOrWhiteSpace(message.ReceiverEmail) ||
                string.IsNullOrWhiteSpace(message.Subject) ||
                string.IsNullOrWhiteSpace(message.MessageDetail))
            {
                ModelState.AddModelError("",
                    "Lütfen tüm alanları doldurunuz.");

                return View(message);
            }

            var receiver = await _userManager
                .FindByEmailAsync(message.ReceiverEmail.Trim());

            if (receiver == null)
            {
                ModelState.AddModelError("",
                    "Alıcı sistemde kayıtlı değil.");

                return View(message);
            }

            var newMessage = new Message
            {
                SenderEmail = user.Email,
                ReceiverEmail = receiver.Email,
                Subject = message.Subject.Trim(),
                MessageDetail = message.MessageDetail,
                SendDate = DateTime.Now,
                CreatedDate = DateTime.Now,
                IsRead = false,
                IsDraft = false,
                CategoryId = 1
            };

            _context.Messages.Add(newMessage);

            await _context.SaveChangesAsync();

            TempData["Success"] = "Mesaj başarıyla gönderildi.";

            return RedirectToAction("Sendbox");
        }

        [HttpGet]
        public async Task<IActionResult> MessageDetail(int id)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null || string.IsNullOrEmpty(user.Email))
                return Challenge();

            var message = await _context.Messages
                .Include(x => x.Category)
                .FirstOrDefaultAsync(x => x.MessageId == id);

            if (message == null)
                return NotFound();

            bool isSender = message.SenderEmail == user.Email
                && !message.IsPermanentlyDeletedBySender;

            bool isReceiver = message.ReceiverEmail == user.Email
                && !message.IsDraft
                && !message.IsPermanentlyDeletedByReceiver;

            if (!isSender && !isReceiver)
                return NotFound();

            if (isReceiver && !message.IsRead)
            {
                message.IsRead = true;

                await _context.SaveChangesAsync();
            }

            return View(message);
        }

        [HttpGet]
        public async Task<IActionResult> Drafts()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            var values = await _context.Messages
                .Where(x => x.SenderEmail == user.Email
                    && x.IsDraft == true)
                .OrderByDescending(x => x.CreatedDate)
                .ToListAsync();

            return View(values);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveDraft(string? receiverEmail,string? subject,string? messageDetail)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            var message = new Message
            {
                SenderEmail = user.Email!,
                ReceiverEmail = receiverEmail,
                Subject = subject,
                MessageDetail = messageDetail,
                CreatedDate = DateTime.Now,
                SendDate = null,
                IsDraft = true,
                IsRead = false,
                CategoryId = 1
            };

            _context.Messages.Add(message);

            await _context.SaveChangesAsync();

            TempData["Success"] = "Mesaj taslak olarak kaydedildi.";

            return RedirectToAction("Drafts");
        }

        [HttpGet]
        public async Task<IActionResult> StarredMessages()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            var values = await _context.Messages
                .Where(x => !x.IsDraft &&
                    (
                        (x.SenderEmail == user.Email &&
                         x.IsStarredBySender &&
                         !x.IsDeletedBySender &&
                         !x.IsPermanentlyDeletedBySender)

                        ||

                        (x.ReceiverEmail == user.Email &&
                         x.IsStarredByReceiver &&
                         !x.IsDeletedByReceiver &&
                         !x.IsPermanentlyDeletedByReceiver)
                    ))
                .OrderByDescending(x => x.SendDate)
                .ToListAsync();

            return View(values);
        }

        [HttpPost]
        public async Task<IActionResult> ToggleStar(
    int id, string? source)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null || string.IsNullOrEmpty(user.Email))
                return Challenge();

            var message = await _context.Messages
                .FirstOrDefaultAsync(x => x.MessageId == id);

            if (message == null || message.IsDraft)
                return NotFound();

            bool isSender = message.SenderEmail == user.Email
                && !message.IsDeletedBySender
                && !message.IsPermanentlyDeletedBySender;

            bool isReceiver = message.ReceiverEmail == user.Email
                && !message.IsDeletedByReceiver
                && !message.IsPermanentlyDeletedByReceiver;

            if (source == "Inbox" && isReceiver)
            {
                message.IsStarredByReceiver =
                    !message.IsStarredByReceiver;
            }
            else if (source == "Sendbox" && isSender)
            {
                message.IsStarredBySender =
                    !message.IsStarredBySender;
            }
            else if (isSender)
            {
                message.IsStarredBySender =
                    !message.IsStarredBySender;
            }
            else if (isReceiver)
            {
                message.IsStarredByReceiver =
                    !message.IsStarredByReceiver;
            }
            else
            {
                return NotFound();
            }

            await _context.SaveChangesAsync();

            if (source == "Inbox")
                return RedirectToAction("Inbox");

            if (source == "Sendbox")
                return RedirectToAction("Sendbox");

            return RedirectToAction("StarredMessages");
        }

        [HttpGet]
        public async Task<IActionResult> Trash()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            var values = await _context.Messages
                .Where(x =>
                    (x.SenderEmail == user.Email &&
                     x.IsDeletedBySender &&
                     !x.IsPermanentlyDeletedBySender)

                    ||

                    (!x.IsDraft &&
                     x.ReceiverEmail == user.Email &&
                     x.IsDeletedByReceiver &&
                     !x.IsPermanentlyDeletedByReceiver))
                .OrderByDescending(x => x.SendDate ?? x.CreatedDate)
                .ToListAsync();

            return View(values);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MoveToTrash(int id)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            var message = await _context.Messages
                .FirstOrDefaultAsync(x => x.MessageId == id &&
                    (x.SenderEmail == user.Email ||
                     (!x.IsDraft && x.ReceiverEmail == user.Email)));

            if (message == null)
                return NotFound();

            if (message.SenderEmail == user.Email &&
                !message.IsPermanentlyDeletedBySender)
            {
                message.IsDeletedBySender = true;
            }

            if (!message.IsDraft &&
                message.ReceiverEmail == user.Email &&
                !message.IsPermanentlyDeletedByReceiver)
            {
                message.IsDeletedByReceiver = true;
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = "Mesaj çöp kutusuna taşındı.";

            return RedirectToAction("Trash");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RestoreMessage(int id)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            var message = await _context.Messages
                .FirstOrDefaultAsync(x => x.MessageId == id &&
                    (x.SenderEmail == user.Email ||
                     (!x.IsDraft && x.ReceiverEmail == user.Email)));

            if (message == null)
                return NotFound();

            if (message.SenderEmail == user.Email &&
                message.IsDeletedBySender &&
                !message.IsPermanentlyDeletedBySender)
            {
                message.IsDeletedBySender = false;
            }

            if (!message.IsDraft &&
                message.ReceiverEmail == user.Email &&
                message.IsDeletedByReceiver &&
                !message.IsPermanentlyDeletedByReceiver)
            {
                message.IsDeletedByReceiver = false;
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = "Mesaj başarıyla geri yüklendi.";

            return RedirectToAction("Trash");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PermanentDelete(int id)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            var message = await _context.Messages
                .FirstOrDefaultAsync(x => x.MessageId == id &&
                    (x.SenderEmail == user.Email ||
                     (!x.IsDraft && x.ReceiverEmail == user.Email)));

            if (message == null)
                return NotFound();

            bool deleted = false;

            if (message.SenderEmail == user.Email &&
                message.IsDeletedBySender &&
                !message.IsPermanentlyDeletedBySender)
            {
                message.IsPermanentlyDeletedBySender = true;
                deleted = true;
            }

            if (!message.IsDraft &&
                message.ReceiverEmail == user.Email &&
                message.IsDeletedByReceiver &&
                !message.IsPermanentlyDeletedByReceiver)
            {
                message.IsPermanentlyDeletedByReceiver = true;
                deleted = true;
            }

            if (!deleted)
                return BadRequest("Mesaj çöp kutusunda bulunamadı.");

            await _context.SaveChangesAsync();

            TempData["Success"] = "Mesaj kalıcı olarak silindi.";

            return RedirectToAction("Trash");
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAsUnread(int id)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null || string.IsNullOrEmpty(user.Email))
                return Challenge();

            var message = await _context.Messages
                .FirstOrDefaultAsync(x =>
                    x.MessageId == id &&
                    x.ReceiverEmail == user.Email &&
                    !x.IsDraft &&
                    !x.IsDeletedByReceiver &&
                    !x.IsPermanentlyDeletedByReceiver);

            if (message == null)
                return NotFound();

            message.IsRead = false;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Mesaj okunmadı olarak işaretlendi.";

            return RedirectToAction("Inbox");
        }
    }
}
