using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media;

namespace ImageProcess.bean
{
    public class Config
    {
        /// <summary>
        /// 标记半径
        /// </summary>
        public double MarkSize { get; set; }
        /// <summary>
        /// 字体大小
        /// </summary>
        public double FontSize { get; set; }
        /// <summary>
        /// 透明度
        /// </summary>
        public double Transparency { get; set; }
        /// <summary>
        /// 标记填充色
        /// </summary>
        public Color MarkFillColor { get; set; }
        /// <summary>
        /// 标记边框色
        /// </summary>
        public Color MarkBorderColor { get; set; }
        /// <summary>
        /// 标记文本色
        /// </summary>
        public Color MarkTextColor { get; set; }

        /// <summary>
        /// 所有点集
        /// </summary>
        public Collection<MarkInfo> MarkInfoList { get; set; }

    }
}
