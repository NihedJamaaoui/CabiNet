using System;

namespace CabiNet.Models.Entities
{
    public class AlertRule
    {
        public int AlertRuleId { get; set; }
        public int MeasurementTypeId { get; set; }
        public string RuleName { get; set; }
        public decimal? MinimumValue { get; set; }
        public decimal? MaximumValue { get; set; }
        public string Priority { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
