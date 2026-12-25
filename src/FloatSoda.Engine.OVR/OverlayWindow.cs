using FloatSoda.Engine.Abstractions;
using FloatSoda.Engine.Abstractions.Input;
using FloatSoda.Geometry;
using FloatSoda.OVR;
using FloatSoda.OVR.Overlay;
using FloatSoda.Rendering.Layers;

namespace FloatSoda.Engine.OVR;

/// <summary>SteamVRオーバーレイを描画先とする<see cref="IEngineWindow"/>の実装です。</summary>
/// <seealso cref="IOverlay"/>
public class OverlayWindow : IEngineWindow
{
    private readonly Renderer _renderer;
    private readonly Dpm _dpm;
    private readonly ControllerRayRawPointerSource? _raySource;

    // レンダースレッドの Resize が書き、メインスレッドの入力処理が読む。サイズは1つの参照として差し替える。
    private volatile object? _pixelSize;

    /// <summary>このウィンドウが描画先とするOpenVRオーバーレイを取得します。</summary>
    public IOverlay Overlay { get; }

    /// <summary>指定されたオーバーレイを描画先とするウィンドウを作成します。</summary>
    /// <param name="overlay">描画先となるOpenVRオーバーレイ。</param>
    /// <param name="renderer">レイヤーツリーをテクスチャへ描画するレンダラー。</param>
    /// <param name="dpm">ピクセルサイズをオーバーレイの物理幅へ換算する際に使用する密度。</param>
    /// <remarks>
    /// <paramref name="overlay"/>がダッシュボードオーバーレイの場合、入力方式をマウスへ設定し、
    /// SteamVRのレーザーポインター入力を受け取る<see cref="PointerSource"/>を生成します。
    /// それ以外のオーバーレイでは<see cref="PointerSource"/>は<see langword="null"/>のままです。
    /// </remarks>
    public OverlayWindow(IOverlay overlay, Renderer renderer, Dpm dpm)
        : this(overlay, renderer, dpm, null) { }

    /// <summary>コントローラーのレイによる入力を受け取れるウィンドウを作成します。</summary>
    /// <param name="overlay">描画先となるOpenVRオーバーレイ。</param>
    /// <param name="renderer">レイヤーツリーをテクスチャへ描画するレンダラー。</param>
    /// <param name="dpm">ピクセルサイズをオーバーレイの物理幅へ換算する際に使用する密度。</param>
    /// <param name="pointer">
    /// 入力に使うレイ。<see langword="null"/>の場合と、位置を指定できないオーバーレイ(ダッシュボード)では使用しません。
    /// </param>
    public OverlayWindow(IOverlay overlay, Renderer renderer, Dpm dpm, ControllerPointer? pointer)
    {
        Overlay = overlay;
        _renderer = renderer;
        _dpm = dpm;

        // ダッシュボードはSteamVRのレーザーがマウスイベントとして届く。
        // それ以外のオーバーレイは、レイが指定されたときだけ入力を受け取る。
        if (overlay is IDashboardOverlay)
        {
            overlay.Input.Method = VROverlayInputMethod.Mouse;
            overlay.Input.SetMouseScale(renderer.GLView.Size.Width, renderer.GLView.Size.Height);
            PointerSource = new OverlayMouseRawPointerSource(overlay.EventDispatcher);
        }
        else if (pointer is not null && overlay is IMovableOverlay movable)
        {
            var sampler = new ControllerRaySampler(movable, pointer);
            _raySource = new ControllerRayRawPointerSource(() =>
            {
                var size = _pixelSize is SkiaSharp.SKSizeI value ? value : default;
                return sampler.Sample(size, _dpm.ToMeters(size.Width));
            });
            PointerSource = _raySource;
        }
    }

    /// <summary>
    /// 指定されたレイヤーツリーを描画し、結果のテクスチャをオーバーレイへ反映します。
    /// </summary>
    /// <param name="layer">描画するレイヤーツリー。<see langword="null"/>は指定できません。</param>
    /// <remarks>レンダースレッド上で呼び出します。</remarks>
    public void Present(ILayer layer)
    {
        _renderer.Render(layer);

        var texture = new Texture_t
        {
            handle = _renderer.GetTextureHandle(),
            eType = ETextureType.OpenGL,
            eColorSpace = EColorSpace.Auto,
        };

        Overlay.Texture.FromTexture_t(texture);
    }

    /// <summary>
    /// 描画先テクスチャをリサイズし、ピクセル幅と物理密度（dots per meter）から
    /// オーバーレイの物理幅（WidthInMeters = width / dpm）を更新します。
    /// マウス入力を受けるオーバーレイではマウススケールもピクセルサイズへ追従させます。
    /// </summary>
    public void Resize(SkiaSharp.SKSizeI size)
    {
        _renderer.Resize(size.Width, size.Height);
        Overlay.WidthInMeters.Value = _dpm.ToMeters(size.Width);

        _pixelSize = size;

        if (Overlay is IDashboardOverlay)
        {
            Overlay.Input.SetMouseScale(size.Width, size.Height);
        }
    }

    /// <summary>このウィンドウの生ポインター入力源を取得します。</summary>
    /// <value>
    /// ダッシュボードオーバーレイの場合はレーザーポインター入力源、レイを指定した場合はその入力源。
    /// それ以外では<see langword="null"/>です。
    /// </value>
    public IRawPointerSource? PointerSource { get; }

    /// <summary>
    /// このオーバーレイ宛のOpenVRイベントをポーリングし、<see cref="PointerSource"/> へ流します。
    /// メインスレッドから毎フレーム呼びます。入力を持たないオーバーレイでは何もしません。
    /// </summary>
    public void PollInputEvents()
    {
        if (PointerSource is null)
            return;

        Overlay.EventDispatcher.PollEvents();
        _raySource?.Poll();
    }

    /// <summary>このウィンドウの生ポインター入力源とオーバーレイを破棄します。</summary>
    public void Dispose()
    {
        PointerSource?.Dispose();
        Overlay.Dispose();
    }
}
