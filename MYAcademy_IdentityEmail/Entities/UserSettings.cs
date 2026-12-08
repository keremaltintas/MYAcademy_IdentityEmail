namespace MYAcademy_IdentityEmail.Entities
{
    public class UserSetting
    {
        public int UserSettingId { get; set; }

        public string UserId { get; set; } = null!;

        public string Language { get; set; } = "tr-TR";

        public string Theme { get; set; } = "Light";

        public bool MessageNotifications { get; set; } = true;

        public bool SoundNotifications { get; set; } = true;

        public bool DesktopNotifications { get; set; } = false;

        public AppUser User { get; set; } = null!;
    }
}