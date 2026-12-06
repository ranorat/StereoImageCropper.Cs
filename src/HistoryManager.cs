using System.Windows.Media.Imaging;

namespace StereoImageCropper.Cs;

/// <summary>
/// 画像のUndo/Redo履歴と状態を管理するクラス
/// </summary>
public class HistoryManager(int maxHistorySize = 20)
{
    private readonly LinkedList<BitmapSource> _undoStack = new();
    private readonly LinkedList<BitmapSource> _redoStack = new();
    private readonly int _maxHistorySize = Math.Max(1, maxHistorySize);

    public int Count => _undoStack.Count;
    public bool CanUndo => _undoStack.Count > 0;
    public bool CanRedo => _redoStack.Count > 0;

    private static BitmapSource FreezeCopy(BitmapSource src)
    {
        if (src.IsFrozen) return src;
        var copy = new WriteableBitmap(src);
        copy.Freeze();
        return copy;
    }

    /// <summary>
    /// 現在の画像状態を履歴スタックに保存します
    /// </summary>
    public void Push(BitmapSource? image)
    {
        if (image is null) return;

        if (_undoStack.Count >= _maxHistorySize)
        {
            _undoStack.RemoveLast();
        }

        _undoStack.AddFirst(FreezeCopy(image));
        _redoStack.Clear();
    }

    /// <summary>
    /// 1つ前の状態を復元します
    /// </summary>
    public BitmapSource Undo(BitmapSource current)
    {
        if (!CanUndo) return current;

        _redoStack.AddFirst(FreezeCopy(current));
        var prev = _undoStack.First!.Value;
        _undoStack.RemoveFirst();
        return prev;
    }

    /// <summary>
    /// やり直し状態を復元します
    /// </summary>
    public BitmapSource Redo(BitmapSource current)
    {
        if (!CanRedo) return current;

        _undoStack.AddFirst(FreezeCopy(current));
        var next = _redoStack.First!.Value;
        _redoStack.RemoveFirst();
        return next;
    }

    public void Clear()
    {
        _undoStack.Clear();
        _redoStack.Clear();
    }
}
