namespace MYAcademy_IdentityEmail.Models
{
    public class UserRegisterViewModel
    {

        //DTO lar gibi köprü görevi görüyor burası
        public string Name { get; set; }
        public string Surname { get; set; }
        public string Email { get; set; }
        public string Username { get; set; }
        public string Password { get; set; }
        public string ConfirmPassword { get; set; }

    }
}
