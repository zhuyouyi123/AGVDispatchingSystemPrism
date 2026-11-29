using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Threading.Tasks;
using System.Web;

namespace AGVDispatchingSystemInterface.EFModel
{
    public class TaskClass
    {
        public string taskid { get; set; }
        public string devid { get; set; }
        public string define1 { get; set; }
        public string define2 { get; set; }
        public string reqtime { get; set; }

    }

    public class TaskMaterialClass
    {
        public string taskid { get; set; }
        public string sysmaterialtype { get; set; }
    }


    public class TaskMESMaterialClass
    {
        public List<string> materialLotCodeList { get; set; }
    }

    public class TaskMESMaterialOneClass
    {
        public string materialLotCode { get; set; }
    }

    public class TaskMESResultClass
    {
        public string success { get; set; }
        public string total { get; set; }
        public List<TaskMESBodyClass> rows { get; set; }

    }
    public class TaskMESBodyClass
    {
        public string workorder { get; set; }
        public string workunit { get; set; }
        public string materialLotCode { get; set; }
        public string polarity { get; set; }
        public string materialnum { get; set; }
        public string producttype { get; set; }
        public string workline { get; set; }
        public string quantity { get; set; }
        public string nondefective { get; set; }
        public string NG { get; set; }
        public string starttime { get; set; }
        public string overtime { get; set; }
        public string user { get; set; }
        public string failuredate { get; set; }
        public string back01 { get; set; }
        public string back02 { get; set; }
        public string back03 { get; set; }
        public string back04 { get; set; }
        public string back05 { get; set; }


    }

}