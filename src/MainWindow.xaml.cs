using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

using System.Reflection;
using System.Windows.Controls;

namespace StereoImageCropper.Cs;

public partial class MainWindow : Window
{
    private const string AppVersion = "1.0.5";

    private BitmapSource? _currentImage;
    private BitmapSource? _originalImage1;
    private BitmapSource? _originalImage2;

    private readonly HistoryManager _historyManager = new(30);

    private string? _lastSavedDirectory;
    private string _loadedBaseName = "processed_image";

    public MainWindow()
    {
        InitializeComponent();
        VersionLabel.Text = $"StereoImageCropper.Cs v{AppVersion} | (c) 2026 ranorat";
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        LoadImagesFromResources("Resources/Images/image1.png", "Resources/Images/image2.png");
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (Keyboard.Modifiers == ModifierKeys.Control)
        {
            if (e.Key == Key.Z)
            {
                PerformUndo();
                e.Handled = true;
            }
            else if (e.Key == Key.Y)
            {
                PerformRedo();
                e.Handled = true;
            }
        }
    }

    private void CropAmountField_LostFocus(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(CropAmountField.Text))
        {
            CropAmountField.Text = "0";
        }
    }

    private void CropExecuteBtn_Click(object sender, RoutedEventArgs e) => ExecuteSelectiveCrop();
    private void RotateLeftBtn_Click(object sender, RoutedEventArgs e) => ApplyTransform(img => ImageProcessor.Rotate(img, false));
    private void RotateRightBtn_Click(object sender, RoutedEventArgs e) => ApplyTransform(img => ImageProcessor.Rotate(img, true));
    private void SwapBtn_Click(object sender, RoutedEventArgs e) => ApplyTransform(ImageProcessor.SwapOnly);
    private void ZeroBtn_Click(object sender, RoutedEventArgs e) => CropAmountField.Text = "0";
    private void UndoBtn_Click(object sender, RoutedEventArgs e) => PerformUndo();
    private void RedoBtn_Click(object sender, RoutedEventArgs e) => PerformRedo();
    private void ResetBtn_Click(object sender, RoutedEventArgs e) => PerformReset();
    private void SaveBtn_Click(object sender, RoutedEventArgs e) => SaveImagesAllAsPng();

    private void ExecuteSelectiveCrop()
    {
        if (!int.TryParse(CropAmountField.Text.Trim(), out int val) || val < 0)
        {
            MessageBox.Show(this, "0以上の整数を入力してください。", "入力エラー", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        string mode =
            RbOuter.IsChecked == true ? "outer" :
            RbInner.IsChecked == true ? "inner" :
            RbLeftLeft.IsChecked == true ? "leftleft" :
            RbRightRight.IsChecked == true ? "rightright" :
            RbTLBR.IsChecked == true ? "tlbr" :
            RbBLTR.IsChecked == true ? "bltr" :
            RbTopTop.IsChecked == true ? "toptop" : "botbot";

        ApplyTransform(img => ImageProcessor.ExecuteSelectiveCrop(img, mode, val));
    }

    private void ApplyTransform(ImageTransform transform)
    {
        if (_currentImage is null) return;

        _historyManager.Push(_currentImage);
        _currentImage = transform(_currentImage);
        UpdateImageDisplay();
    }

    private void Window_PreviewDragOver(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            e.Effects = DragDropEffects.Copy;
            e.Handled = true;
        }
        else
        {
            e.Effects = DragDropEffects.None;
        }
    }

    private void Window_Drop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is not string[] files || files.Length == 0) return;

        if (files.Length != 2)
        {
            MessageBox.Show(this, "必ず2枚同時にドロップしてください。", "エラー", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        LoadImagesFromFiles(new FileInfo(files[0]), new FileInfo(files[1]));
    }

    private static BitmapImage LoadBitmapFromFile(string fullPath)
    {
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.UriSource = new Uri(fullPath, UriKind.Absolute);
        bitmap.EndInit();
        bitmap.Freeze();
        return bitmap;
    }

    private void InitStereoImages(BitmapSource? raw1, BitmapSource? raw2, string baseName)
    {
        if (raw1 is null || raw2 is null || raw1.PixelWidth != raw2.PixelWidth || raw1.PixelHeight != raw2.PixelHeight)
        {
            MessageBox.Show(this, "不適合な画像形式、または解像度不一致です。", "エラー", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        _originalImage1 = ImageProcessor.DeepCopy(raw1);
        _originalImage2 = ImageProcessor.DeepCopy(raw2);

        _loadedBaseName = baseName;
        _historyManager.Clear();
        _currentImage = ImageProcessor.BuildCombinedImage(_originalImage1, _originalImage2);
        UpdateImageDisplay();
    }

    public void LoadImagesFromFiles(FileInfo f1, FileInfo f2)
    {
        try
        {
            if (!f1.Exists || !f2.Exists)
            {
                InfoLabel.Text = "初期画像ファイル (image1.png / image2.png) が見つかりません。画像をドロップしてください。";
                return;
            }

            var raw1 = LoadBitmapFromFile(f1.FullName);
            var raw2 = LoadBitmapFromFile(f2.FullName);

            string name1 = Path.GetFileNameWithoutExtension(f1.Name);
            string name2 = Path.GetFileNameWithoutExtension(f2.Name);
            InitStereoImages(raw1, raw2, $"{name1}_{name2}");
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"画像読み込みエラー: {ex.Message}", "エラー", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    public void LoadImagesFromResources(string relativePath1, string relativePath2)
    {
        try
        {
            var raw1 = LoadEmbeddedBitmap(relativePath1);
            var raw2 = LoadEmbeddedBitmap(relativePath2);

            if (raw1 is null || raw2 is null)
            {
                InfoLabel.Text = $"初期画像リソース ({relativePath1} / {relativePath2}) が見つかりません。画像をドロップしてください。";
                return;
            }

            string name1 = Path.GetFileNameWithoutExtension(relativePath1);
            string name2 = Path.GetFileNameWithoutExtension(relativePath2);
            InitStereoImages(raw1, raw2, $"{name1}_{name2}");
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"リソース読み込みエラー: {ex.Message}", "エラー", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private static BitmapImage? LoadEmbeddedBitmap(string relativePath)
    {
        // 例: "Resources/Images/image1.png" -> ".Resources.Images.image1.png"
        string normalizedSuffix = "." + relativePath.Replace('\\', '.').Replace('/', '.').TrimStart('.');

        var assembly = Assembly.GetExecutingAssembly();
        string[] resourceNames = assembly.GetManifestResourceNames();

        string? resourceName = resourceNames
            .FirstOrDefault(name => name.EndsWith(normalizedSuffix, StringComparison.OrdinalIgnoreCase));

        if (resourceName is null) return null;

        Stream? stream = assembly.GetManifestResourceStream(resourceName);
        if (stream is null) return null;

        using (stream)
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.StreamSource = stream;
            bitmap.EndInit();
            bitmap.Freeze();
            return bitmap;
        }
    }

    private static void SaveAsPng(BitmapSource image, string filePath)
    {
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        using var fs = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None);
        encoder.Save(fs);
    }

    private void SaveImagesAllAsPng()
    {
        if (_currentImage is null) return;

        var dotChoice = MessageBox.Show(
            this,
            "保存する【結合画像】に「補助点」を書き込みますか？\n（※左右単体画像には補助点は書き込まれません）",
            "選択",
            MessageBoxButton.YesNoCancel,
            MessageBoxImage.Question);

        if (dotChoice == MessageBoxResult.Cancel) return;

        var dialog = new SaveFileDialog
        {
            Filter = "PNG画像 (*.png)|*.png",
            FileName = $"{_loadedBaseName}_{DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture)}",
            InitialDirectory = !string.IsNullOrEmpty(_lastSavedDirectory) && Directory.Exists(_lastSavedDirectory)
                ? _lastSavedDirectory
                : Environment.GetFolderPath(Environment.SpecialFolder.MyPictures)
        };

        if (dialog.ShowDialog(this) != true) return;

        string parentDir = Path.GetDirectoryName(dialog.FileName) ?? ".";
        _lastSavedDirectory = parentDir;

        string rawName = Path.GetFileName(dialog.FileName);
        string baseName = rawName.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
            ? rawName[..^4]
            : rawName;

        int w = _currentImage.PixelWidth / 2;
        int h = _currentImage.PixelHeight;

        var leftImg = new CroppedBitmap(_currentImage, new Int32Rect(0, 0, w, h));
        var rightImg = new CroppedBitmap(_currentImage, new Int32Rect(w, 0, w, h));

        BitmapSource combinedImg = _currentImage;
        BitmapSource combinedImg2 = ImageProcessor.BuildCombinedImage(rightImg, leftImg);

        try
        {
            if (dotChoice == MessageBoxResult.Yes)
            {
                var leftWithDot = StereoDotPainter.DrawTargetDot(leftImg);
                var rightWithDot = StereoDotPainter.DrawTargetDot(rightImg);
                combinedImg = StereoDotPainter.BuildCombinedWithDots(leftWithDot, rightWithDot);
                combinedImg2 = StereoDotPainter.BuildCombinedWithDots(rightWithDot, leftWithDot);
                baseName += "_with_dots";
            }

            SaveAsPng(leftImg, Path.Combine(parentDir, $"{baseName}_left.png"));
            SaveAsPng(rightImg, Path.Combine(parentDir, $"{baseName}_right.png"));
            SaveAsPng(combinedImg, Path.Combine(parentDir, $"{baseName}_combined1.png"));
            SaveAsPng(combinedImg2, Path.Combine(parentDir, $"{baseName}_combined2.png"));

            MessageBox.Show(this, "4枚のPNG画像を保存しました。", "保存完了", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"保存エラー: {ex.Message}", "エラー", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void PerformUndo()
    {
        if (_currentImage is null) return;
        if (_historyManager.CanUndo)
        {
            _currentImage = _historyManager.Undo(_currentImage);
            UpdateImageDisplay();
        }
        else
        {
            MessageBox.Show(this, "これ以上戻れません。", "情報", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void PerformRedo()
    {
        if (_currentImage is null) return;
        if (_historyManager.CanRedo)
        {
            _currentImage = _historyManager.Redo(_currentImage);
            UpdateImageDisplay();
        }
        else
        {
            MessageBox.Show(this, "これ以上進めません。", "情報", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void PerformReset()
    {
        if (_originalImage1 is null || _originalImage2 is null) return;

        if (MessageBox.Show(this, "すべての履歴を破棄して初期状態に戻しますか？", "確認", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
        {
            _historyManager.Clear();
            _currentImage = ImageProcessor.BuildCombinedImage(_originalImage1, _originalImage2);
            CropAmountField.Text = "10";
            UpdateImageDisplay();
        }
    }

    private void UpdateImageDisplay()
    {
        if (_currentImage is null) return;

        PlaceholderText.Visibility = Visibility.Collapsed;

        int w = _currentImage.PixelWidth / 2;
        int h = _currentImage.PixelHeight;

        var leftSub = new CroppedBitmap(_currentImage, new Int32Rect(0, 0, w, h));
        var rightSub = new CroppedBitmap(_currentImage, new Int32Rect(w, 0, w, h));
        var leftWithDot = StereoDotPainter.DrawTargetDot(leftSub);
        var rightWithDot = StereoDotPainter.DrawTargetDot(rightSub);

        PreviewImage.Source = StereoDotPainter.BuildCombinedWithDots(leftWithDot, rightWithDot);
        InfoLabel.Text = $"【現在の状態】 1枚あたり: {w}×{h} px | 結合: {_currentImage.PixelWidth}×{h} px (履歴: {_historyManager.Count}件)";
    }

    private void VersionLabel_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        ShowLicenseDialog();
    }

    private void ShowLicenseDialog()
    {
        string licenseText = LoadEmbeddedLicenseText();

        var dialog = new Window
        {
            Title = $"ライセンス情報 - StereoImageCropper.Cs v{AppVersion}",
            Width = 640,
            Height = 460,
            MinWidth = 420,
            MinHeight = 300,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = this,
            Background = System.Windows.Media.Brushes.White
        };

        var rootGrid = new Grid { Margin = new Thickness(14) };
        rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var licenseBox = new TextBox
        {
            Text = licenseText,
            IsReadOnly = true,
            IsReadOnlyCaretVisible = true,
            TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            FontFamily = new System.Windows.Media.FontFamily("Consolas, Meiryo, sans-serif"),
            FontSize = 13,
            Padding = new Thickness(10),
            BorderBrush = System.Windows.Media.Brushes.Silver,
            BorderThickness = new Thickness(1)
        };
        Grid.SetRow(licenseBox, 0);

        var closeButton = new Button
        {
            Content = "閉じる",
            Width = 100,
            Height = 30,
            Margin = new Thickness(0, 10, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Right,
            IsDefault = true,
            IsCancel = true
        };
        closeButton.Click += (_, _) => dialog.Close();
        Grid.SetRow(closeButton, 1);

        rootGrid.Children.Add(licenseBox);
        rootGrid.Children.Add(closeButton);
        dialog.Content = rootGrid;

        dialog.ShowDialog();
    }

    private static string LoadEmbeddedLicenseText()
    {
        var assembly = Assembly.GetExecutingAssembly();
        string? resourceName = assembly
            .GetManifestResourceNames()
            .FirstOrDefault(name => name.EndsWith("LICENSE.txt", StringComparison.OrdinalIgnoreCase));

        if (resourceName is null)
        {
            return "MIT License\n\nCopyright (c) 2026 ranorat\n\nLICENSE.txt リソースが見つかりませんでした。";
        }

        using Stream? stream = assembly.GetManifestResourceStream(resourceName);
        if (stream is null)
        {
            return "ライセンス情報を読み込めませんでした。";
        }

        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

}
