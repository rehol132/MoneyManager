using System;
using System.IO;
using System.Windows.Media.Imaging;

namespace MoneyManager.Helpers
{
    public static class AvatarHelper
    {
        public static string SaveAvatarFromImage(WriteableBitmap image, int userId)
        {
            if (image == null) return null;
            try
            {
                string folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Avatars");
                if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
                string[] oldFiles = Directory.GetFiles(folder, $"user_{userId}_*.*");
                foreach (string file in oldFiles) { try { File.Delete(file); } catch { } }
                string fileName = $"user_{userId}_{DateTime.Now:yyyyMMddHHmmss}.jpg";
                string fullPath = Path.Combine(folder, fileName);
                using (FileStream stream = new FileStream(fullPath, FileMode.Create))
                {
                    var encoder = new JpegBitmapEncoder();
                    encoder.Frames.Add(BitmapFrame.Create(image));
                    encoder.QualityLevel = 90;
                    encoder.Save(stream);
                }
                return fullPath;
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка");
                return null;
            }
        }

        public static BitmapImage LoadImageSafe(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return null;
            try
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.UriSource = new Uri(path);
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.EndInit();
                bitmap.Freeze();
                return bitmap;
            }
            catch { return null; }
        }

        public static void DeleteAvatar(string path)
        {
            if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
            { try { File.Delete(path); } catch { } }
        }
    }
}