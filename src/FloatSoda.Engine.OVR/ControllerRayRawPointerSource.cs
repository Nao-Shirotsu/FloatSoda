using FloatSoda.Engine.Abstractions.Input;
using FloatSoda.Geometry;

namespace FloatSoda.Engine.OVR;

/// <summary>1フレーム分の、レイの当たり位置とボタンの状態を表します。</summary>
/// <param name="Position">当たった位置のピクセル座標（原点左上）。当たっていないときは<see langword="null"/>。</param>
/// <param name="IsPressed">主ボタンが押されているかどうか。</param>
public readonly record struct ControllerRaySample(Offset? Position, bool IsPressed);

/// <summary>コントローラーのレイを毎フレーム調べ、<see cref="RawPointerEvent"/>の列へ変換する入力源です。</summary>
/// <remarks>
/// SteamVR のマウス入力を使わないため、ゲーム側のコントローラー入力を奪いません。
/// ボタンを押したまま領域へ入った場合、いったん離して押し直すまで<see cref="RawPointerKind.ButtonDown"/>を通知しません。
/// </remarks>
/// <param name="sample">現在の状態を取得する処理。<see cref="Poll"/>のたびに1回呼び出されます。</param>
public sealed class ControllerRayRawPointerSource(Func<ControllerRaySample> sample)
    : IRawPointerSource
{
    private Offset? _lastPosition;
    private bool _wasPressed;
    private bool _isDown;

    /// <inheritdoc />
    public event Action<RawPointerEvent>? OnPointerEvent;

    /// <summary>現在の状態を1回調べ、前回からの変化を通知します。</summary>
    public void Poll()
    {
        var (position, isPressed) = sample();
        var pressedNow = isPressed && !_wasPressed;
        _wasPressed = isPressed;

        if (position is not { } current)
        {
            if (_lastPosition is { } last)
                Raise(RawPointerKind.Leave, last);

            _lastPosition = null;
            _isDown = false;
            return;
        }

        if (_lastPosition is null)
            Raise(RawPointerKind.Enter, current);
        else if (_lastPosition != current)
            Raise(RawPointerKind.Move, current);

        _lastPosition = current;

        if (pressedNow)
        {
            _isDown = true;
            Raise(RawPointerKind.ButtonDown, current);
        }
        else if (!isPressed && _isDown)
        {
            _isDown = false;
            Raise(RawPointerKind.ButtonUp, current);
        }
    }

    private void Raise(RawPointerKind kind, Offset position) =>
        OnPointerEvent?.Invoke(new RawPointerEvent(kind, position));

    /// <summary>通知先をすべて解除します。</summary>
    public void Dispose() => OnPointerEvent = null;
}
