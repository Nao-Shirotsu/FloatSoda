using System.Numerics;
using FloatSoda.OVR.Overlay;

namespace FloatSoda.Widgets;

/// <summary>作成済みのオーバーレイの表示と配置を、実行中に変更するためのコントローラーです。</summary>
/// <remarks>
/// <see cref="WorldSpaceWindow"/>または<see cref="DeviceTrackedWindow"/>の<c>Controller</c>へ渡して使います。
/// 1つのコントローラーは、同時に1つのウィンドウだけを操作します。
/// 変更は任意のスレッドから行え、OpenVR への反映はレンダースレッドで行われます。
/// </remarks>
public sealed class OverlayController
{
    private readonly Lock _gate = new();
    private IMovableOverlay? _overlay;
    private Action<Action>? _post;
    private bool _visible = true;
    private (Vector3 Position, Quaternion Rotation)? _transform;
    private bool _visibleChanged;
    private bool _transformChanged;
    private bool _flushScheduled;

    /// <summary>オーバーレイを表示するかどうかを取得または設定します。既定は<see langword="true"/>です。</summary>
    /// <remarks>ウィンドウの作成前に<see langword="false"/>を設定すると、非表示のまま作成します。</remarks>
    public bool Visible
    {
        get
        {
            lock (_gate)
                return _visible;
        }
        set
        {
            lock (_gate)
            {
                if (_visible == value)
                    return;
                _visible = value;
                _visibleChanged = true;
                ScheduleFlush();
            }
        }
    }

    /// <summary>オーバーレイの位置と回転をまとめて変更します。</summary>
    /// <param name="position">新しい位置。基準はウィンドウの種類に従います。</param>
    /// <param name="rotation">新しい回転。</param>
    /// <remarks>一度呼び出すと、ウィンドウの定義で指定した位置と回転より優先されます。</remarks>
    public void SetTransform(Vector3 position, Quaternion rotation)
    {
        lock (_gate)
        {
            if (_transform == (position, rotation))
                return;
            _transform = (position, rotation);
            _transformChanged = true;
            ScheduleFlush();
        }
    }

    /// <summary>操作対象のオーバーレイを設定し、保持している状態を反映します。レンダースレッドで呼び出します。</summary>
    internal void Attach(IMovableOverlay overlay, Action<Action> post)
    {
        lock (_gate)
        {
            _overlay = overlay;
            _post = post;
            _flushScheduled = false;
            _visibleChanged = true;
            _transformChanged = _transform is not null;
        }

        Flush();
    }

    private void ScheduleFlush()
    {
        if (_post is null || _flushScheduled)
            return;
        _flushScheduled = true;
        _post(Flush);
    }

    private void Flush()
    {
        IMovableOverlay? overlay;
        bool? visible;
        (Vector3 Position, Quaternion Rotation)? transform;

        lock (_gate)
        {
            _flushScheduled = false;
            overlay = _overlay;
            visible = _visibleChanged ? _visible : null;
            transform = _transformChanged ? _transform : null;
            _visibleChanged = false;
            _transformChanged = false;
        }

        if (overlay is null)
            return;

        // 表示する瞬間に古い位置で見えないよう、位置を先に反映する。
        if (transform is { } value)
            overlay.Transform.Set(value.Position, value.Rotation);
        if (visible is { } show)
            overlay.Visibility.Visible = show;
    }
}
