using System.Reflection.Metadata;

namespace M_One_IO.Model
{
    public class PalmVein
    {
        public int Id { get; set; }
        public int UserID { get; set; }
        public byte[] Image_ir { get; set; }
        public byte[] Image_rgb { get; set; }
        public byte[] Ir_data { get; set; }
        public byte[] Rgb_data { get; set; }
        public string Date { get; set; }
    }
}
