using System.ComponentModel;

namespace MYAcademy_IdentityEmail.Entities
{
    public class Message
    {
        public int MessageId { get; set; }
        public string ReceiverEmail { get; set; }
        public string SenderEmail { get; set; }
        public string Subject { get; set; }
        public DateTime SendDate { get; set; }
        public string MessageDetail { get; set; }
        public bool IsRead { get; set; }
        public int CategoryId { get; set; }
        public Category Category { get; set; }
        //Her mesajın bir kategorisi olduğu için bu şekilde tanımladık. 1 mesaj 1 kategoriye aittir. 1 kategoriye ise birden fazla mesaj ait olabilir.
    }
}
