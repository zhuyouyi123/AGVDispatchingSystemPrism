using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemEFModel
{
    [Table("agvstationnetinfo")]
    public class AgvStationNetInfo
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("id")]
        public int id { get; set; }
        public int station0 { get; set; }
        public int station1 { get; set; }
        public int method { get; set; }
    }
}
