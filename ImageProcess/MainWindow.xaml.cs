using ImageProcess.bean;
using ImageProcess.utils;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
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
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Xml.Linq;
using static System.Net.Mime.MediaTypeNames;

namespace ImageProcess
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private ObservableCollection<MarkInfo> markInfos = new ObservableCollection<MarkInfo>();
        private string currentInput = "";
        private bool isDragging = false;
        private FrameworkElement draggedElement;
        private Point dragStartPoint;
        private double originalWidth = 0;
        private double originalHeight = 0;
        private double originalDpiX = 0;
        private double originalDpiY = 0;

        public MainWindow()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            CoordinatesGrid.ItemsSource = markInfos;
        }

        private void OpenImage_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog
            {
                Filter = "图片文件|*.jpg;*.jpeg;*.png;*.bmp|配置文件|*.json"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                addFile(openFileDialog.FileName);
            }
        }

        private void addFile(string fileName)
        {
            if (fileName.EndsWith(".json"))
            {
                if (MainImage.Source == null)
                {
                    MessageBox.Show("请先打开一张图片", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                try
                {
                    string content = File.ReadAllText(fileName);
                    AddConfig(JsonUtils.Deserialize<Config>(content));
                }
                catch (Exception ex)
                {
                    MessageBox.Show("打开配置文件失败", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            else
            {
                if (null != MainImage.Source)
                {
                    if (MessageBoxResult.OK == MessageBox.Show($"确定要更换文件吗？", "提示", MessageBoxButton.OKCancel, MessageBoxImage.Question))
                    {
                        addImage(fileName);
                    }
                }
                else
                {
                    addImage(fileName);
                }
            }
        }

        private void addImage(string path)
        {
            try
            {
                BitmapImage bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.UriSource = new Uri(path);
                bitmap.EndInit();

                MainImage.Source = bitmap;
                originalWidth = bitmap.PixelWidth;
                originalHeight = bitmap.PixelHeight;
                originalDpiX = bitmap.DpiX;
                originalDpiY = bitmap.DpiY;

                MarkCanvas.Width = bitmap.PixelWidth;
                MarkCanvas.Height = bitmap.PixelHeight;

                MarkBorderxCanvas.Width = bitmap.PixelWidth;
                MarkBorderxCanvas.Height = bitmap.PixelHeight;

                ClearMarks();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"无法加载图片: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void AddConfig(Config config)
        {
            markSize.Value = config.MarkSize;
            fontSize.Value = config.FontSize;
            transparency.Value = config.Transparency;
            markFillColor.Fill = new SolidColorBrush(config.MarkFillColor);
            markBorderColor.Fill = new SolidColorBrush(config.MarkBorderColor);
            markTextColor.Fill = new SolidColorBrush(config.MarkTextColor);

            ClearMarks();

            foreach (MarkInfo mark in config.MarkInfoList)
            {
                AddMark(mark.Text, mark.X, mark.Y);
            }
        }

        private void addMark_Click(object sender, RoutedEventArgs e)
        {
            if (MainImage.Source == null)
            {
                MessageBox.Show("请先打开一张图片", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            NameWindow nameWindow = new NameWindow()
            {
                markInfos = markInfos,
            };
            nameWindow.Owner = this;
            if (nameWindow.ShowDialog() == true)
            {
                AddMark(nameWindow.CheckPointName);
            }
        }

        private void AddMark(string text)
        {
            if (MainImage.Source == null) return;

            // 计算图片中心位置（考虑滚动位置）
            double centerX = MarkCanvas.ActualWidth / 2;
            double centerY = MarkCanvas.ActualHeight / 2;

            AddMark(text, centerX, centerY);
        }

        private void AddMark(string text, double x, double y)
        {
            string id = Guid.NewGuid().ToString();
            Brush brushFill = markFillColor.Fill.Clone();
            Brush brushBorder = markBorderColor.Fill.Clone();
            Brush brushText = markTextColor.Fill.Clone();

            // 创建标记元素
            Ellipse ellipse = new Ellipse
            {
                Width = markSize.Value * 2,
                Height = markSize.Value * 2,
                Fill = brushFill,
                Stroke = brushBorder,
                StrokeThickness = 2,
                Tag = id
            };

            TextBlock textBlock = new TextBlock
            {
                Text = text,
                FontSize = fontSize.Value,
                Foreground = brushText,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Tag = id
            };

            Grid grid = new Grid
            {
                Tag = id,
                RenderTransform = new TranslateTransform(),
                Opacity = transparency.Value / 100.0
            };
            grid.Children.Add(ellipse);
            grid.Children.Add(textBlock);

            //限制范围
            double w = MarkCanvas.Width - markSize.Value;
            double h = MarkCanvas.Height - markSize.Value;
            x = Math.Min(x, w);
            y = Math.Min(y, h);
            x = Math.Max(x, 0);
            y = Math.Max(y, 0);

            // 设置位置
            Canvas.SetLeft(grid, x - markSize.Value / 2);
            Canvas.SetTop(grid, y - markSize.Value / 2);

            // 添加拖动事件
            grid.MouseLeftButtonDown += Mark_MouseLeftButtonDown;
            grid.MouseRightButtonDown += Grid_MouseRightButtonDown;
            grid.MouseMove += Mark_MouseMove;
            grid.MouseLeftButtonUp += Mark_MouseLeftButtonUp;

            MarkCanvas.Children.Add(grid);

            // 添加到数据集合
            markInfos.Add(new MarkInfo
            {
                Id = id,
                Text = text,
                X = x,
                Y = y
            });

            //MarkCountText.Text = $"{markInfos.Count}/无限制";
        }

        private void Grid_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement element)
            {
                e.Handled = true;
                if (element != null)
                {
                    string id = (string)element.Tag;
                    MarkInfo foundMark = markInfos.FirstOrDefault(mark => mark.Id == id);
                    if (null != foundMark)
                    {
                        if (MessageBoxResult.OK == MessageBox.Show($"确定要删除 '{foundMark.Text}'吗？", "提示", MessageBoxButton.OKCancel, MessageBoxImage.Question))
                        {
                            markInfos.Remove(foundMark);

                            MarkCanvas.Children.Remove(element);
                        }
                    }
                }
            }
        }

        private void Mark_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement element)
            {
                isDragging = true;
                draggedElement = element;
                dragStartPoint = e.GetPosition(MarkCanvas);
                element.CaptureMouse();
                e.Handled = true;
            }
        }

        private void Mark_MouseMove(object sender, MouseEventArgs e)
        {
            if (isDragging && draggedElement != null)
            {
                Point currentPoint = e.GetPosition(MarkCanvas);
                var transform = (TranslateTransform)draggedElement.RenderTransform;

                double w = draggedElement.ActualWidth;
                double h = draggedElement.ActualHeight;

                double newX = currentPoint.X - dragStartPoint.X;
                double newY = currentPoint.Y - dragStartPoint.Y;

                double targetX = Canvas.GetLeft(draggedElement) + newX;
                double targetY = Canvas.GetTop(draggedElement) + newY;

                //约束不能超出图片位置
                targetX = Math.Max(targetX, 0);
                targetX = Math.Min(targetX, originalWidth - w);

                targetY = Math.Max(targetY, 0);
                targetY = Math.Min(targetY, originalHeight - h);

                // 更新位置
                Canvas.SetLeft(draggedElement, targetX);
                Canvas.SetTop(draggedElement, targetY);

                // 更新数据
                string id = (string)draggedElement.Tag;
                foreach (var mark in markInfos)
                {
                    if (mark.Id == id)
                    {
                        mark.X = targetX + w / 2;
                        mark.Y = targetY + h / 2;
                        break;
                    }
                }

                dragStartPoint = currentPoint;
                e.Handled = true;
            }
        }

        private void Mark_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (isDragging)
            {
                isDragging = false;
                if (draggedElement != null)
                {
                    draggedElement.ReleaseMouseCapture();
                    draggedElement = null;
                }
                e.Handled = true;
            }
        }

        private void ClearMarks()
        {
            markInfos.Clear();
            MarkCanvas.Children.Clear();
            currentInput = "";
        }

        private void SaveImage_Click(object sender, RoutedEventArgs e)
        {
            if (MainImage.Source == null)
            {
                MessageBox.Show("请先打开一张图片", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            string time = DateTime.Now.ToString("yyyyMMddHHmmss");
            SaveFileDialog saveFileDialog = new SaveFileDialog
            {
                Filter = "PNG 图片|*.png|JPEG 图片|*.jpg|BMP 图片|*.bmp",
                FileName = time + ".png"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                try
                {
                    // 创建与原始图片相同大小的RenderTargetBitmap
                    RenderTargetBitmap renderTarget = new RenderTargetBitmap(
                        (int)originalWidth, (int)originalHeight, originalDpiX, originalDpiY, PixelFormats.Pbgra32);

                    // 绘制原始图片
                    DrawingVisual drawingVisual = new DrawingVisual();
                    using (DrawingContext context = drawingVisual.RenderOpen())
                    {
                        // 绘制原始图片（保持原始大小）
                        context.DrawImage((BitmapSource)MainImage.Source, new Rect(0, 0, originalWidth, originalHeight));

                        // 计算缩放比例（从显示大小到原始大小）
                        double scaleX = originalWidth / MainImage.ActualWidth;
                        double scaleY = originalHeight / MainImage.ActualHeight;

                        Brush brushFill = markFillColor.Fill.Clone();
                        brushFill.Opacity = transparency.Value / 100.0;
                        Brush brushBorder = markBorderColor.Fill.Clone();
                        brushBorder.Opacity = transparency.Value / 100.0;
                        Brush brushText = markTextColor.Fill.Clone();
                        brushText.Opacity = transparency.Value / 100.0;

                        // 绘制所有标记
                        foreach (var mark in markInfos)
                        {
                            double centerX = mark.X * scaleX;
                            double centerY = mark.Y * scaleY;
                            double radius = markSize.Value * Math.Min(scaleX, scaleY);

                            // 绘制圆圈
                            context.DrawEllipse(
                                brushFill,
                                new Pen(brushBorder, 2 * Math.Min(scaleX, scaleY)),
                                new Point(centerX, centerY),
                                radius, radius);

                            // 绘制文本
                            FormattedText formattedText = new FormattedText(
                                mark.Text,
                                System.Globalization.CultureInfo.CurrentCulture,
                                FlowDirection.LeftToRight,
                                new Typeface("Arial"),
                                fontSize.Value * Math.Min(scaleX, scaleY),
                                brushText);

                            context.DrawText(
                                formattedText,
                                new Point(
                                    centerX - formattedText.Width / 2,
                                    centerY - formattedText.Height / 2));
                        }
                    }

                    renderTarget.Render(drawingVisual);

                    // 根据选择的文件类型保存
                    BitmapEncoder encoder = null;
                    string extension = System.IO.Path.GetExtension(saveFileDialog.FileName).ToLower();

                    switch (extension)
                    {
                        case ".jpg":
                        case ".jpeg":
                            encoder = new JpegBitmapEncoder();
                            break;
                        case ".bmp":
                            encoder = new BmpBitmapEncoder();
                            break;
                        default:
                            encoder = new PngBitmapEncoder();
                            break;
                    }

                    encoder.Frames.Add(BitmapFrame.Create(renderTarget));

                    using (FileStream stream = new FileStream(saveFileDialog.FileName, FileMode.Create))
                    {
                        encoder.Save(stream);
                    }

                    // 准备保存点信息
                    SaveCoordinatesToFile(saveFileDialog.FileName, markInfos);

                    MessageBox.Show("保存成功!", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"保存图片时出错: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        // 辅助方法：保存坐标到文件
        private void SaveCoordinatesToFile(string imagePath, IEnumerable<MarkInfo> marks)
        {
            try
            {
                string directory = System.IO.Path.GetDirectoryName(imagePath);
                string fileName = System.IO.Path.GetFileNameWithoutExtension(imagePath);
                string coordinatesPath = System.IO.Path.Combine(directory, $"{fileName}_coordinates.csv");
                string configPath = System.IO.Path.Combine(directory, $"{fileName}_config.json");

                using (StreamWriter writer = new StreamWriter(coordinatesPath))
                {
                    // 写入CSV头
                    writer.WriteLine("Name,X,Y,ImageWidth,ImageHeight");

                    // 写入每个标记的坐标
                    foreach (var mark in marks)
                    {
                        writer.WriteLine($"{mark.Text},{mark.X:F2},{mark.Y:F2},{originalWidth},{originalHeight}");
                    }
                }

                using (StreamWriter writer = new StreamWriter(configPath))
                {
                    Config config = new Config();
                    config.MarkSize = markSize.Value;
                    config.FontSize = fontSize.Value;
                    config.Transparency = transparency.Value;
                    SolidColorBrush s1 = (SolidColorBrush)markFillColor.Fill.Clone();
                    config.MarkFillColor = s1.Color;
                    SolidColorBrush s2 = (SolidColorBrush)markBorderColor.Fill.Clone();
                    config.MarkBorderColor = s2.Color;
                    SolidColorBrush s3 = (SolidColorBrush)markTextColor.Fill.Clone();
                    config.MarkTextColor = s3.Color;
                    config.MarkInfoList = markInfos;
                    // 写配置文件
                    writer.Write(JsonUtils.Serialize(config));

                }
            }
            catch (Exception ex)
            {
                // 坐标文件保存失败不影响主流程
                Debug.WriteLine($"坐标文件保存失败: {ex.Message}");
            }
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (MessageBoxResult.OK != MessageBox.Show($"确定要关闭软件吗？", "提示", MessageBoxButton.OKCancel, MessageBoxImage.Question))
            {
                e.Cancel = true;
            }
        }

        private void markSize_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (null == MarkCanvas)
            {
                return;
            }
            foreach (UIElement ui in MarkCanvas.Children)
            {
                if (ui is Grid grid) // 检查是否是 Grid
                {
                    foreach (UIElement child in grid.Children)
                    {
                        if (child is Ellipse ellipse)
                        {
                            // 修改 Ellipse 的大小
                            ellipse.Width = e.NewValue * 2;  // 设置新的宽度
                            ellipse.Height = e.NewValue * 2; // 设置新的高度
                        }
                    }
                }
            }
        }

        private void fontSize_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (null == MarkCanvas)
            {
                return;
            }
            foreach (UIElement ui in MarkCanvas.Children)
            {
                if (ui is Grid grid) // 检查是否是 Grid
                {
                    foreach (UIElement child in grid.Children)
                    {
                        if (child is TextBlock textBlock)
                        {
                            // 修改 TextBlock 的字体大小
                            textBlock.FontSize = e.NewValue; // 设置新的字体大小
                        }
                    }
                }
            }
        }

        private void transparency_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (null == MarkCanvas)
            {
                return;
            }
            foreach (UIElement ui in MarkCanvas.Children)
            {
                if (ui is Grid grid) // 检查是否是 Grid
                {
                    ui.Opacity = e.NewValue / 100.0;
                }
            }
        }

        private void SaveCommand_Executed(object sender, ExecutedRoutedEventArgs e)
        {
            SaveImage_Click(null, null);
        }

        private void OpenCommand_Executed(object sender, ExecutedRoutedEventArgs e)
        {
            OpenImage_Click(null, null);
        }

        private void AddCommand_Executed(object sender, ExecutedRoutedEventArgs e)
        {
            addMark_Click(null, null);
        }

        private void markFillColor_MouseDown(object sender, MouseButtonEventArgs e)
        {
            Brush brush = openColor();
            if (null != brush)
            {
                markFillColor.Fill = brush;

                if (null == MarkCanvas)
                {
                    return;
                }
                foreach (UIElement ui in MarkCanvas.Children)
                {
                    if (ui is Grid grid) // 检查是否是 Grid
                    {
                        foreach (UIElement child in grid.Children)
                        {
                            if (child is Ellipse ellipse)
                            {
                                ellipse.Fill = brush;
                            }
                        }
                    }
                }
            }
        }

        private void markBorderColor_MouseDown(object sender, MouseButtonEventArgs e)
        {
            Brush brush = openColor();
            if (null != brush)
            {
                markBorderColor.Fill = brush;

                if (null == MarkCanvas)
                {
                    return;
                }
                foreach (UIElement ui in MarkCanvas.Children)
                {
                    if (ui is Grid grid) // 检查是否是 Grid
                    {
                        foreach (UIElement child in grid.Children)
                        {
                            if (child is Ellipse ellipse)
                            {
                                ellipse.Stroke = brush;
                            }
                        }
                    }
                }
            }
        }

        private void markTextColor_MouseDown(object sender, MouseButtonEventArgs e)
        {
            Brush brush = openColor();
            if (null != brush)
            {
                markTextColor.Fill = brush;

                if (null == MarkCanvas)
                {
                    return;
                }
                foreach (UIElement ui in MarkCanvas.Children)
                {
                    if (ui is Grid grid) // 检查是否是 Grid
                    {
                        foreach (UIElement child in grid.Children)
                        {
                            if (child is TextBlock textBlock)
                            {
                                textBlock.Foreground = brush;
                            }
                        }
                    }
                }
            }
        }

        private Brush openColor()
        {
            var colorDialog = new System.Windows.Forms.ColorDialog();
            if (colorDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                SolidColorBrush wpfBrush = new SolidColorBrush(Color.FromArgb(
                   colorDialog.Color.A,  // Alpha (透明度)
                   colorDialog.Color.R,  // 红色
                   colorDialog.Color.G,  // 绿色
                   colorDialog.Color.B   // 蓝色
               ));
                return wpfBrush;
            }
            return null;
        }

        private void ImageContainer_Drop(object sender, DragEventArgs e)
        {
            // 检查是否有文件被拖入
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                // 获取所有拖入的文件路径
                string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (files.Length != 1)
                {
                    MessageBox.Show("不支持多文件操作！", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
                string file = files[0];
                // 定义允许的文件扩展名
                string[] allowedExtensions = { ".jpg", ".jpeg", ".png", ".bmp", ".json" };
                // 筛选符合条件的文件
                if (!allowedExtensions.Contains(System.IO.Path.GetExtension(file).ToLowerInvariant()))
                {
                    MessageBox.Show($"仅支持以下类型文件：{string.Join(",", allowedExtensions)}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                addFile(file);
            }
        }
    }
}
