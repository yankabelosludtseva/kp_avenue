namespace kp_avenue.Models
{
    public class Service : BaseModel
    {
        public int id_услуги { get; set; }
        public string название_услуги { get; set; }
        public string описание { get; set; }
        public int длительность { get; set; }
        public decimal цена { get; set; }
    }
}