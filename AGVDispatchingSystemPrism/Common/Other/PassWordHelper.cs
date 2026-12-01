using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Windows;

namespace AGVDispatchingSystemPrism.Common
{
    /// <summary>
    /// PasswordBox 附加属性助手（登录/改密界面用）。
    /// WPF 的 PasswordBox.Password 不是依赖属性、无法直接绑定到 ViewModel，
    /// 这里借助两个附加属性（Attach、Password）在 PasswordBox 与 ViewModel 之间做双向同步：
    /// 界面设置 Attach="True" 后，Password 会随输入实时写回 ViewModel 的绑定源。
    /// </summary>
    public class PassWordHelper
    {
        /// <summary>
        /// 附加属性 Password：把 PasswordBox 的密码暴露为可绑定的依赖属性。
        /// 值变化时回写到 PasswordBox.Password（由 isUpdate 防止循环触发）。
        /// </summary>
        public static readonly DependencyProperty PasswordProperty = DependencyProperty.RegisterAttached("Password", typeof(string),
            typeof(PassWordHelper), new PropertyMetadata("", new PropertyChangedCallback(OnPropertyChanged)));

        /// <summary>
        /// 读取附加属性 Password 的值（密码字符串）。
        /// </summary>
        /// <param name="d">目标控件（PasswordBox）</param>
        /// <returns>已保存的密码字符串</returns>
        public static string GetPassword(DependencyObject d)
        {
            return d.GetValue(PasswordProperty).ToString();
        }

        /// <summary>
        /// 设置附加属性 Password 的值。
        /// </summary>
        /// <param name="d">目标控件（PasswordBox）</param>
        /// <param name="value">密码字符串</param>
        public static void SetPassword(DependencyObject d, string value)
        {
            d.SetValue(PasswordProperty, value);
        }

        /// <summary>
        /// Password 附加属性变化回调：把新值同步到 PasswordBox.Password。
        /// 先解绑 PasswordChanged 再赋值，避免设置时反向触发导致死循环。
        /// </summary>
        private static void OnPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            PasswordBox passwordBox = d as PasswordBox;
            passwordBox.PasswordChanged -= PasswordBox_PasswordChanged;
            if (!isUpdate) passwordBox.Password = e.NewValue?.ToString();
            passwordBox.PasswordChanged += PasswordBox_PasswordChanged;
        }


        /// <summary>
        /// 附加属性 Attach：开关式附加属性，设置后即开始监听 PasswordBox 的密码变化。
        /// </summary>
        public static readonly DependencyProperty AttachProperty = DependencyProperty.RegisterAttached("Attach", typeof(bool),
           typeof(PassWordHelper), new PropertyMetadata(default(bool), new PropertyChangedCallback(OnAttached)));

        /// <summary>
        /// Attach 属性变化回调：订阅 PasswordBox.PasswordChanged，使输入能实时回写。
        /// </summary>
        private static void OnAttached(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            PasswordBox passwordBox = d as PasswordBox;
            passwordBox.PasswordChanged += PasswordBox_PasswordChanged;
        }
        /// <summary>
        /// 标记当前是否正由"控件→ViewModel"方向同步，用于阻断反向赋值引发的递归。
        /// </summary>
        static bool isUpdate = false;
        /// <summary>
        /// PasswordBox 密码改变事件：把控件里输入的密码写回附加属性 Password（即绑定源）。
        /// 期间置 isUpdate=true，避免 OnPropertyChanged 又把值写回控件。
        /// </summary>
        private static void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            PasswordBox passwordBox = sender as PasswordBox;
            isUpdate = true;
            SetPassword(passwordBox, passwordBox.Password);
            isUpdate = false;
        }

        /// <summary>
        /// 读取附加属性 Attach 的值，解析失败时返回 false。
        /// </summary>
        /// <param name="d">目标控件</param>
        /// <returns>是否已附加监听</returns>
        public static bool GetAttach(DependencyObject d)
        {
            if (bool.TryParse(d.GetValue(AttachProperty).ToString(), out bool b))
            {
                return b;
            }
            return false;
        }

        /// <summary>
        /// 设置附加属性 Attach 的值。
        /// </summary>
        /// <param name="d">目标控件</param>
        /// <param name="value">是否附加</param>
        public static void SetAttach(DependencyObject d, bool value)
        {
            d.SetValue(AttachProperty, value);
        }
    }
}
