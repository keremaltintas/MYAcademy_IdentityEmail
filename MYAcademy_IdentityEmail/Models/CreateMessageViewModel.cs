using System.ComponentModel.DataAnnotations;

public class CreateMessageViewModel
{
    [Display(Name = "Alıcı e-posta adresi")]
    [Required(ErrorMessage = "Alıcı e-posta adresini girin.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    public string RecipientEmail { get; set; } = string.Empty;

    [Display(Name = "Konu")]
    [Required(ErrorMessage = "Mesaj konusunu girin.")]
    public string Subject { get; set; } = string.Empty;

    [Display(Name = "Mesaj")]
    [Required(ErrorMessage = "Mesaj içeriğini girin.")]
    public string Body { get; set; } = string.Empty;
}