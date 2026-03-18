using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PA.EDI.Model
{
    [Table("TrailLog")]
    public class TrailLog
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int TrailLogId { get; set; }
        public string TrailAPIUrl { get; set; }
        public string TrailAPIMethod { get; set; }
        public string TrailDescription { get; set; }
        public string CreatedBy { get; set; }
        public DateTime CreatedDt { get; set; } = DateTime.UtcNow;
        public bool IsActive { get; set; } = true;
    }
}
