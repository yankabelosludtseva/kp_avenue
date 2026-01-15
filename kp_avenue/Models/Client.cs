namespace kp_avenue.Models
{
    public class Client : BaseModel
    {
        public int id_клиента { get; set; }
        public string фамилия { get; set; }
        public string имя { get; set; }
        public string отчество { get; set; }
        public string телефон { get; set; }
        public string email { get; set; }

        public string ФИО => $"{фамилия} {имя} {отчество}".Trim();
        public string Контакты => $"{телефон} | {email}";
    }
}