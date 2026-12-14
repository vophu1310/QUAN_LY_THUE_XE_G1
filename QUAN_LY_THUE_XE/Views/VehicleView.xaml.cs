using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media.Imaging;

namespace QUAN_LY_THUE_XE.Views
{
    public partial class VehicleView : UserControl
    {
        public VehicleView()
        {
            // DataContext được MainWindow tự ánh xạ qua DataTemplate
            InitializeComponent();
        }
    }

    /// <summary>
    /// Bộ tải ảnh bất đồng bộ có Cache 2 tầng (RAM + ổ đĩa cục bộ ImageCache) sử dụng HttpClient.
    /// Khắc phục triệt để tình trạng tải ảnh chậm, lỗi ngẫu nhiên khi WPF gọi WinINet nhiều lần
    /// và giảm dùng RAM nhờ giải mã đúng kích thước hiển thị (DecodePixelWidth = 480).
    /// </summary>
    public static class VehicleImageLoader
    {
        private static readonly ConcurrentDictionary<string, BitmapSource> MemoryCache = new();
        private static readonly ConcurrentDictionary<string, Task<BitmapSource?>> InFlightDownloads = new();
        private static readonly SemaphoreSlim DownloadThrottle = new(4, 4);

        private static readonly HttpClient SharedHttpClient = TaoHttpClient();

        private static HttpClient TaoHttpClient()
        {
            var handler = new SocketsHttpHandler
            {
                AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate | DecompressionMethods.Brotli,
                PooledConnectionLifetime = TimeSpan.FromMinutes(5),
                MaxConnectionsPerServer = 6
            };

            var client = new HttpClient(handler)
            {
                Timeout = TimeSpan.FromSeconds(12)
            };
            client.DefaultRequestHeaders.UserAgent.ParseAdd(
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/124.0.0.0 Safari/537.36");
            client.DefaultRequestHeaders.Accept.ParseAdd("image/jpeg,image/png,image/webp,image/*,*/*;q=0.8");
            return client;
        }

        public static readonly DependencyProperty SourceProperty =
            DependencyProperty.RegisterAttached(
                "Source",
                typeof(string),
                typeof(VehicleImageLoader),
                new PropertyMetadata(null, OnSourceChanged));

        public static string? GetSource(DependencyObject obj) => (string?)obj.GetValue(SourceProperty);
        public static void SetSource(DependencyObject obj, string? value) => obj.SetValue(SourceProperty, value);

        private static void OnSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not Image image) return;

            string? path = (e.NewValue as string)?.Trim();
            if (string.IsNullOrWhiteSpace(path))
            {
                image.Source = null;
                return;
            }

            // Nếu ảnh đã nằm sẵn trong RAM Cache -> hiển thị ngay lập tức (0ms)
            if (!File.Exists(path) && MemoryCache.TryGetValue(path, out var cached))
            {
                image.Source = cached;
                return;
            }

            image.Source = null;
            _ = LoadAndAssignAsync(image, path);
        }

        private static async Task LoadAndAssignAsync(Image image, string requestedPath)
        {
            try
            {
                BitmapSource? bitmap = await LoadImageAsync(requestedPath);

                var dispatcher = image.Dispatcher;
                if (dispatcher == null || dispatcher.HasShutdownStarted || dispatcher.HasShutdownFinished) return;

                await dispatcher.InvokeAsync(() =>
                {
                    string? current = GetSource(image)?.Trim();
                    if (string.Equals(current, requestedPath, StringComparison.Ordinal))
                    {
                        image.Source = bitmap;
                    }
                });
            }
            catch
            {
                // Bỏ qua nếu control Image đã bị gỡ khỏi giao diện khi đang tải ảnh (VD: đang gõ lọc nhanh)
            }
        }

