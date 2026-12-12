namespace CabiNet.Models.Entities
{
    public class PrescriptionItem
    {
        public int PrescriptionItemId { get; set; }
        public int PrescriptionId { get; set; }
        public int MedicationId { get; set; }
        public string Dosage { get; set; }
        public string Frequency { get; set; }
        public string Duration { get; set; }
        public string Quantity { get; set; }
        public string Instructions { get; set; }
    }
}
