using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using QRCoder;

namespace QRGeneratorBT2;

public partial class MainWindow : Window
{
    private byte[]? _pngBytes;

    public MainWindow()
    {
        InitializeComponent();
    }

    private void TypeSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded)
        {
            return;
        }

        LinkFields.Visibility = Visibility.Collapsed;
        WifiFields.Visibility = Visibility.Collapsed;
        TelegramFields.Visibility = Visibility.Collapsed;
        PhoneFields.Visibility = Visibility.Collapsed;
        TextFields.Visibility = Visibility.Collapsed;

        switch (TypeSelector.SelectedIndex)
        {
            case 0:
                LinkFields.Visibility = Visibility.Visible;
                break;
            case 1:
                WifiFields.Visibility = Visibility.Visible;
                break;
            case 2:
                TelegramFields.Visibility = Visibility.Visible;
                break;
            case 3:
                PhoneFields.Visibility = Visibility.Visible;
                break;
            case 4:
                TextFields.Visibility = Visibility.Visible;
                TextInputLabel.Text = "Text";
                break;
            case 5:
                TextFields.Visibility = Visibility.Visible;
                TextInputLabel.Text = "Code or text";
                break;
        }
    }

    private void WifiSecuritySelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (WifiPasswordInput is not null)
        {
            WifiPasswordInput.IsEnabled = WifiSecuritySelector.SelectedIndex != 2;
        }
    }

    private void GenerateButton_Click(object sender, RoutedEventArgs e)
    {
        ErrorText.Visibility = Visibility.Collapsed;

        try
        {
            var content = GetQrContent();
            using var generator = new QRCodeGenerator();
            using var data = generator.CreateQrCode(content, QRCodeGenerator.ECCLevel.Q);
            var qrCode = new PngByteQRCode(data);
            _pngBytes = qrCode.GetGraphic(12);

            QrImage.Source = LoadBitmap(_pngBytes);
            QrImage.Visibility = Visibility.Visible;
            EmptyPreview.Visibility = Visibility.Collapsed;
            PngButton.IsEnabled = true;
            JpgButton.IsEnabled = true;
            StatusText.Text = "Your QR code is ready to download.";
        }
        catch (ArgumentException exception)
        {
            ShowError(exception.Message);
        }
    }

    private string GetQrContent()
    {
        switch (TypeSelector.SelectedIndex)
        {
            case 0:
            {
                var link = LinkInput.Text.Trim();
                if (!Uri.TryCreate(link, UriKind.Absolute, out var uri) ||
                    (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) ||
                    string.IsNullOrWhiteSpace(uri.Host))
                {
                    throw new ArgumentException("Enter a valid website address starting with http:// or https://.");
                }

                return uri.AbsoluteUri;
            }
            case 1:
            {
                var ssid = WifiNameInput.Text;
                if (string.IsNullOrWhiteSpace(ssid))
                {
                    throw new ArgumentException("Enter your Wi-Fi network name.");
                }

                var security = WifiSecuritySelector.SelectedIndex switch
                {
                    1 => "WEP",
                    2 => "nopass",
                    _ => "WPA"
                };
                var wifiPassword = WifiPasswordInput.Password;
                if (security != "nopass" && string.IsNullOrEmpty(wifiPassword))
                {
                    throw new ArgumentException("Enter the Wi-Fi password or choose No password.");
                }

                var password = security == "nopass" ? string.Empty : EscapeWifiValue(wifiPassword);
                return $"WIFI:T:{security};S:{EscapeWifiValue(ssid)};P:{password};;";
            }
            case 2:
            {
                var telegram = TelegramInput.Text.Trim();
                if (telegram.StartsWith('@'))
                {
                    telegram = telegram[1..];
                }

                if (telegram.StartsWith("https://t.me/", StringComparison.OrdinalIgnoreCase) ||
                    telegram.StartsWith("http://t.me/", StringComparison.OrdinalIgnoreCase))
                {
                    if (!Uri.TryCreate(telegram, UriKind.Absolute, out var telegramUri) ||
                        !telegramUri.Host.Equals("t.me", StringComparison.OrdinalIgnoreCase) ||
                        string.IsNullOrWhiteSpace(telegramUri.AbsolutePath.Trim('/')))
                    {
                        throw new ArgumentException("Enter a Telegram username or a valid t.me link.");
                    }

                    return telegramUri.AbsoluteUri;
                }

                if (string.IsNullOrWhiteSpace(telegram) ||
                    telegram.Any(character => !char.IsLetterOrDigit(character) && character != '_'))
                {
                    throw new ArgumentException("Enter a Telegram username, like @username.");
                }

                return $"https://t.me/{telegram}";
            }
            case 3:
            {
                var phone = PhoneInput.Text.Trim();
                if (phone.Length == 0 || !phone.Any(char.IsDigit) ||
                    phone.Any(character => !char.IsDigit(character) && character is not '+' and not '-' and not '(' and not ')' and not ' '))
                {
                    throw new ArgumentException("Enter a valid phone number using digits and optional +, spaces, or parentheses.");
                }

                var digits = new string(phone.Where(char.IsDigit).ToArray());
                var prefix = phone.TrimStart().StartsWith('+') ? "+" : string.Empty;
                return $"tel:{prefix}{digits}";
            }
            case 4:
            case 5:
            {
                var text = TextContentInput.Text.Trim();
                if (text.Length == 0)
                {
                    throw new ArgumentException("Enter some text or code to put in your QR code.");
                }

                return text;
            }
            default:
                throw new ArgumentException("Choose a content type first.");
        }
    }

    private static string EscapeWifiValue(string value)
    {
        var result = new StringBuilder(value.Length);
        foreach (var character in value)
        {
            if (character is '\\' or ';' or ',' or ':' or '"')
            {
                result.Append('\\');
            }

            result.Append(character);
        }

        return result.ToString();
    }

    private static BitmapImage LoadBitmap(byte[] bytes)
    {
        using var stream = new MemoryStream(bytes);
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.StreamSource = stream;
        image.EndInit();
        image.Freeze();
        return image;
    }

    private void SavePngButton_Click(object sender, RoutedEventArgs e)
    {
        if (_pngBytes is not null)
        {
            SavePng(_pngBytes);
        }
    }

    private void SaveJpgButton_Click(object sender, RoutedEventArgs e)
    {
        if (_pngBytes is null)
        {
            return;
        }

        var dialog = new SaveFileDialog
        {
            Title = "Save QR code as JPG",
            Filter = "JPEG image (*.jpg)|*.jpg",
            DefaultExt = ".jpg",
            AddExtension = true,
            FileName = "qr-code.jpg"
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        var encoder = new JpegBitmapEncoder { QualityLevel = 100 };
        encoder.Frames.Add(BitmapFrame.Create(LoadBitmap(_pngBytes)));
        using var output = File.Create(dialog.FileName);
        encoder.Save(output);
        StatusText.Text = $"Saved JPG to {dialog.FileName}";
    }

    private void SavePng(byte[] bytes)
    {
        var dialog = new SaveFileDialog
        {
            Title = "Save QR code as PNG",
            Filter = "PNG image (*.png)|*.png",
            DefaultExt = ".png",
            AddExtension = true,
            FileName = "qr-code.png"
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        File.WriteAllBytes(dialog.FileName, bytes);
        StatusText.Text = $"Saved PNG to {dialog.FileName}";
    }

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorText.Visibility = Visibility.Visible;
        StatusText.Text = "Please check the information you entered.";
    }
}
