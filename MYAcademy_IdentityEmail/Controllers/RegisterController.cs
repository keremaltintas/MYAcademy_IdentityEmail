using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MimeKit;
using MYAcademy_IdentityEmail.Entities;
using MYAcademy_IdentityEmail.Models;

namespace MYAcademy_IdentityEmail.Controllers
{
    [AllowAnonymous]
    [AutoValidateAntiforgeryToken]
    public class RegisterController : Controller
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly IConfiguration _configuration;

        public RegisterController(UserManager<AppUser> userManager, IConfiguration configuration)
        {
            _userManager = userManager;
            _configuration = configuration;
        }

        public IActionResult SignUp()
        {
            return View();
        }
        [HttpPost]
        public async Task<IActionResult> SignUp(UserRegisterViewModel userRegisterViewModel)
        {

            Random random = new Random();
            int validationCode = random.Next(100000, 1000000);

            AppUser appUser = new AppUser()
            {
                Name = userRegisterViewModel.Name,
                Surname = userRegisterViewModel.Surname,
                Email = userRegisterViewModel.Email,
                UserName = userRegisterViewModel.Username,
                ValidCode = validationCode
            };

            var result = await _userManager.CreateAsync(appUser, userRegisterViewModel.Password);
            if (result.Succeeded)
            {

                MimeMessage mimeMessage = new MimeMessage();

                MailboxAddress mailboxAddressFrom = new MailboxAddress("Identity Mailiio", "email");
                mimeMessage.From.Add(mailboxAddressFrom);

                MailboxAddress mailboxAddressTo = new MailboxAddress(userRegisterViewModel.Name + " " + 
                    userRegisterViewModel.Surname, userRegisterViewModel.Email);
                mimeMessage.To.Add(mailboxAddressTo);

                mimeMessage.Subject = "Doğrulama Kodu";

                var bodyBuilder = new BodyBuilder();

                bodyBuilder.HtmlBody = $@"
    <div style='font-family:Arial,sans-serif;
                max-width:500px;
                margin:30px auto;
                border:1px solid #e2e8f0;
                border-radius:12px;
                overflow:hidden;'>

        <div style='background:#263653;
                    padding:24px;
                    text-align:center;
                    color:white;'>
            <h1 style='margin:0;'>Postane</h1>
            <p>Kurumsal E-posta Sistemi</p>
        </div>

        <div style='padding:30px;color:#334155;'>

            <h2>E-posta Doğrulama</h2>

            <p>Merhaba,</p>

            <p>Postane ailesine hoş geldiniz!
            Hesabınızı etkinleştirmek için aşağıdaki
            doğrulama kodunu kullanınız.</p>

            <div style='background:#f1f5f9;
                        padding:20px;
                        border-radius:8px;
                        text-align:center;
                        font-size:32px;
                        font-weight:bold;
                        letter-spacing:10px;
                        color:#263653;'>
                {validationCode}
            </div>

            <p>Güvenliğiniz için doğrulama kodunuzu
            kimseyle paylaşmayınız.</p>

            <p style='font-size:13px;color:#64748b;'>
                Bu işlemi siz gerçekleştirmediyseniz
                e-postayı dikkate almayınız.
            </p>

        </div>

        <div style='background:#f8fafc;
                    padding:16px;
                    text-align:center;
                    font-size:12px;
                    color:#64748b;'>
            &copy; {DateTime.Now.Year} Postane.
            Tüm hakları saklıdır.
        </div>

    </div>";

                bodyBuilder.TextBody = "Doğrulama Kodunuz: " + validationCode;

                mimeMessage.Body = bodyBuilder.ToMessageBody();

                var senderEmail = _configuration["SmtpSettings:SenderEmail"];
                var senderPassword = _configuration["SmtpSettings:Password"];

                using var smtpclient = new SmtpClient();

                await smtpclient.ConnectAsync(
                    "smtp.gmail.com", 587, SecureSocketOptions.StartTls);

                await smtpclient.AuthenticateAsync(senderEmail, senderPassword);
                await smtpclient.SendAsync(mimeMessage);
                await smtpclient.DisconnectAsync(true);

                return RedirectToAction("ConfirmCode", "Register",new { email = appUser.Email });
            }
            return View();
        }

        [HttpGet]
        public IActionResult ConfirmCode(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return RedirectToAction("SignUp");

            return View(new ConfirmCodeViewModel
            {
                Email = email
            });
        }

        [HttpPost]
        public async Task<IActionResult> ConfirmCode(ConfirmCodeViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _userManager.FindByEmailAsync(model.Email);

            if (user != null && !user.EmailConfirmed &&
                user.ValidCode.HasValue && user.ValidCode == model.ConfirmCode)
            {
                user.EmailConfirmed = true;
                user.ValidCode = null;

                var result = await _userManager.UpdateAsync(user);

                if (result.Succeeded)
                {
                    return RedirectToAction("SignIn", "Login");
                }
            }

            ModelState.AddModelError("", "Doğrulama kodu hatalı.");

            return View(model);
        }
    }
}
