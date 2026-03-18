namespace PA.NS.Intergration.Models
{
    public class TransformationRule
    {
        public int TransformationRuleID { get; set; }
        public int FieldMappingID { get; set; }
        public int RuleTypeID { get; set; }
        public string RuleName { get; set; } 
        public string Configuration { get; set; }
    }
}
