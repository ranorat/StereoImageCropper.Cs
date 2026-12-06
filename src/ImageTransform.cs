using System.Windows.Media.Imaging;

namespace StereoImageCropper.Cs;

/// <summary>
/// 画像処理・変換コマンドの抽象化デリゲート
/// </summary>
public delegate BitmapSource ImageTransform(BitmapSource source);
