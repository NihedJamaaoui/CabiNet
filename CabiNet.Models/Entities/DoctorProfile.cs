using System;

namespace CabiNet.Models.Entities
{
    /// <summary>Profil professionnel complémentaire du compte Users. DoctorId est aussi sa clé primaire.</summary>
    public class DoctorProfile
    {
        public int DoctorId { get; set; }
        public int? SpecialtyId { get; set; }
        public string ProfessionalPhone { get; set; }
        public string Biography { get; set; }
        public bool IsAvailable { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
