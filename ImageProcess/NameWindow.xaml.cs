using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using static System.Net.Mime.MediaTypeNames;

namespace ImageProcess
{
    /// <summary>
    /// NameWindow.xaml 的交互逻辑
    /// </summary>
    public partial class NameWindow : Window
    {

        public ObservableCollection<MarkInfo> markInfos { private get; set; }

        public string CheckPointName { get; private set; }

        public NameWindow()
        {
            InitializeComponent();
        }

        private void enter_Click(object sender, RoutedEventArgs e)
        {
            string text = CheckName.Text;
            if (string.IsNullOrWhiteSpace(text))
            {
                MessageBox.Show("请输入名称", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            if (IsTextExists(text))
            {
                MessageBox.Show($"名称 '{text}' 已存在，请使用其他名称", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            CheckPointName = text;
            this.DialogResult = true;
            Close();
        }

        private void cancel_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            Close();

        }

        private bool IsTextExists(string text)
        {
            return markInfos.Any(mark => mark.Text == text);
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            CheckName.Focus();
        }
    }
}
