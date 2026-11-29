using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemEFModel
{
    [Table("agvqueueinfo")]
    public class AgvQueueInfo
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("id")]
        public int id { get; set; }
        public int groupid { get; set; }
        public string stations { get; set; }
        public int? No01 { get; set; }
        public int? No02 { get; set; }
        public int? No03 { get; set; }
        public int? No04 { get; set; }
        public int? No05 { get; set; }
        public int? No06 { get; set; }
        public int? No07 { get; set; }
        public int? No08 { get; set; }
        public int? No09 { get; set; }
        public int? No10 { get; set; }
        public int? No11 { get; set; }
        public int? No12 { get; set; }
        public int? No13 { get; set; }
        public int? No14 { get; set; }
        public int? No15 { get; set; }
        public int? No16 { get; set; }
    }
}
