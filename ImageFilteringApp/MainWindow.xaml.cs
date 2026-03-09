using Microsoft.Win32;
using System;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace ImageFilteringApp
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        WriteableBitmap originalImage;
        WriteableBitmap currentImage;


        Dictionary<string, byte[]> filters;


        int draggedPointIndex = -1;
        bool isDragging = false;

        List<Point> controlPoints = new List<Point>();

        int brightnessValue = 33;
        double contrastValue = 1.33;
        double gamma = 0.33;
        public MainWindow()
        {
            InitializeComponent();
            filters = new Dictionary<string, byte[]>();
            SavedFiltersList.SelectionChanged += ApplySavedFilter_Click;
            //DrawIdentityGraph();
        }


        double[,] boxBlurKernel =
            {
                {1, 1, 1},
                {1, 1, 1},
                {1, 1, 1}
            };

        double kernelDivisor = 9.0;

        double[,] gaussianKernel =
        {
            {0, 1, 0},
            {1, 4, 1},
            {0, 1, 0}
        };

        double gaussianDivisor = 8.0;

        double[,] SharpenKernel =
{
            {-1, -1, -1},
            {-1, 9, -1},
            {-1, -1, -1}
        };

        double SharpenDivisor = 1.0;

        double[,] Edge_Horizontal_Kernel =
{
            {0, -1, 0},
            {0, 1, 0},
            {0, 0, 0}
        };

        double Edge_Horizontal_Divisor = 1.0;


        double[,] Emboss_Kernel =
{
            {-1, 0, 1},
            {-1, 1, 1},
            {-1, 0, 1}
        };

        double Emboss_Divisor = 1.0;


        private void DrawIdentityGraph()
        {
            FilterEditor.Children.Clear();

            Polyline line = new Polyline();
            line.Stroke = Brushes.Black;
            line.StrokeThickness = 2;

            line.Points.Add(new Point(0, 255));
            line.Points.Add(new Point(255, 0));

            FilterEditor.Children.Add(line);
        }




        private void LoadImage_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Filter = "Image Files|*.bmp;*.jpg;*.jpeg;*.png";

            controlPoints.Clear();
            DrawIdentityGraph();

            if (dialog.ShowDialog() == true)
            {
                BitmapImage bitmap = new BitmapImage(new Uri(dialog.FileName));

                originalImage = new WriteableBitmap(bitmap);
                currentImage = new WriteableBitmap(bitmap);

                OriginalImage.Source = originalImage;
                FilteredImage.Source = currentImage;
            }
        }

        private void SaveImage_Click(object sender, RoutedEventArgs e)
        {
            if (currentImage == null) return;


            SaveFileDialog save = new SaveFileDialog();
            save.Title = "Save picture as ";
            save.Filter = "Image Files(*.jpg; *.jpeg; *.gif; *.bmp)|*.jpg; *.jpeg; *.gif; *.bmp";

                if (save.ShowDialog() == true)
                {
                    JpegBitmapEncoder jpg = new JpegBitmapEncoder();
                    jpg.Frames.Add(BitmapFrame.Create(currentImage));
                    using (Stream stm = File.Create(save.FileName))
                    {
                        jpg.Save(stm);
                    }
                }
            
        }

        private void Exit_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void Invert_Click(object sender, RoutedEventArgs e)
        {
            if (currentImage == null) return;


            GraphFilter("invert");
            

            int width = currentImage.PixelWidth;
            int height = currentImage.PixelHeight;

            int stride = width * 4;

            byte[] pixels = new byte[height * stride];

            currentImage.CopyPixels(pixels, stride, 0);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int index = y * stride + x * 4;

                    pixels[index] = (byte)(255 - pixels[index]);
                    pixels[index + 1] = (byte)(255 - pixels[index + 1]);
                    pixels[index + 2] = (byte)(255 - pixels[index + 2]);
                }
            }

            currentImage.WritePixels( new Int32Rect(0, 0, width, height), pixels, stride, 0);

            FilteredImage.Source = currentImage;

        }

        private void Brightness_Click(object sender, RoutedEventArgs e)
        {
            if (currentImage == null) return;


            GraphFilter("brightness");

            int width = currentImage.PixelWidth;
            int height = currentImage.PixelHeight;
            int stride = width * 4;

            byte[] pixels = new byte[height * stride];
            currentImage.CopyPixels(pixels, stride, 0);

            for (int i = 0; i < pixels.Length; i += 4)
            {
                pixels[i] = Clamp(pixels[i] + brightnessValue);
                pixels[i + 1] = Clamp(pixels[i + 1] + brightnessValue);
                pixels[i + 2] = Clamp(pixels[i + 2] + brightnessValue);
            }

            currentImage = new WriteableBitmap(width, height, 96, 96, PixelFormats.Bgra32, null);
            currentImage.WritePixels( new Int32Rect(0, 0, width, height), pixels, stride, 0);

            FilteredImage.Source = currentImage;
        }

        private byte Clamp(int value)
        {
            if (value < 0) return 0;
            if (value > 255) return 255;
            return (byte)value;
        }

        private void Contrast_Click(object sender, RoutedEventArgs e)
        {
            if (currentImage == null) { return; }

            GraphFilter("contrast");


            int width = currentImage.PixelWidth;
            int height = currentImage.PixelHeight;
            int stride = width * 4;

            byte[] pixels = new byte[height * stride];
            currentImage.CopyPixels(pixels, stride, 0);

            for (int i = 0; i < pixels.Length; i += 4)
            {
                pixels[i] = Clamp((int)((pixels[i] - 128) * contrastValue + 128));
                pixels[i + 1] = Clamp((int)((pixels[i + 1] - 128) * contrastValue + 128));
                pixels[i + 2] = Clamp((int)((pixels[i + 2] - 128) * contrastValue + 128));
            }

            currentImage = new WriteableBitmap(width, height, 96, 96, PixelFormats.Bgra32, null);

            currentImage.WritePixels( new Int32Rect(0, 0, width, height), pixels, stride, 0);

            FilteredImage.Source = currentImage;

        }

        private void Gamma_Click(object sender, RoutedEventArgs e)
        {
            if (currentImage == null) { return; }


            int width = currentImage.PixelWidth;
            int height = currentImage.PixelHeight;
            int stride = width * 4;

            byte[] pixels = new byte[height * stride];
            currentImage.CopyPixels(pixels, stride, 0);

            for (int i = 0; i < pixels.Length; i += 4)
            {
                pixels[i] = Clamp((int)(255 * Math.Pow((double)pixels[i] / 255, gamma)));
                pixels[i + 1] = Clamp((int)(255 * Math.Pow((double)pixels[i + 1] / 255, gamma)));
                pixels[i + 2] = Clamp((int)(255 * Math.Pow((double)pixels[i + 2] / 255, gamma)));
            }

            currentImage = new WriteableBitmap(width, height, 96, 96, PixelFormats.Bgra32, null);

            currentImage.WritePixels( new Int32Rect(0, 0, width, height), pixels, stride, 0);

            FilteredImage.Source = currentImage;
        }

        private void ResetImage_Click(object sender, RoutedEventArgs e)
        {
            if (originalImage == null) return;

            currentImage = new WriteableBitmap(originalImage);

            FilteredImage.Source = currentImage;
        }




        private void Convolution(double[,]  kernel, double divisor)
        {
            if (currentImage == null) return;

            DrawIdentityGraph();


            int width = currentImage.PixelWidth;
            int height = currentImage.PixelHeight;
            int stride = width * 4;

            byte[] pixels = new byte[height * stride];
            byte[] resultPixels = new byte[height * stride];

            currentImage.CopyPixels(pixels, stride, 0);




            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    double sumB = 0;
                    double sumG = 0;
                    double sumR = 0;

                    for (int ky = -1; ky <= 1; ky++)
                    {
                        for (int kx = -1; kx <= 1; kx++)
                        {
                            int nx = x + kx;
                            int ny = y + ky;

                            double kernelval = kernel[ky + 1, kx + 1];

                            if (nx >= 0 && nx < width && ny >= 0 && ny < height)
                            {
                                int pixelIndex = ny * stride + nx * 4;

                                sumB += pixels[pixelIndex] * kernelval;
                                sumG += pixels[pixelIndex + 1] * kernelval;
                                sumR += pixels[pixelIndex + 2] * kernelval;
                            }
                        }
                    }

                    int index = y * stride + x * 4;

                    resultPixels[index] = Clamp((int)(sumB / divisor));

                    resultPixels[index + 1] = Clamp((int)(sumG / divisor));
                    resultPixels[index + 2] = Clamp((int)(sumR / divisor));
                    resultPixels[index + 3] = pixels[index + 3];
                }
            }

            currentImage = new WriteableBitmap(width, height, 96, 96, PixelFormats.Bgra32, null);

            currentImage.WritePixels( new Int32Rect(0, 0, width, height), resultPixels, stride, 0);

            FilteredImage.Source = currentImage;
        }










        private void BoxBlur_Click(object sender, RoutedEventArgs e)
        {
            Convolution(boxBlurKernel, kernelDivisor);
        }

        private void GaussianBlur_Click(object sender, RoutedEventArgs e)
        {
            Convolution(gaussianKernel, gaussianDivisor);
        }

        private void Sharpen_Click(object sender, RoutedEventArgs e)
        {
            Convolution(SharpenKernel, SharpenDivisor);
        }

        private void Edge_Horizontal_Click(object sender, RoutedEventArgs e)
        {
            Convolution(Edge_Horizontal_Kernel, Edge_Horizontal_Divisor);
        }

        private void Emboss_Click(object sender, RoutedEventArgs e)
        {
            Convolution(Emboss_Kernel, Emboss_Divisor);
        }


        private void DrawGraph()
        {
            FilterEditor.Children.Clear();

            Polyline line = new Polyline();
            line.Stroke = Brushes.Black;
            line.StrokeThickness = 2;



            foreach (Point p in controlPoints)
            {
                double canvasX = p.X;
                double canvasY = 255 - p.Y;

                line.Points.Add(new Point(canvasX, canvasY));
            }

            FilterEditor.Children.Add(line);

            foreach (Point p in controlPoints)
            {
                double canvasX = p.X;
                double canvasY = 255 - p.Y;

                Ellipse circle = new Ellipse();
                circle.Width = 8;
                circle.Height = 8;
                circle.Fill = Brushes.Red;

                Canvas.SetLeft(circle, canvasX - 4);
                Canvas.SetTop(circle, canvasY - 4);

                FilterEditor.Children.Add(circle);
            }
        }


        private void CustomFunc_Click(object sender, RoutedEventArgs e)
        {
            //DrawIdentityGraph();

            controlPoints.Clear();
            controlPoints.Add(new Point(0, 0));
            controlPoints.Add(new Point(255, 255));

            DrawGraph();
            ApplyCurveFilter();
        }

        private void FilterEditor_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            Point clickPos = e.GetPosition(FilterEditor);

            double x = clickPos.X;
            double y = 255 - clickPos.Y;

            double tolerance = 5;

            for (int i = 0; i < controlPoints.Count; i++)
            {
                double dx = controlPoints[i].X - x;
                double dy = controlPoints[i].Y - y;

                if (Math.Sqrt(dx * dx + dy * dy) < tolerance)
                {
                    draggedPointIndex = i;
                    isDragging = true;
                    FilterEditor.CaptureMouse();
                    return;
                }
            }

            if (x < 0 || x > 255 || y < 0 || y > 255)
                return;



            for (int i = 0; i < controlPoints.Count; i++)
            {
                if (Math.Abs(controlPoints[i].X - x) < tolerance)
                {
                    controlPoints[i] = new Point(controlPoints[i].X, y);
                    DrawGraph();
                    ApplyCurveFilter();
                    return;
                }
            }

            controlPoints.Add(new Point(x, y));
            controlPoints = controlPoints.OrderBy(p => p.X).ToList();

            DrawGraph();
            ApplyCurveFilter();
        }


        byte[] BuildTable(List<Point> points)
        {
            byte[] tab = new byte[256];

            for (int i = 0; i < points.Count - 1; i++)
            {
                int x1 = (int)points[i].X;
                int y1 = (int)points[i].Y;


                int x2 = (int)points[i + 1].X;
                int y2 = (int)points[i + 1].Y;

                for (int x = x1; x <= x2; x++)
                {
                    if (x2 == x1) continue;
                    double t = (double)(x - x1) / (x2 - x1);
                    double y = y1 + t * (y2 - y1);

                    tab[x] = (byte)Math.Clamp((int)y, 0, 255);
                }
            }

            return tab;
        }




        WriteableBitmap CreateFilter(WriteableBitmap bitmap, byte[] lut)
        {
            int width = bitmap.PixelWidth;
            int height = bitmap.PixelHeight;
            int stride = width * 4;

            byte[] pixels = new byte[height * stride];

            bitmap.CopyPixels(pixels, stride, 0);

            for (int i = 0; i < pixels.Length; i += 4)
            {
                pixels[i] = lut[pixels[i]];
                pixels[i + 1] = lut[pixels[i + 1]];
                pixels[i + 2] = lut[pixels[i + 2]];
            }

            WriteableBitmap result = new WriteableBitmap(bitmap);

            result.WritePixels(new Int32Rect(0, 0, width, height), pixels, stride, 0);

            return result;
        }




        void ApplyCurveFilter()
        {
            if (currentImage == null) return;
            if (controlPoints.Count < 2) return;

            byte[] lut = BuildTable(controlPoints);

            currentImage = CreateFilter(currentImage, lut);

            FilteredImage.Source = currentImage;
        }



        private void FilterEditor_MouseMove(object sender, MouseEventArgs e)
        {
            if (!isDragging || draggedPointIndex == -1)
                return;

            Point pos = e.GetPosition(FilterEditor);

            double x = pos.X;
            double y = 255 - pos.Y;

            y = Math.Clamp(y, 0, 255);

            if (draggedPointIndex == 0 || draggedPointIndex == controlPoints.Count - 1)
            {
            
                x = controlPoints[draggedPointIndex].X;
            }
            else
            {
                double left = controlPoints[draggedPointIndex - 1].X + 1;
                double right = controlPoints[draggedPointIndex + 1].X - 1;
                x = Math.Clamp(x, left, right);
            }

            controlPoints[draggedPointIndex] = new Point(x, y);

            DrawGraph();
            ApplyCurveFilter();
        }






        private void FilterEditor_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            isDragging = false;
            draggedPointIndex = -1;
            FilterEditor.ReleaseMouseCapture();

        }




        private void GraphFilter(string name)
        {
            controlPoints.Clear();

            switch (name)
            {

                case "invert":
                    controlPoints.Add(new Point(0, 255));
                    controlPoints.Add(new Point(255, 0));
                    break;

                case "brightness":

                    controlPoints.Add(new Point(0, Math.Clamp(0 + brightnessValue, 0, 255)));
                    controlPoints.Add(new Point(255, Math.Clamp(255 + brightnessValue, 0, 255)));
                    break;

                case "contrast":

                    for (int x = 0; x <= 255; x += 51) // 0,51,102,153,204,255
                    {
                        double y = Math.Clamp((x - 128) * contrastValue + 128, 0, 255);
                        controlPoints.Add(new Point(x, y));
                    }
                    break;
            }

            DrawGraph();
            ApplyCurveFilter();
        }

        private void SaveFilter_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (controlPoints.Count < 2) return;

                string name = FilterNameBox.Text.Trim();
                if (string.IsNullOrEmpty(name)) name = $"{filters.Count + 1}";

                if(filters.ContainsKey(name))
                {
                    MessageBox.Show("A filter with this name already exists. Please choose a different name.");
                    return;
                }

                byte[] lut = BuildTable(controlPoints);

                filters.Add(name, lut);

                SavedFiltersList.SelectionChanged -= ApplySavedFilter_Click;
                SavedFiltersList.ItemsSource = filters.Select(f => f.Key).ToList();
                SavedFiltersList.SelectionChanged += ApplySavedFilter_Click;

            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message + "\n\n" + ex.StackTrace);
            }
        }

        private void ApplySavedFilter_Click(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (currentImage == null) return;
                if (SavedFiltersList.SelectedIndex < 0) return;

                string name = SavedFiltersList.SelectedItem as string;
                if (name == null) return;

                currentImage = CreateFilter(currentImage, filters[name]);
                FilteredImage.Source = currentImage;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message + "\n\n" + ex.StackTrace);
            }
        }


        private void FilterEditor_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            Point clickPos = e.GetPosition(FilterEditor);

            double x = clickPos.X;
            double y = 255 - clickPos.Y;

            double tolerance = 5;

            for (int i = 0; i < controlPoints.Count; i++)
            {
                double dx = controlPoints[i].X - x;
                double dy = controlPoints[i].Y - y;

                if (Math.Sqrt(dx * dx + dy * dy) < tolerance)
                {
                    if (i == 0 || i == controlPoints.Count - 1)
                        return;

                    controlPoints.RemoveAt(i);
                    DrawGraph();
                    ApplyCurveFilter();
                    return;
                }
            }
        }














        private void Median_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (currentImage == null) return;

                int width = currentImage.PixelWidth;
                int height = currentImage.PixelHeight;
                int stride = width * 4;

                byte[] pixels = new byte[height * stride];
                byte[] resultPixels = new byte[height * stride];

                currentImage.CopyPixels(pixels, stride, 0);




                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        List<byte> r = new List<byte>();
                        List<byte> g = new List<byte>();
                        List<byte> b = new List<byte>();

                        for (int ky = -1; ky <= 1; ky++)
                        {
                            for (int kx = -1; kx <= 1; kx++)
                            {
                                int nx = x + kx;
                                int ny = y + ky;


                                if (nx >= 0 && nx < width && ny >= 0 && ny < height)
                                {
                                    int idx = ny * stride + nx * 4;

                                    b.Add(pixels[idx]);
                                    g.Add(pixels[idx + 1]);
                                    r.Add(pixels[idx + 2]);
                                }
                                else
                                {
                                    b.Add(0);
                                    g.Add(0);
                                    r.Add(0);
                                }
                            }
                        }


                        r.Sort();
                        g.Sort();
                        b.Sort();

                        int outi = y * stride + x * 4;


                        resultPixels[outi] = b[4];
                        resultPixels[outi + 1] = g[4];
                        resultPixels[outi + 2] = r[4];
                        resultPixels[outi + 3] = pixels[outi + 3];
                    }


                }

                currentImage = new WriteableBitmap(width, height, 96, 96, PixelFormats.Bgra32, null);

                currentImage.WritePixels(new Int32Rect(0, 0, width, height), resultPixels, stride, 0);

                FilteredImage.Source = currentImage;

            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message + "\n\n" + ex.StackTrace);
            }
        }


        
    }
}