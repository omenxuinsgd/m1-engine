public class FingerPrintRecord
{
    public int Id { get; set; }
    public int UserID { get; set; }
    public string Name { get; set; }
    public string Address { get; set; }
    public string Date { get; set; }
    public byte[] ImageTemplate { get; set; }
    public byte[] Image { get; set; }
    public int FingerIndex { get; set; }

}
