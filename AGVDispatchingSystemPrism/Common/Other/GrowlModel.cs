using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.Common
{
    public class GrowlModel
    {
        public static void Success(string msg)
        {
            try
            {
                HandyControl.Controls.Growl.Success(msg);
            }
            catch (Exception ex)
            {

            }
        }

        public static void Info(string msg)
        {
            try
            {
                HandyControl.Controls.Growl.Info(msg);
            }
            catch (Exception ex)
            {

            }
        }

        public static void Warning(string msg)
        {
            try
            {
                HandyControl.Controls.Growl.Warning(msg);
            }
            catch (Exception ex)
            {

            }
        }

        public static void Error(string msg)
        {
            try
            {
                HandyControl.Controls.Growl.Error(msg);
            }
            catch (Exception ex)
            {

            }
        }

        public static void Ask(string msg, Func<bool> action)
        {
            try
            {
                HandyControl.Controls.Growl.Ask(msg, isConfirmed => action());
            }
            catch (Exception ex)
            {

            }
        }

    }
}
