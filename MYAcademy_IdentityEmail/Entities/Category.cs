namespace MYAcademy_IdentityEmail.Entities
{
    public class Category
    {
        public int CategoryId { get; set; }
        public string CategoryName { get; set; }
        public List<Message> Messages { get; set; }
        //1 kategoriye ise birden fazla mesaj ait olabilir. 
    }
}
