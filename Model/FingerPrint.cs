using System.Reflection.Metadata;

namespace M_One_IO.Model
{
    public class FingerPrint
    {
        public int Id { get; set; }
        public int UserID { get; set; }
        public byte[] ImageTemplate { get; set; }
        public byte[] Image { get; set; }
        public int FingerIndex { get; set; }
        public string Date { get; set; }
    }
}
