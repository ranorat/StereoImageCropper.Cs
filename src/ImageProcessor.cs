using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace StereoImageCropper.Cs;

/// <summary>
/// ステレオスコピック画像の回転・クロップ・入れ替えなどの純粋な画像処理を担当するクラス
/// </summary>
public static class ImageProcessor
{
    private static BitmapSource EnsureBgra32(BitmapSource src)
    {
        if (src.Format == PixelFormats.Bgra32)
        {
            if (!src.IsFrozen) src.Freeze();
            return src;
        }

        var converted = new FormatConvertedBitmap(src, PixelFormats.Bgra32, null, 0);
        converted.Freeze();
        return converted;
    }

    private static BitmapSource SubImage(BitmapSource src, int x, int y, int width, int height)
    {
        int safeX = Math.Clamp(x, 0, Math.Max(0, src.PixelWidth - 1));
        int safeY = Math.Clamp(y, 0, Math.Max(0, src.PixelHeight - 1));
        int safeW = Math.Clamp(width, 1, src.PixelWidth - safeX);
        int safeH = Math.Clamp(height, 1, src.PixelHeight - safeY);

        var cropped = new CroppedBitmap(src, new Int32Rect(safeX, safeY, safeW, safeH));
        var wb = new WriteableBitmap(cropped);
        wb.Freeze();
        return wb;
    }

    // 4辺通常クロップ（c: [上, 下, 左, 右]）
    public static BitmapSource CropOnly(BitmapSource currentImage, int[] c)
    {
        int w = currentImage.PixelWidth / 2;
        int h = currentImage.PixelHeight;

        var left = SubImage(currentImage, 0, 0, w, h);
        var right = SubImage(currentImage, w, 0, w, h);

        var cl = SubImage(left, c[2], c[0], w - c[2] - c[3], h - c[0] - c[1]);
        var cr = SubImage(right, c[2], c[0], w - c[2] - c[3], h - c[0] - c[1]);

        return BuildCombinedImage(cl, cr);
    }

    // 上下左右対称クロップ
    public static BitmapSource MirrorCrop(BitmapSource currentImage, int[] c)
    {
        int w = currentImage.PixelWidth / 2;
        int h = currentImage.PixelHeight;
        int targetW = w - c[2] - c[3];
        int targetH = h - c[0] - c[1];

        var left = SubImage(currentImage, 0, 0, w, h);
        var right = SubImage(currentImage, w, 0, w, h);

        var cl = SubImage(left, c[2], c[0], targetW, targetH);
        var cr = SubImage(right, c[3], c[1], targetW, targetH);

        return BuildCombinedImage(cl, cr);
    }

    // 左右の場所入れ替え
    public static BitmapSource SwapOnly(BitmapSource currentImage)
    {
        int halfWidth = currentImage.PixelWidth / 2;
        int height = currentImage.PixelHeight;

        var currentLeft = SubImage(currentImage, 0, 0, halfWidth, height);
        var currentRight = SubImage(currentImage, halfWidth, 0, halfWidth, height);

        return BuildCombinedImage(currentRight, currentLeft);
    }

    // 左右同時回転
    public static BitmapSource Rotate(BitmapSource currentImage, bool isRight)
    {
        int halfWidth = currentImage.PixelWidth / 2;
        int height = currentImage.PixelHeight;

        var currentLeft = SubImage(currentImage, 0, 0, halfWidth, height);
        var currentRight = SubImage(currentImage, halfWidth, 0, halfWidth, height);

        var rotatedLeft = RotateImage(currentLeft, isRight);
        var rotatedRight = RotateImage(currentRight, isRight);

        return BuildCombinedImage(rotatedLeft, rotatedRight);
    }

    // 画像を90度回転させる補助メソッド
    private static BitmapSource RotateImage(BitmapSource src, bool isRight)
    {
        double angle = isRight ? 90.0 : -90.0;
        var transformed = new TransformedBitmap(src, new RotateTransform(angle));
        var wb = new WriteableBitmap(transformed);
        wb.Freeze();
        return wb;
    }

    // 左右のパーツ画像を1つの横長画像に結合する
    public static BitmapSource BuildCombinedImage(BitmapSource leftImg, BitmapSource rightImg)
    {
        var l = EnsureBgra32(leftImg);
        var r = EnsureBgra32(rightImg);

        int w = l.PixelWidth;
        int h = l.PixelHeight;
        int totalW = w * 2;
        const int bytesPerPixel = 4; // Bgra32
        int strideL = w * bytesPerPixel;
        int strideR = r.PixelWidth * bytesPerPixel;
        int strideOut = totalW * bytesPerPixel;

        byte[] pixelsL = new byte[strideL * h];
        byte[] pixelsR = new byte[strideR * r.PixelHeight];
        l.CopyPixels(pixelsL, strideL, 0);
        r.CopyPixels(pixelsR, strideR, 0);

        byte[] outPixels = new byte[strideOut * h];
        int copyH = Math.Min(h, r.PixelHeight);
        int copyW = Math.Min(w, r.PixelWidth) * bytesPerPixel;

        for (int y = 0; y < h; y++)
        {
            Buffer.BlockCopy(pixelsL, y * strideL, outPixels, y * strideOut, strideL);
            if (y < copyH)
            {
                Buffer.BlockCopy(pixelsR, y * strideR, outPixels, y * strideOut + strideL, copyW);
            }
        }

        var combined = new WriteableBitmap(totalW, h, l.DpiX, l.DpiY, PixelFormats.Bgra32, null);
        combined.WritePixels(new Int32Rect(0, 0, totalW, h), outPixels, strideOut, 0);
        combined.Freeze();
        return combined;
    }

    // 履歴保存用のディープコピー作成
    public static BitmapSource DeepCopy(BitmapSource img)
    {
        var wb = new WriteableBitmap(img);
        wb.Freeze();
        return wb;
    }

    // 選択クロップ実行
    public static BitmapSource ExecuteSelectiveCrop(BitmapSource currentImage, string mode, int val)
    {
        int w = currentImage.PixelWidth / 2;
        int h = currentImage.PixelHeight;

        var left = SubImage(currentImage, 0, 0, w, h);
        var right = SubImage(currentImage, w, 0, w, h);

        return mode switch
        {
            "outer" => BuildCombinedImage(SubImage(left, val, 0, w - val, h), SubImage(right, 0, 0, w - val, h)),
            "inner" => BuildCombinedImage(SubImage(left, 0, 0, w - val, h), SubImage(right, val, 0, w - val, h)),
            "leftleft" => BuildCombinedImage(SubImage(left, val, 0, w - val, h), SubImage(right, val, 0, w - val, h)),
            "rightright" => BuildCombinedImage(SubImage(left, 0, 0, w - val, h), SubImage(right, 0, 0, w - val, h)),
            "tlbr" => BuildCombinedImage(SubImage(left, 0, val, w, h - val), SubImage(right, 0, 0, w, h - val)),
            "bltr" => BuildCombinedImage(SubImage(left, 0, 0, w, h - val), SubImage(right, 0, val, w, h - val)),
            "toptop" => BuildCombinedImage(SubImage(left, 0, val, w, h - val), SubImage(right, 0, val, w, h - val)),
            "botbot" => BuildCombinedImage(SubImage(left, 0, 0, w, h - val), SubImage(right, 0, 0, w, h - val)),
            _ => DeepCopy(currentImage)
        };
    }
}
