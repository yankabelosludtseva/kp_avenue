namespace kp_avenue.Models
{
    public abstract class BaseModel
    {
        public bool Удалено { get; set; } = false;
        public bool Активно { get; set; } = true;
        public System.DateTime ДатаСоздания { get; set; } = System.DateTime.Now;
    }
}