using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace MoneyManager.Views
{
    public partial class AvatarCropperWindow : Window
    {
        private readonly BitmapImage _originalImage;
        private Point _startPoint;
        private bool _isDragging;
        private Rect _selectionRect;
        private Point _imageOffset;

        public WriteableBitmap ResultImage { get; private set; }

        public AvatarCropperWindow(string imagePath)
        {
            InitializeComponent();

            try
            {
                _originalImage = new BitmapImage();
                _originalImage.BeginInit();
                _originalImage.UriSource = new Uri(imagePath);
                _originalImage.CacheOption = BitmapCacheOption.OnLoad;
                _originalImage.EndInit();
                _originalImage.Freeze();

                ImagePreview.Source = _originalImage;
                ImagePreview.SizeChanged += (s, e) => UpdateImageOffset();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки фото: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                DialogResult = false;
                Close();
            }
        }

        private void UpdateImageOffset()
        {
            if (ImagePreview.ActualWidth == 0 || ImagePreview.ActualHeight == 0)
                return;

            GeneralTransform transform = ImagePreview.TransformToAncestor(ImageContainer);
            Point topLeft = transform.Transform(new Point(0, 0));
            _imageOffset = new Point(topLeft.X, topLeft.Y);
        }

        private void ImageArea_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (ImagePreview.ActualWidth == 0) return;

            UpdateImageOffset();
            _isDragging = true;

            // 🔥 Получаем точку ОТНОСИТЕЛЬНО КОНТЕЙНЕРА
            Point clickPoint = e.GetPosition(ImageContainer);

            // 🔥 Вычисляем точку ОТНОСИТЕЛЬНО ИЗОБРАЖЕНИЯ
            _startPoint = new Point(
                clickPoint.X - _imageOffset.X,
                clickPoint.Y - _imageOffset.Y
            );

            // Проверяем, что клик внутри изображения
            if (_startPoint.X < 0 || _startPoint.Y < 0 ||
                _startPoint.X > ImagePreview.ActualWidth ||
                _startPoint.Y > ImagePreview.ActualHeight)
            {
                _isDragging = false;
                return;
            }

            CropRect.Visibility = Visibility.Visible;
            CropRect.Width = 0;
            CropRect.Height = 0;

            // 🔥 Устанавливаем Margin ВМЕСТО Canvas.SetLeft/SetTop
            CropRect.Margin = new Thickness(clickPoint.X, clickPoint.Y, 0, 0);

            ((UIElement)sender).CaptureMouse();
        }

        private void ImageArea_MouseMove(object sender, MouseEventArgs e)
        {
            if (!_isDragging) return;

            Point currentContainerPoint = e.GetPosition(ImageContainer);

            Point currentImagePoint = new Point(
                currentContainerPoint.X - _imageOffset.X,
                currentContainerPoint.Y - _imageOffset.Y
            );

            double left = Math.Min(_startPoint.X, currentImagePoint.X);
            double top = Math.Min(_startPoint.Y, currentImagePoint.Y);
            double right = Math.Max(_startPoint.X, currentImagePoint.X);
            double bottom = Math.Max(_startPoint.Y, currentImagePoint.Y);

            left = Math.Max(0, left);
            top = Math.Max(0, top);
            right = Math.Min(ImagePreview.ActualWidth, right);
            bottom = Math.Min(ImagePreview.ActualHeight, bottom);

            double width = right - left;
            double height = bottom - top;

            if (width > 5 && height > 5)
            {
                // 🔥 Устанавливаем Margin с учётом смещения изображения
                CropRect.Margin = new Thickness(left + _imageOffset.X, top + _imageOffset.Y, 0, 0);
                CropRect.Width = width;
                CropRect.Height = height;

                _selectionRect = new Rect(left, top, width, height);
            }
        }

        private void ImageArea_MouseUp(object sender, MouseButtonEventArgs e)
        {
            if (!_isDragging) return;
            _isDragging = false;
            ((UIElement)sender).ReleaseMouseCapture();
        }

        private void BtnCrop_Click(object sender, RoutedEventArgs e)
        {
            if (_selectionRect.Width < 10 || _selectionRect.Height < 10)
            {
                MessageBox.Show("Выделите область для обрезки (минимум 10x10 пикселей)!",
                    "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                double scaleX = _originalImage.PixelWidth / ImagePreview.ActualWidth;
                double scaleY = _originalImage.PixelHeight / ImagePreview.ActualHeight;

                int x = (int)(_selectionRect.X * scaleX);
                int y = (int)(_selectionRect.Y * scaleY);
                int width = (int)(_selectionRect.Width * scaleX);
                int height = (int)(_selectionRect.Height * scaleY);

                x = Math.Max(0, x);
                y = Math.Max(0, y);
                width = Math.Min(width, _originalImage.PixelWidth - x);
                height = Math.Min(height, _originalImage.PixelHeight - y);

                if (width <= 0 || height <= 0)
                {
                    MessageBox.Show("Область обрезки слишком мала!", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                var cropped = new CroppedBitmap(_originalImage, new Int32Rect(x, y, width, height));
                ResultImage = new WriteableBitmap(cropped);

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при обрезке: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnNoCrop_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ResultImage = new WriteableBitmap(_originalImage);
                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnReset_Click(object sender, RoutedEventArgs e)
        {
            CropRect.Visibility = Visibility.Collapsed;
            _selectionRect = Rect.Empty;
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}