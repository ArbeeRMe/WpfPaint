using System;
using System.IO;
using System.Collections.Generic;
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
using Microsoft.Win32;
using System.Windows.Ink;
using System.Xml.Serialization;
using System.Windows.Forms;

namespace WpfPaint
{
    /// <summary>
    /// Логика взаимодействия для MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            ApplyDefaultAttributes();
        }

        private void ApplyDefaultAttributes()
        {
            inkCanvas.DefaultDrawingAttributes = new DrawingAttributes
            {
                Color = Colors.Black,
                Width = 5,
                Height = 5,
                StylusTip = StylusTip.Ellipse
            };
        }



        private void OnModeChanged(object sender, RoutedEventArgs e) {
            if (!(sender is System.Windows.Controls.RadioButton rb) || inkCanvas is null) return;
            switch (rb.Tag)
            {
                case "Ink":
                    inkCanvas.EditingMode = InkCanvasEditingMode.Ink;
                    break;
                case "EraseByPoint":
                    inkCanvas.EditingMode = InkCanvasEditingMode.EraseByPoint;
                    break;
                case "Select":
                    inkCanvas.EditingMode = InkCanvasEditingMode.Select;
                    break;
                default: inkCanvas.EditingMode = InkCanvasEditingMode.Ink; break;
            }

        }

        private void OnColorChanged(object sender, SelectionChangedEventArgs e) {
            if (!(cmdColor.SelectedItem is ComboBoxItem item)) return;
            if (inkCanvas is null) return;

            var colorName = item.Tag?.ToString() ?? "Black";
            var color = (Color)ColorConverter.ConvertFromString(colorName);
            var attr = (DrawingAttributes)inkCanvas.DefaultDrawingAttributes.Clone();
            attr.Color = color;
            inkCanvas.DefaultDrawingAttributes = attr;
        }

        private void OnPickColor(object sender, RoutedEventArgs e)
        {
            if (inkCanvas is null) return;
            using (var dlg = new System.Windows.Forms.ColorDialog
            {
                FullOpen = true,
            })
            {
                if (dlg.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;
                var c = dlg.Color;
                var wpfColor = Color.FromRgb(c.R, c.G, c.B);

                var attrs = inkCanvas.DefaultDrawingAttributes.Clone();
                attrs.Color = wpfColor;
                inkCanvas.DefaultDrawingAttributes = attrs;

                rectColorPreview.Fill = new SolidColorBrush(wpfColor);
            }
        }

        private void OnThicknessChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (inkCanvas is null) return;
            var thickness = Math.Round(e.NewValue);
            lblThickness.Content = thickness.ToString();

            var attrs = inkCanvas.DefaultDrawingAttributes.Clone();
            attrs.Width = thickness;
            attrs.Height = thickness;
            inkCanvas.DefaultDrawingAttributes = attrs;
        }

        private void OnHighlighterChanged(object sender, RoutedEventArgs e)
        {
            if (inkCanvas is null) return;
            var attrs = inkCanvas.DefaultDrawingAttributes.Clone();
            attrs.IsHighlighter = chkHighLighter.IsChecked == true;

            if (attrs.IsHighlighter)
            {
                attrs.Width = 20;
                attrs.Height = 8;
                attrs.StylusTip = StylusTip.Rectangle;

                attrs.Color = Color.FromArgb(120, attrs.Color.R, attrs.Color.G, attrs.Color.B);
            }
            else
            {
                attrs.Width = sldThickness.Value;
                attrs.Height = sldThickness.Value;
                attrs.StylusTip = StylusTip.Ellipse;
            }

            inkCanvas.DefaultDrawingAttributes = attrs;
        }


        private void OnClear(object sender, RoutedEventArgs e)
        {
            var result = System.Windows.MessageBox.Show("Очистить холст? Это действие необратимо.", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes) {
                inkCanvas.Strokes.Clear();
            }
        }

        private void OnUndo(object sender, RoutedEventArgs e)
        {
            var strokes = inkCanvas.Strokes;
            if (strokes.Count ==  0) return;

            strokes.RemoveAt(strokes.Count - 1);
        }

        private void OnSave(object sender, RoutedEventArgs e)
        {
            var dlg = new Microsoft.Win32.SaveFileDialog { 
                Filter = "PNG Image (*png)|*.png",
                FileName = "drawing.png"
            };

            if(dlg.ShowDialog() != true) return;

            var width = (int)inkCanvas.ActualWidth;
            var height = (int)inkCanvas.ActualHeight;
            var renderBitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);

            var visual = new DrawingVisual();
            using (var ctx = visual.RenderOpen())
            {
                ctx.DrawRectangle(Brushes.White, null, new Rect(0, 0, width, height));
                renderBitmap.Render(visual);
                renderBitmap.Render(inkCanvas);

                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(renderBitmap));

                using (var stream = File.OpenWrite(dlg.FileName))
                {
                    encoder.Save(stream);
                }

                System.Windows.MessageBox.Show($"Сохранено: {dlg.FileName}", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void OnOpenImage(object sender, RoutedEventArgs e)
        {
            var dlg = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "Images|*.png;*.jpg;*.jpeg;*.bmp;*.gif"
            };

            if (dlg.ShowDialog() != true) { return; }

            var bitmap = new BitmapImage(new Uri(dlg.FileName));
            bgImage.Source = bitmap;

            bgImage.Width = inkCanvas.ActualWidth;
            bgImage.Height = inkCanvas.ActualHeight;
        }

        private readonly Stack<Stroke> _undoStack = new Stack<Stroke>();
        private readonly Stack<Stroke> _redoStack = new Stack<Stroke>();

        private void OnStrokeChanged(object sender, StrokeCollectionChangedEventArgs e)
        {
            foreach (var stroke in e.Added)
                _undoStack.Push(stroke);

            if (e.Added.Count > 0)
                _redoStack.Clear();
        }

        private void OnUndoClick(object sender, RoutedEventArgs e)
        {
            if (_undoStack.Count == 0) return;
            var stroke = _undoStack.Pop();
            _redoStack.Push(stroke);

            inkCanvas.Strokes.StrokesChanged -= OnStrokeChanged;
            inkCanvas.Strokes.Remove(stroke);
            inkCanvas.Strokes.StrokesChanged += OnStrokeChanged;
        }


    }
}
