namespace PA.NS.Intergration.Models
{
    /// <summary>  
    /// Represents a field mapping configuration for transforming JSON data.  
    /// </summary> 
    public class FieldMapping
    {
        public int FieldMappingID { get; set; }
        public int EntityTypeID { get; set; }
        public string SourcePath { get; set; }
        public string DestinationPath { get; set; }
        public string DefaultValue { get; set; }
        public bool IsRequired { get; set; }
        public string DestinationDataType { get; set; }
        public string DBColumnName { get; set; }
        public string ConditionAttribute { get; set; }
    }
}
