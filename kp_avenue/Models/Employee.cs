namespace kp_avenue.Models
{
    public class Employee : BaseModel
    {
        public int id_сотрудника { get; set; }
        public string фамилия { get; set; }
        public string имя { get; set; }
        public string отчество { get; set; }
        public string должность { get; set; }
        public string телефон { get; set; }
        public string email { get; set; }

        public string ФИО => $"{фамилия} {имя} {отчество}".Trim();
    }
}