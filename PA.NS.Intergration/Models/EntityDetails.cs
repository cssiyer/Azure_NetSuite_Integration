using System.Text.Json;

namespace PA.NS.Intergration.Models
{
    public class EntityDetails
    {
        /// <summary>  
        /// Gets or sets the entity identifier, which is the root element name of the XML.  
        /// </summary>  
        public required string EntityIdentifier { get; set; }

        /// <summary>  
        /// Gets or sets the JSON data converted from the XML.  
        /// </summary>  
        public required JsonDocument JsonData { get; set; }

        public EntityType? EntityInfo { get; set; }
        public bool IsJson { get; set; } = false;
        public string? MasterKey { get; set; }
        public bool NeedUpdate { get; set; } = true;
    }
}
