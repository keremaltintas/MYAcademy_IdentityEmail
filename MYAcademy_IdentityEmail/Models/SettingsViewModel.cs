using System.ComponentModel.DataAnnotations;

namespace MYAcademy_IdentityEmail.Models
{
    public class SettingsViewModel
    {
        [Required(ErrorMessage = "Lütfen bir dil seçiniz.")]
        [Display(Name = "Uygulama dili")]
        [RegularExpression("^(tr-TR|en-US)$",
            ErrorMessage = "Geçersiz dil seçimi.")]
        public string Language { get; set; } = "tr-TR";

        [Required(ErrorMessage = "Lütfen bir tema seçiniz.")]
        [Display(Name = "Uygulama teması")]
        [RegularExpression("^(Light|Dark)$",
            ErrorMessage = "Geçersiz tema seçimi.")]
        public string Theme { get; set; } = "Light";

        [Display(Name = "Yeni mesaj bildirimleri")]
        public bool MessageNotifications { get; set; } = true;

        [Display(Name = "Bildirim sesi")]
        public bool SoundNotifications { get; set; } = true;

        [Display(Name = "Masaüstü bildirimleri")]
        public bool DesktopNotifications { get; set; } = false;
    }
}