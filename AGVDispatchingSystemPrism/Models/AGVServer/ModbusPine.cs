using Modbus.Device;
using Modbus.Utility;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.Models
{
    public class ModbusPine
    {
        private TcpClient client;

        public ModbusIpMaster master;

        public ModbusPine()
        {

        }

        public bool InitObj(string ip, int port)
        {
            try
            {
                if (client != null && client.Connected)
                {
                    client.Close();
                }
                client = new TcpClient
                {
                    SendTimeout = 1000,
                    //设置500毫秒有的时候写不进去
                    ReceiveTimeout = 1000
                };
                var ipaddress = IPAddress.Parse(ip);
                client.Connect(ipaddress, port);
                master = ModbusIpMaster.CreateIp(client);
            }
            catch (Exception e)
            {
                Close();
                return false;
            }
            return true;
        }
        public void Close()
        {
            try
            {
                client?.Close();
                client?.Dispose();
                client = null;
            }
            catch (Exception e)
            {

            }
        }
        public ushort[] ReadUshort_ReadOnly(ushort ushortAdd, ushort length)
        {
            //return master.ReadInputRegisters(ushortAdd, length);
            return master.ReadInputRegisters(1, ushortAdd, length);
        }
        public ushort[] ReadUshort_RW(ushort ushortAdd, ushort length)
        {
            return master.ReadHoldingRegisters(1, ushortAdd, length);
        }
        public float[] ReadFloat_ReadOnly(ushort floatAdd, ushort length)
        {
            var arr = master.ReadInputRegisters(1, floatAdd, (ushort)(length * 2));
            List<float> list = new List<float>();
            for (int i = 0; i < arr.Length; i += 2)
            {
                var f = ModbusUtility.GetSingle(arr[i], arr[i + 1]);
                list.Add(f);
            }
            return list.ToArray();
        }
        public float[] ReadFloat_RW(ushort floatAdd, ushort length)
        {
            var arr = master.ReadHoldingRegisters(1, floatAdd, (ushort)(length * 2));
            List<float> list = new List<float>();
            for (int i = 0; i < arr.Length; i += 2)
            {
                var f = ModbusUtility.GetSingle(arr[i], arr[i + 1]);
                list.Add(f);
            }
            return list.ToArray();
        }
        public bool WriteUshort(ushort add, ushort[] data)
        {
            try
            {
                master.WriteMultipleRegisters(1, add, data);
            }
            catch (Exception e)
            {
                return false;
            }
            return true;
        }
        public bool WriteFloat(ushort add, float[] fdata)
        {
            List<ushort> list = new List<ushort>();
            try
            {
                foreach (var item in fdata)
                {
                    byte[] bytes = BitConverter.GetBytes(item);
                    ushort upper = (ushort)BitConverter.ToInt16(bytes, 0);
                    ushort lower = (ushort)BitConverter.ToInt16(bytes, 2);
                    list.Add(lower);
                    list.Add(upper);
                }
                master.WriteMultipleRegisters(1, add, list.ToArray());
            }
            catch (Exception e)
            {

                return false;
            }
            return true;
        }
        /// <summary>
        /// 写入货叉高度，需要写入13，14点位，按照WriteFloat方法发现写入数据写反了，需要upper在前，lower在后才是正确写入数据
        /// </summary>
        /// <param name="add"></param>
        /// <param name="fdata"></param>
        /// <returns></returns>
        public bool WriteFloat01(ushort add, float[] fdata)
        {
            List<ushort> list = new List<ushort>();
            try
            {
                foreach (var item in fdata)
                {
                    byte[] bytes = BitConverter.GetBytes(item);
                    ushort upper = (ushort)BitConverter.ToInt16(bytes, 0);
                    ushort lower = (ushort)BitConverter.ToInt16(bytes, 2);
                    //原先是lower在前，现该upper在前
                    list.Add(upper);
                    list.Add(lower);
                }
                master.WriteMultipleRegisters(1, add, list.ToArray());
            }
            catch (Exception ex)
            {

                return false;
            }
            return true;
        }
        public bool WriteSingleCoil(ushort add, bool value)
        {
            try
            {
                master.WriteSingleCoil(1, add, value);
            }
            catch (Exception ex)
            {

                return false;
            }
            return true;
        }
        public bool WriteMultipleCoilsAsync(ushort add, bool value)
        {
            try
            {
                master.WriteMultipleCoilsAsync(1, add, new bool[] { value, false });
            }
            catch (Exception ex)
            {

                return false;
            }
            return true;
        }
        public bool IsConnnect()
        {
            try
            {
                return (client?.Connected) ?? false;
            }
            catch (Exception ex)
            {
                return false;
            }
        }
    }
}
