using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace StereoImageCropper.Cs;

/// <summary>
/// ステレオスコピック用：画像の上部にグレーの余白エリアを追加し、
/// その中に2色（黒丸×白丸）の補助点を描画するクラス
/// </summary>
public static class StereoDotPainter
{
    private const int HeaderHeight = 20;

    /// <summary>
    /// 画像の上部にグレーの余白を結合し、その中央に2色の補助点を描画した画像を返す
    /// </summary>
    public static BitmapSource DrawTargetDot(BitmapSource src)
    {
        int w = src.PixelWidth;
        int h = src.PixelHeight;
        int outH = h + HeaderHeight;

        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawRectangle(Brushes.LightGray, null, new Rect(0, 0, w, HeaderHeight));
            dc.DrawImage(src, new Rect(0, HeaderHeight, w, h));

            double centerX = w / 2.0;
            double dotY = HeaderHeight / 2.0;

            // Java版: blackSize = 10 (半径5), whiteSize = 4 (半径2)
            dc.DrawEllipse(Brushes.Black, null, new Point(centerX, dotY), 5.0, 5.0);
            dc.DrawEllipse(Brushes.White, null, new Point(centerX, dotY), 2.0, 2.0);
        }

        var rtb = new RenderTargetBitmap(w, outH, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(visual);
        rtb.Freeze();
        return rtb;
    }

    /// <summary>
    /// 補助点エリア付きの左右画像を1つの横長画像に結合する
    /// </summary>
    public static BitmapSource BuildCombinedWithDots(BitmapSource leftImg, BitmapSource rightImg)
    {
        int wLeft = leftImg.PixelWidth;
        int wRight = rightImg.PixelWidth;
        int h = Math.Max(leftImg.PixelHeight, rightImg.PixelHeight);

        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawImage(leftImg, new Rect(0, 0, wLeft, leftImg.PixelHeight));
            dc.DrawImage(rightImg, new Rect(wLeft, 0, wRight, rightImg.PixelHeight));
        }

        var rtb = new RenderTargetBitmap(wLeft + wRight, h, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(visual);
        rtb.Freeze();
        return rtb;
    }
}
