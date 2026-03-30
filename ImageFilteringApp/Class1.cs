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
    public partial class MainWindow : Window
    {

        private List<(byte r, byte g, byte b)> mcqColors = new();
        private int mcqNum = 0;



        static readonly double[,] Bayer2 =
        {
            { 0, 2 },
            { 3, 1 }
        };



        static readonly double[,] Bayer3 =
        {
            { 0, 7, 3 },
            { 6, 5, 2 },
            { 4, 1, 8 }
        };

        static readonly double[,] Bayer4 =
        {
        {  0,  8,  2, 10 },
        { 12,  4, 14,  6 },
        {  3, 11,  1,  9 },
        { 15,  7, 13,  5 }
    };

        static readonly double[,] Bayer6 =
        {
        {  0, 32,  8, 40,  2, 34 },
        { 48, 16, 56, 24, 50, 18 },
        { 12, 44,  4, 36, 10, 42 },
        { 60, 28, 52, 20, 62, 30 },
        {  3, 35, 11, 43,  1, 33 },
        { 51, 19, 59, 27, 49, 17 }
        };





        private byte[] GrayPixels()
        {
           if (currentImage == null) return null;

            byte[] grayPixels = new byte[pixels.Length / 4];

            /*
                        for (int i = 0; i < pixels.Length; i += 4)
                        {
                            byte b = pixels[i];
                            byte g = pixels[i + 1];
                            byte r = pixels[i + 2];
                            byte gray = (byte)(0.0722 * b + 0.7152 * g + 0.2126 * r);
                            pixels[i] = gray;
                            pixels[i + 1] = gray;
                            pixels[i + 2] = gray;
                        }*/

            for (int i = 0; i < pixels.Length; i += 4)
            {
                byte b = pixels[i];
                byte g = pixels[i + 1];
                byte r = pixels[i + 2];
                byte gray = (byte)(0.0722 * b + 0.7152 * g + 0.2126 * r);
                grayPixels[i / 4] = gray;
            }

            return grayPixels;
        }




        private void Greyscale_Click(object sender, RoutedEventArgs e)
        {
            // 0.2126 R + 0.7152 G + 0.0722 B



            if (currentImage == null) return;

            try
            {
                byte[] gray = GrayPixels();

                if (gray == null) return;


                for (int i = 0; i < pixels.Length; i += 4)
                {
                    pixels[i] = gray[i/4];
                    pixels[i + 1] = gray[i/4];
                    pixels[i + 2] = gray[i/4];
                }


                currentImage = new WriteableBitmap(width, height, 96, 96, PixelFormats.Bgra32, null);
                currentImage.WritePixels(new Int32Rect(0, 0, width, height), pixels, stride, 0);

                FilteredImage.Source = currentImage;


            }
            catch (Exception ex)
            {
                MessageBox.Show("Error applying greyscale filter: " + ex.Message);

            }
        }

        private byte Quantize(byte value, int k)
        {
            if (k <= 1) return 0;
            double step = 255.0 / (k - 1);
            return (byte)Math.Clamp((int)Math.Round(value / step) * (int)Math.Round(step), 0, 255);
        }


        private bool getShades(out int k)
        {
            if (int.TryParse(ShadesInputBox.Text, out k) && k >= 2 && k <= 256)
                return true;
            MessageBox.Show("Shades must be between 2 and 256");
            k = 4;
            return false;
        }



        private void OrderedDither_Click(object sender, RoutedEventArgs e)
        {
            if (currentImage == null) return;

            int k;

            if (!getShades(out k)) return;


            int m = int.Parse((string)((MenuItem)sender).Tag);
            double[,] matrix = m switch
            {
                2 => Bayer2,
                3 => Bayer3,
                4 => Bayer4,
                6 => Bayer6,
                _ => Bayer2
            };

            double mmax = m * m;
            double step = 255.0 / (k - 1);

            bool isgrey = GreyscaleBox.IsChecked == true;


            byte[] px = new byte[height * stride];
            currentImage.CopyPixels(px, stride, 0);

            if (isgrey)
            {

                byte[] grey = GrayPixels();
                for (int i = 0; i < px.Length; i += 4)
                    px[i] = px[i + 1] = px[i + 2] = grey[i / 4];
            }

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int idx = y * stride + x * 4;


                    double t = (matrix[y % m, x % m] / mmax - 0.5) * step;

                    if (isgrey)
                    {
                        byte q = Quantize(Clamp((int)(px[idx] + t)), k);
                        px[idx] = px[idx + 1] = px[idx + 2] = q;
                    }
                    else
                    {
                        px[idx] = Quantize(Clamp((int)(px[idx] + t)), k); // B
                        px[idx + 1] = Quantize(Clamp((int)(px[idx + 1] + t)), k); // G
                        px[idx + 2] = Quantize(Clamp((int)(px[idx + 2] + t)), k); // R
                    }

                }
            }

            currentImage = new WriteableBitmap(width, height, 96, 96, PixelFormats.Bgra32, null);
            currentImage.WritePixels(new Int32Rect(0, 0, width, height), px, stride, 0);
            pixels = px;
            FilteredImage.Source = currentImage;
        }







        private bool Popularity(out int n)
        {
            if (int.TryParse(PopularityInputBox.Text, out n) && n >= 2 && n <= 256)
                return true;
            MessageBox.Show("Number must be between 2 and 256");
            n = 16;
            return false;
        }


        private int Distance(byte b1, byte g1, byte r1, byte b2, byte g2, byte r2)
        {
            int distB = b1 - b2;
            int distG = g1 - g2;
            int distR = r1 - r2;
            return distB * distB + distG * distG + distR * distR;
        }


        private void Popularity_Click(object sender, RoutedEventArgs e)
        {
            if (currentImage == null) return;

            int num;
            if (!Popularity(out num)) return;

            bool greyMode = GreyscaleBox.IsChecked == true;

            byte[] px = new byte[height * stride];
            currentImage.CopyPixels(px, stride, 0);

            if (greyMode)
            {
                byte[] grey = GrayPixels();
                for (int i = 0; i < px.Length; i += 4)
                    px[i] = px[i + 1] = px[i + 2] = grey[i / 4];
            }


            var histogram = new Dictionary<int, int>();

            for (int i = 0; i < px.Length; i += 4)
            {
                int b = (px[i] / 16) * 16;
                int g = (px[i + 1] / 16) * 16;
                int r = (px[i + 2] / 16) * 16;

                int key;
                if (greyMode)
                    key = b;
                else
                    key = b + g * 1000 + r * 1000000;

                if (histogram.ContainsKey(key))
                    histogram[key] = histogram[key] + 1;
                else
                    histogram[key] = 1;
            }





            var sortedColors = histogram.Keys.ToList();
            sortedColors.Sort((a, b) => histogram[b].CompareTo(histogram[a]));

            int paletteSize = Math.Min(num, sortedColors.Count);

            byte[] palB = new byte[paletteSize];
            byte[] palG = new byte[paletteSize];
            byte[] palR = new byte[paletteSize];

            for (int i = 0; i < paletteSize; i++)
            {
                int key = sortedColors[i];

                if (greyMode)
                {
                    palB[i] = (byte)key;
                    palG[i] = (byte)key;
                    palR[i] = (byte)key;
                }
                else
                {
                    palB[i] = (byte)(key % 1000);
                    palG[i] = (byte)((key / 1000) % 1000);
                    palR[i] = (byte)((key / 1000000) % 1000);
                }
            }




            for (int i = 0; i < px.Length; i += 4)
            {
                byte bestB = 0, bestG = 0, bestR = 0;
                int bestDist = int.MaxValue;

                for (int j = 0; j < paletteSize; j++)
                {
                    int dist = Distance(px[i], px[i + 1], px[i + 2], palB[j], palG[j], palR[j]);

                    if (dist < bestDist)
                    {
                        bestDist = dist;
                        bestB = palB[j];
                        bestG = palG[j];
                        bestR = palR[j];
                    }
                }

                px[i] = bestB;
                px[i + 1] = bestG;
                px[i + 2] = bestR;
            }

            currentImage = new WriteableBitmap(width, height, 96, 96, PixelFormats.Bgra32, null);
            currentImage.WritePixels(new Int32Rect(0, 0, width, height), px, stride, 0);
            pixels = px;
            FilteredImage.Source = currentImage;
        }


        private void NumberOnly_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !e.Text.All(char.IsDigit);
        }


        private bool MCQ_num(out int n)
        {
            if (int.TryParse(MCQInputBox.Text, out n) && n >= 2 && n <= 256)
                return true;
            MessageBox.Show("Number must be between 2 and 256");
            n = 3;
            return false;
        }




        //<!--MouseLeftButtonDown="FilteredImage_MouseLeftButtonDown"-->
        private void MCQ_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (currentImage == null) return;

                FilteredImage.MouseLeftButtonDown += FilteredImage_MouseLeftButtonDown;


                int num;
                if (!MCQ_num(out num)) return;

                //byte[] px = new byte[height * stride];
                //currentImage.CopyPixels(px, stride, 0);

                mcqNum = num;


               


                //MessageBox.Show("num num");



            }
            catch (Exception ex)
            {
                MessageBox.Show("Error applying MCQ filter: " + ex.Message);
            }

        }



        private void MCQ_apply()
        {
            if (currentImage == null) return;
            if (mcqColors.Count == 0) return;


            byte[] px = new byte[height * stride];

            currentImage.CopyPixels(px, stride, 0);



            for (int i = 0; i < px.Length; i += 4)
            {
                byte bestB = 0, bestG = 0, bestR = 0;
                int bestDist = int.MaxValue;
                for (int j = 0; j < mcqColors.Count; j++)
                {
                    var (r, g, b) = mcqColors[j];
                    int dist = Distance(px[i], px[i + 1], px[i + 2], b, g, r);
                    if (dist < bestDist)
                    {
                        bestDist = dist;
                        bestB = b;
                        bestG = g;
                        bestR = r;
                    }
                }
                px[i] = bestB;
                px[i + 1] = bestG;
                px[i + 2] = bestR;
            }



            currentImage = new WriteableBitmap(width, height, 96, 96, PixelFormats.Bgra32, null);
            currentImage.WritePixels(new Int32Rect(0, 0, width, height), px, stride, 0);
            pixels = px;
            FilteredImage.Source = currentImage;
        }

        
        private void FilteredImage_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (currentImage == null) return;


            Point clickPos = e.GetPosition(FilteredImage);

            int x = (int)(clickPos.X * currentImage.PixelWidth / FilteredImage.ActualWidth);
            int y = (int)(clickPos.Y * currentImage.PixelHeight / FilteredImage.ActualHeight);

            int index = y * stride + x * 4;

            byte b = pixels[index];

            byte g = pixels[index + 1];
            byte r = pixels[index + 2];

            mcqColors.Add((r, g, b));

            MessageBox.Show($"Pixel at ({x}, {y}): R={r}, G={g}, B={b}, num {mcqColors.Count}");


            //ColorList.Items.Add($"R={r}, G={g}, B={b}");




            if (mcqColors.Count >= mcqNum)
            {
                FilteredImage.MouseLeftButtonDown -= FilteredImage_MouseLeftButtonDown;
                MCQ_apply();
                return;
            }
        }


    }
}