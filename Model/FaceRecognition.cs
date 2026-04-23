using System.Reflection.Metadata;

namespace M_One_IO.Model
{
    public class FaceRecognition
    {
        public int Id { get; set; }
        public int UserID { get; set; }
        public byte[] Image { get; set; }
        public byte[] Image_data { get; set; }
        public string Date { get; set; }
        public float[] Image_datas { get; set; }
    }
}
