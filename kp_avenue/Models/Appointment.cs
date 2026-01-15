using System;

namespace kp_avenue.Models
{
    public class Appointment : BaseModel
    {
        public int id_записи { get; set; }
        public DateTime дата_записи { get; set; }
        public TimeSpan время_записи { get; set; }
        public int id_клиента { get; set; }
        public int id_услуги { get; set; }
        public int id_сотрудника { get; set; }
        public string статус { get; set; } = "Запланирована";
        public bool Подтверждено { get; set; } = false;
        public string комментарий { get; set; }
        public DateTime ДатаВремя => дата_записи.Date + время_записи;
    }
}