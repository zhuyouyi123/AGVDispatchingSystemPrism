using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemEFModel
{
    /// <summary>
    /// 字符串类
    /// </summary>
    public class StringProcess
    {
        public static readonly int QuantityOfPreserveGroup = 3;
        public static readonly string SPLITERSTR_COMMA = ",";
        public static readonly string SPLITERSTR_SPACE = " ";
        public static readonly string UNKNOW = "?";
        public static readonly string TIMEFORMAT = "yyyy-MM-dd HH:mm:ss";
        public static readonly string TIMEFORMAT_TIME = "HH:mm:ss";
        public static readonly string TIMEFORMAT_DB_DATE = "yyyy-MM-dd";
        public static readonly string TIMEFORMAT_FILENAME = "yyyy-MM-dd HH_mm_ss";
        public static readonly string TIMEFORMAT_DB_TIME = "HH:mm:ss";
        public static readonly string TIMEFORMAT_MS = "yyyy-MM-dd HH:mm:ss.fff";
        public static readonly string ROLL_MARK_EMPTY_BOX = "□";
        public static readonly string ROLL_MARK_NONE = "_";
        public static readonly string ROLL_MARK_FULL = "●";
        public static readonly string ROLL_MARK_EmptyAxis = "⊙";
        public static readonly string ROLL_MARK_Halflings = "◑";
        public static readonly string VACTRAY = "△";
        public static readonly string HALFTRAY = "";
        public static readonly string TEMPTRAY = "⊙";
        public static readonly string COLDTRAY = "▲";
        public static readonly string HOTTRAY = "■";
        public static readonly string CELLTRAY = "●";
        public static readonly string VACTRAY_DOWN = "▽";
        public static readonly string VBLF = "\r\n";
        public static readonly string LEFTALLOW = "←";
        public static readonly string RIGHTALLOW = "→";
        public static readonly string BACKWARDSTR = "";
        public static readonly string FOREWARDSTR = "";
        public static readonly string STOPSTR = "||";
        public static readonly string ROBOTMOVING_Y = "|";
        public static readonly string CHARGING = "☇";
        public static readonly string UPWARDSTR = "▲";
        public static readonly string DOWNWARDSTR = "▼";

        public static readonly string TaskLock = "TaskLock";
        public static readonly string GetTask = "GetTask";
        public static readonly string CreateTask = "CreateTask";


        public static readonly string DefaultUser = "admin";
        public static readonly string DefaultPassword = "admin@123";
        public static readonly char Delimiter = ';';
        public static readonly string TimeFormat = "yyyy-MM-dd HH:mm:ss:fff";
        public static readonly string TimeFormat1 = "HH:mm:ss";
        public static readonly string TimeFormat2 = "yyyyMMddHHmmssfff";
        public static readonly string TimeFormat3 = "yyyy-MM-dd HH:mm:ss";
        public static readonly string TimeFormat4 = "yyyy-MM-dd";
        public static string NowTime
        {
            get
            {
                return DateTime.Now.ToString(TimeFormat);
            }
        }
        public static string NowTime1
        {
            get
            {
                return DateTime.Now.ToString(TimeFormat1);
            }
        }

        public static string NowTime2
        {
            get
            {
                return DateTime.Now.ToString(TimeFormat2);
            }
        }
        public static string NowTime3
        {
            get
            {
                return DateTime.Now.ToString(TimeFormat3);
            }
        }

        public static string NowTime4
        {
            get
            {
                return DateTime.Now.ToString(TimeFormat4);
            }
        }

        public static DateTime? RetNowTime(string time)
        {
            try
            {
                DateTime dt= DateTime.ParseExact(time, TimeFormat, System.Globalization.CultureInfo.InvariantCulture);
                return dt;
            }
            catch(Exception ex)
            {
                return null;
            }
        }

        public static bool RetNowTime(string time1,string time2)
        {
            bool b = false;
            try
            {
                
                var dt1 = RetNowTime(time1);
                var dt2 = RetNowTime(time2);
                var sp=dt2- dt1;
                var time = (sp?.Days * 24 * 60 * 60 * 60 + sp?.Hours * 60*60 + sp?.Minutes * 60 + sp?.Seconds);
                b = time > 0;
                
            }
            catch (Exception ex)
            {
               
            }
            return b;
        }

        public static int? RetNowTimeInt(string time1, string time2)
        {
            int? time = 0;
            try
            {
                var dt1 = RetNowTime(time1);
                var dt2 = RetNowTime(time2);
                var sp = dt2 - dt1;
                time = (sp?.Days * 24 * 60 * 60 * 60 + sp?.Hours * 60 * 60 + sp?.Minutes * 60 + sp?.Seconds);
            }
            catch (Exception ex)
            {

            }
            return time;
        }

        /// <summary>
        /// MD5加密
        /// </summary>
        /// <param name="password"></param>
        /// <returns></returns>
        public static string GetMD5String(string username,string password)
        {
            password = username + "@" + password;
            MD5 md5 = MD5.Create();
            //需要将字符串转成字节数组
            byte[] buffer = Encoding.Default.GetBytes(password);
            //加密后是一个字节类型的数组，这里要注意编码UTF8/Unicode等的选择
            byte[] md5buffer = md5.ComputeHash(buffer);
            string str = null;
            // 通过使用循环，将字节类型的数组转换为字符串，此字符串是常规字符格式化所得
            foreach (byte b in md5buffer)
            {
                str += b.ToString("x2");
            }
            return str;
        }

        public static string[] Split(string str)
        {
            try
            {
                return string.IsNullOrEmpty(str) ? new string[0] : str.Split(new char[] { Delimiter }, StringSplitOptions.RemoveEmptyEntries);
            }
            catch(Exception ex)
            {
                return new string[0];
            }
        }

        public static List<int> SplitInt(string str)
        {
            List<int> lists = new List<int>();
            if (string.IsNullOrEmpty(str)) return lists;
            string[] strs = str.Split(new char[] { Delimiter }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < strs.Length; i++)
            {
                if (int.TryParse(strs[i], out int r))
                {
                    lists.Add(r);
                }

            }
            return lists;
        }

        public static string CombinationI(List<int> number)
        {
            string str = null;
            if (number == null) return null;
            foreach (var index in number)
            {
                str += $"{index}{Delimiter}";
            }
            return str;
        }

        public static string CombinationS(List<string> number)
        {
            string str = null;
            if (number == null) return null;
            foreach (var index in number)
            {
                str += $"{index}{Delimiter}";
            }
            return str;
        }
    }
}
