using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using MimeKit;
using MYAcademy_IdentityEmail.Entities;
using MYAcademy_IdentityEmail.Models;
using System.Text;

namespace MYAcademy_IdentityEmail.Controllers
{
    public class LoginController : Controller
    {
        private readonly SignInManager<AppUser> _signInManager;
        private readonly UserManager<AppUser> _userManager;
        private readonly IConfiguration _configuration;

        public LoginController(
            SignInManager<AppUser> signInManager,
            UserManager<AppUser> userManager,
            IConfiguration configuration)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _configuration = configuration;
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult SignIn()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> SignIn(UserLoginViewModel userLoginViewModel)
        {
            var result = await _signInManager.PasswordSignInAsync(userLoginViewModel.Username, userLoginViewModel.Password, false, false);
            if (result.Succeeded)
            {
                return RedirectToAction("Inbox", "Message");
            }

            return View();

        }


        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();

            return RedirectToAction("SignIn");
        }

        // ŞİFREMİ UNUTTUM GET
        [HttpGet]
        [AllowAnonymous]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        // ŞİFREMİ UNUTTUM POST
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(
            ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _userManager
                .FindByEmailAsync(model.Email);

            if (user != null &&
                await _userManager.IsEmailConfirmedAsync(user))
            {
                var token = await _userManager
                    .GeneratePasswordResetTokenAsync(user);

                var encodedToken = WebEncoders.Base64UrlEncode(
                    Encoding.UTF8.GetBytes(token));

                var resetPath = Url.Action(
                    "ResetPassword",
                    "Login",
                    new
                    {
                        email = user.Email,
                        token = encodedToken
                    });

                var baseUrl = _configuration["ApplicationUrl"]
                    ?? throw new InvalidOperationException(
                        "Uygulama adresi tanımlanmamış.");

                var resetLink = baseUrl.TrimEnd('/') + resetPath;

                await SendResetPasswordEmailAsync(
                    user.Email!,
                    resetLink);
            }

            TempData["Success"] =
                "E-posta adresiniz sistemde kayıtlı ve doğrulanmış ise " +
                "şifre sıfırlama bağlantısı gönderilmiştir.";

            return RedirectToAction(nameof(ForgotPassword));
        }

        // ŞİFRE YENİLEME GET
        [HttpGet]
        [AllowAnonymous]
        public IActionResult ResetPassword(
            string email,
            string token)
        {
            if (string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(token))
            {
                return BadRequest(
                    "Geçersiz şifre sıfırlama bağlantısı.");
            }

            var model = new ResetPasswordViewModel
            {
                Email = email,
                Token = token
            };

            return View(model);
        }

        // ŞİFRE YENİLEME POST
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(
            ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _userManager
                .FindByEmailAsync(model.Email);

            if (user == null)
            {
                ModelState.AddModelError("",
                    "Geçersiz şifre sıfırlama talebi.");

                return View(model);
            }

            string decodedToken;

            try
            {
                decodedToken = Encoding.UTF8.GetString(
                    WebEncoders.Base64UrlDecode(model.Token));
            }
            catch (FormatException)
            {
                ModelState.AddModelError("",
                    "Geçersiz şifre sıfırlama bağlantısı.");

                return View(model);
            }

            var result = await _userManager.ResetPasswordAsync(
                user,
                decodedToken,
                model.Password);

            if (result.Succeeded)
            {
                TempData["Success"] =
                    "Şifreniz başarıyla güncellendi. " +
                    "Yeni şifreniz ile giriş yapabilirsiniz.";

                return RedirectToAction(nameof(SignIn));
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError("", error.Description);
            }

            return View(model);
        }

        // ŞİFRE SIFIRLAMA E-POSTASI
        private async Task SendResetPasswordEmailAsync(
            string email,
            string resetLink)
        {
            var senderEmail =
                _configuration["SmtpSettings:SenderEmail"];

            var senderPassword =
                _configuration["SmtpSettings:Password"];

            var message = new MimeMessage();

            message.From.Add(
                new MailboxAddress("Postane", senderEmail!));

            message.To.Add(
                MailboxAddress.Parse(email));

            message.Subject = "Postane - Şifre Sıfırlama";

            var safeLink = System.Net.WebUtility
                .HtmlEncode(resetLink);

            var bodyBuilder = new BodyBuilder
            {
                HtmlBody = $@"
                    <h2>Şifre Sıfırlama Talebi</h2>

                    <p>Merhaba,</p>

                    <p>Postane hesabınız için bir şifre
                    sıfırlama talebi oluşturuldu.</p>

                    <p>Yeni şifrenizi belirlemek için
                    aşağıdaki bağlantıya tıklayınız.</p>

                    <a href='{safeLink}'
                       style='background:#263653;
                              color:white;
                              padding:12px 24px;
                              border-radius:6px;
                              text-decoration:none;
                              display:inline-block;'>
                        Şifremi Yenile
                    </a>

                    <p>Bu işlemi siz gerçekleştirmediyseniz
                    e-postayı dikkate almayınız.</p>

                    <hr>

                    <p>Postane - Kurumsal E-posta Sistemi</p>"
            };

            message.Body = bodyBuilder.ToMessageBody();

            using var client = new SmtpClient();

            await client.ConnectAsync(
                "smtp.gmail.com",
                587,
                SecureSocketOptions.StartTls);

            await client.AuthenticateAsync(
                senderEmail,
                senderPassword);

            await client.SendAsync(message);

            await client.DisconnectAsync(true);
        }

        private async Task SendLoginCodeAsync(string email, string code)
        {
            var senderEmail = _configuration["SmtpSettings:SenderEmail"];
            var senderPassword = _configuration["SmtpSettings:Password"];

            var message = new MimeMessage();

            message.From.Add(new MailboxAddress("Postane", senderEmail!));
            message.To.Add(MailboxAddress.Parse(email));

            message.Subject = "Postane - Giriş Doğrulama Kodu";

            message.Body = new TextPart("html")
            {
                Text = $@"
            <h2>Giriş Doğrulama Kodu</h2>
            <p>Hesabınıza giriş yapmak için doğrulama kodunuz:</p>
            <h1>{code}</h1>
            <p>Bu kodu kimseyle paylaşmayınız.</p>"
            };

            using var client = new SmtpClient();

            await client.ConnectAsync(
                "smtp.gmail.com", 587, SecureSocketOptions.StartTls);

            await client.AuthenticateAsync(senderEmail, senderPassword);
            await client.SendAsync(message);
            await client.DisconnectAsync(true);
        }
    }
}