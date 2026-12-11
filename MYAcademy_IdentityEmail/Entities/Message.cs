using System.ComponentModel;

namespace MYAcademy_IdentityEmail.Entities
{
    public class Message
    {
        public int MessageId { get; set; }
        public string? ReceiverEmail { get; set; }
        public string SenderEmail { get; set; }
        public string? Subject { get; set; }
        public DateTime? SendDate { get; set; }
        public string? MessageDetail { get; set; }

        // Okunma durumu
        public bool IsRead { get; set; } = false;
        
        //Yıldız durumu
        public bool IsStarred { get; set; }

        // Taslak durumu
        public bool IsDraft { get; set; } = false;

        // Yıldızlı mesajlar
        public bool IsStarredBySender { get; set; } = false;
        public bool IsStarredByReceiver { get; set; } = false;

        // Çöp kutusu
        public bool IsDeletedBySender { get; set; } = false;
        public bool IsDeletedByReceiver { get; set; } = false;

        // Kalıcı silme
        public bool IsPermanentlyDeletedBySender { get; set; } = false;
        public bool IsPermanentlyDeletedByReceiver { get; set; } = false;

        // Oluşturulma tarihi
        public DateTime CreatedDate { get; set; } = DateTime.Now; 

        // Kategori
        public int CategoryId { get; set; }
        public Category Category { get; set; }
        //Her mesajın bir kategorisi olduğu için bu şekilde tanımladık. 1 mesaj 1 kategoriye aittir. 1 kategoriye ise birden fazla mesaj ait olabilir.

    }
}
