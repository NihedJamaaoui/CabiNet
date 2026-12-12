using System;

namespace CabiNet.Models.Entities
{
    /// <summary>
    /// Note de soins infirmiers (soin réalisé, observation, transmission).
    /// Une note n'est jamais modifiée ni supprimée : traçabilité des soins.
    /// </summary>
    public class NursingNote
    {
        public long NursingNoteId { get; set; }
        public int PatientId { get; set; }
        public int RecordedByUserId { get; set; }
        public string Category { get; set; }
        public string Content { get; set; }
        public bool IsHandover { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
