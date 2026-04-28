using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace WpfApp1
{
    public partial class MainWindow : Window
    {
        BitmapImage originalSource;

        public MainWindow() => InitializeComponent();

        private void Load_Click(object sender, RoutedEventArgs e)
        {
            var open = new OpenFileDialog { Filter = "Images|*.png;*.jpg;*.bmp" };
            if (open.ShowDialog() == true)
            {
                originalSource = new BitmapImage(new Uri(open.FileName));
                Preview.Source = originalSource;
            }
        }

        private void Apply_Click(object sender, RoutedEventArgs e)
        {
            if (originalSource == null) return;

            double scale = SizeSlider.Value;
            var transformed = new TransformedBitmap(originalSource, new ScaleTransform(scale, scale));
         
            WriteableBitmap wb = new WriteableBitmap(new FormatConvertedBitmap(transformed, PixelFormats.Bgra32, null, 0));
            
            ProcessPixels(wb);

            if (SharpSlider.Value > 0)
                wb = ApplySharpen(wb, (float)SharpSlider.Value);

            Preview.Source = wb;
        }

        private void ProcessPixels(WriteableBitmap wb)
        {
            double contrast = ContrastSlider.Value;
            double saturation = SaturationSlider.Value;

            int width = wb.PixelWidth;
            int height = wb.PixelHeight;
            int[] pixels = new int[width * height];
            wb.CopyPixels(pixels, width * 4, 0);

            for (int i = 0; i < pixels.Length; i++)
            {
                byte b = (byte)(pixels[i] & 0xFF);
                byte g = (byte)((pixels[i] >> 8) & 0xFF);
                byte r = (byte)((pixels[i] >> 16) & 0xFF);
                byte a = (byte)((pixels[i] >> 24) & 0xFF);

                float rf = (float)(((r - 128) * contrast) + 128);
                float gf = (float)(((g - 128) * contrast) + 128);
                float bf = (float)(((b - 128) * contrast) + 128);

                float gray = 0.3f * rf + 0.59f * gf + 0.11f * bf;
                rf = gray + (rf - gray) * (float)saturation;
                gf = gray + (gf - gray) * (float)saturation;
                bf = gray + (bf - gray) * (float)saturation;

                pixels[i] = (a << 24) | (Clamp(rf) << 16) | (Clamp(gf) << 8) | Clamp(bf);
            }
            wb.WritePixels(new Int32Rect(0, 0, width, height), pixels, width * 4, 0);
        }

        private WriteableBitmap ApplySharpen(WriteableBitmap source, float amount)
        {
            int width = source.PixelWidth;
            int height = source.PixelHeight;
            WriteableBitmap result = new WriteableBitmap(width, height, 96, 96, PixelFormats.Bgra32, null);

            int[] srcP = new int[width * height];
            int[] dstP = new int[width * height];
            source.CopyPixels(srcP, width * 4, 0);

            for (int y = 1; y < height - 1; y++)
            {
                for (int x = 1; x < width - 1; x++)
                {
                    int i = y * width + x;
                    
                    int top = (y - 1) * width + x;
                    int bottom = (y + 1) * width + x;
                    int left = i - 1;
                    int right = i + 1;

                    byte r = (byte)(srcP[i] >> 16);
                    byte g = (byte)(srcP[i] >> 8);
                    byte b = (byte)(srcP[i]);

                    float resR = (5 + amount) * r - (byte)(srcP[top] >> 16) - (byte)(srcP[bottom] >> 16) - (byte)(srcP[left] >> 16) - (byte)(srcP[right] >> 16);
                    float resG = (5 + amount) * g - (byte)(srcP[top] >> 8) - (byte)(srcP[bottom] >> 8) - (byte)(srcP[left] >> 8) - (byte)(srcP[right] >> 8);
                    float resB = (5 + amount) * b - (byte)(srcP[top]) - (byte)(srcP[bottom]) - (byte)(srcP[left]) - (byte)(srcP[right]);

                    dstP[i] = (255 << 24) | (Clamp(resR) << 16) | (Clamp(resG) << 8) | Clamp(resB);
                }
            }
            result.WritePixels(new Int32Rect(0, 0, width, height), dstP, width * 4, 0);
            return result;
        }

        private byte Clamp(float val) => (byte)Math.Max(0, Math.Min(255, val));

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (Preview.Source is BitmapSource bitmap)
            {
                var save = new SaveFileDialog { Filter = "PNG Image|*.png" };
                if (save.ShowDialog() == true)
                {
                    using (var file = File.OpenWrite(save.FileName))
                    {
                        var encoder = new PngBitmapEncoder();
                        encoder.Frames.Add(BitmapFrame.Create(bitmap));
                        encoder.Save(file);
                    }
                }
            }
        }
    }
}