        public static async Task<BitmapSource?> LoadImageAsync(string? rawPath, int decodePixelWidth = 480)
        {
            if (string.IsNullOrWhiteSpace(rawPath))
                return null;

            string path = rawPath.Trim();

            try
            {
                // 1. Đường dẫn file cục bộ trên máy
                if (File.Exists(path))
                {
                    long ticks = File.GetLastWriteTimeUtc(path).Ticks;
                    string localKey = $"local|{path}|{ticks}|{decodePixelWidth}";
                    if (MemoryCache.TryGetValue(localKey, out var cachedLocal))
                        return cachedLocal;

                    var localBmp = await Task.Run(() =>
                    {
                        byte[] bytes = File.ReadAllBytes(path);
                        return GiaiMaBitmap(bytes, decodePixelWidth);
                    });

                    if (localBmp != null)
                        MemoryCache[localKey] = localBmp;

                    return localBmp;
                }

                // 2. Đường dẫn URL web (http/https)
                if (!Uri.TryCreate(path, UriKind.Absolute, out Uri? uri)
                    || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                {
                    return null;
                }

                string memKey = decodePixelWidth == 480 ? path : $"{path}|{decodePixelWidth}";
                if (MemoryCache.TryGetValue(memKey, out var cachedWeb))
                    return cachedWeb;

                // Tránh tải trùng cùng 1 URL khi nhiều thẻ hiển thị đồng thời
                var task = InFlightDownloads.GetOrAdd(memKey, _ => TaiVaCacheUrlAsync(uri, memKey, decodePixelWidth));
                try
                {
                    return await task;
                }
                finally
                {
                    InFlightDownloads.TryRemove(memKey, out _);
                }
            }
            catch
            {
                return null;
            }
        }

        private static async Task<BitmapSource?> TaiVaCacheUrlAsync(Uri uri, string memKey, int decodePixelWidth)
        {
            string diskCachePath = LayDuongDanCacheDia(uri.AbsoluteUri);

            // 2a. Đọc từ ổ đĩa ImageCache nếu đã từng tải trước đó (nhanh & không phụ thuộc mạng)
            if (File.Exists(diskCachePath))
            {
                var fromDisk = await Task.Run(() =>
                {
                    try
                    {
                        byte[] cachedBytes = File.ReadAllBytes(diskCachePath);
                        return GiaiMaBitmap(cachedBytes, decodePixelWidth);
                    }
                    catch
                    {
                        return null;
                    }
                });

                if (fromDisk != null)
                {
                    MemoryCache[memKey] = fromDisk;
                    return fromDisk;
                }
            }

            // 2b. Tải mới từ Internet có giới hạn đồng thời + tự thử lại 1 lần nếu nghẽn mạng
            await DownloadThrottle.WaitAsync();
            try
            {
                byte[]? bytes = null;
                for (int attempt = 0; attempt < 2; attempt++)
                {
                    try
                    {
                        using var response = await SharedHttpClient.GetAsync(uri);
                        if (response.IsSuccessStatusCode)
                        {
                            bytes = await response.Content.ReadAsByteArrayAsync();
                            if (bytes.Length > 0)
                                break;
                        }
                    }
                    catch
                    {
                        if (attempt == 0)
                            await Task.Delay(350);
                    }
                }

                if (bytes == null || bytes.Length == 0)
                    return null;

                var bmp = await Task.Run(() => GiaiMaBitmap(bytes, decodePixelWidth));
                if (bmp == null)
                    return null;

                MemoryCache[memKey] = bmp;

                // Lưu vào ổ đĩa cache nền để lần mở sau hiển thị ngay lập tức
                _ = Task.Run(() =>
                {
                    try
                    {
                        string? dir = Path.GetDirectoryName(diskCachePath);
                        if (!string.IsNullOrEmpty(dir))
                            Directory.CreateDirectory(dir);
                        File.WriteAllBytes(diskCachePath, bytes);
                    }
                    catch
                    {
                        // Bỏ qua nếu không ghi được cache đĩa
                    }
                });

                return bmp;
            }
            finally
            {
                DownloadThrottle.Release();
            }
        }

        private static BitmapSource? GiaiMaBitmap(byte[] bytes, int decodePixelWidth)
        {
            try
            {
                using var ms = new MemoryStream(bytes);
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
                if (decodePixelWidth > 0)
                    bitmap.DecodePixelWidth = decodePixelWidth;
                bitmap.StreamSource = ms;
                bitmap.EndInit();
                bitmap.Freeze();
                return bitmap;
            }
            catch
            {
                return null;
            }
        }

        private static string LayDuongDanCacheDia(string url)
        {
            string folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ImageCache");
            byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(url));
            string fileName = Convert.ToHexString(hash)[..24] + ".img";
            return Path.Combine(folder, fileName);
        }
    }

    public class VehicleSegmentMatchConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            string? current = value as string;
            string? target = parameter as string;
            return string.Equals(current, target, StringComparison.OrdinalIgnoreCase) ? "Active" : "Inactive";
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}
