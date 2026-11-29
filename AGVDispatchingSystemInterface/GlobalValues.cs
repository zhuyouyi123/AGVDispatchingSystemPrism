using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Models;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;

namespace AGVDispatchingSystemInterface
{
    public class GlobalValues
    {
        private static object eflockobj = new object();
        private static EFServiceBase efServiceBase { get; set; }
        public static EFServiceBase GetData()
        {
            lock (eflockobj)
            {
                return efServiceBase ?? (efServiceBase = new EFServiceBase());
            }
        }

        private static string inlock = "inlock";
        private static InterfaceUseClass interfaceUseClass { get; set; }
        public static InterfaceUseClass GetInterfaceUseClass()
        {
            lock (inlock)
            {
                return interfaceUseClass ?? (interfaceUseClass = new InterfaceUseClass());
            }
        }
    }
}