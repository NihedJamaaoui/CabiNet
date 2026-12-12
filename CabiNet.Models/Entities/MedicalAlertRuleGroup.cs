using System;

namespace CabiNet.Models.Entities
{
    /// <summary>Règle combinée évaluée sur plusieurs types de mesures.</summary>
    public class MedicalAlertRuleGroup
    {
        public int MedicalAlertRuleGroupId { get; set; }
        public string RuleName { get; set; }
        public string Description { get; set; }
        public string Priority { get; set; }
        public string LogicOperator { get; set; } // AND ou OR
        public int WindowMinutes { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
