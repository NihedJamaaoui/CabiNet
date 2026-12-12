using System;

namespace CabiNet.Models.Entities
{
    public class Medication
    {
        public int MedicationId { get; set; }
        public string Name { get; set; }
        public string ActiveIngredient { get; set; }
        public string Form { get; set; }
        public string Strength { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
