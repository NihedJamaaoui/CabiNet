namespace CabiNet.Models.Entities
{
    public class MedicalAlertRuleCondition
    {
        public int MedicalAlertRuleConditionId { get; set; }
        public int MedicalAlertRuleGroupId { get; set; }
        public int MeasurementTypeId { get; set; }
        public string ComparisonOperator { get; set; } // GT, GE, LT, LE, BETWEEN
        public decimal ThresholdValue { get; set; }
        public decimal? UpperThresholdValue { get; set; }
    }
}
