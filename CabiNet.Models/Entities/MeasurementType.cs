namespace CabiNet.Models.Entities
{
    public class MeasurementType
    {
        public int MeasurementTypeId { get; set; }
        public string Code { get; set; }
        public string Name { get; set; }
        public string Unit { get; set; }
        public string Description { get; set; }
        public bool IsActive { get; set; }
    }
}
