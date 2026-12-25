using System.Numerics;
using FloatSoda.OVR.Overlay;

namespace FloatSoda.Engine.OVR;

/// <summary>コントローラーから出すレイの設定と、直近の当たり判定の結果を保持します。</summary>
/// <remarks>
/// レイは、コントローラーの原点から<see cref="Offset"/>だけ離れた位置を始点とし、
/// <see cref="Rotation"/>を適用した -Z 方向へ伸びます。
/// 結果はメインスレッドで毎フレーム更新されるため、メインスレッドから読み取ってください。
/// </remarks>
public sealed class ControllerPointer
{
    /// <summary>レイを出すトラッキングデバイスを取得します。</summary>
    public required TrackedDevice Device { get; init; }

    /// <summary>コントローラー基準の、レイの始点を取得します。単位はメートルです。</summary>
    public Vector3 Offset { get; init; } = Vector3.Zero;

    /// <summary>コントローラー基準の、レイの向きを取得します。無回転では -Z 方向を向きます。</summary>
    public Quaternion Rotation { get; init; } = Quaternion.Identity;

    /// <summary>オーバーレイへの入力を有効にするかどうかを取得または設定します。</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>レイの始点から当たった点までの距離を取得します。当たっていないときは<see langword="null"/>です。</summary>
    public float? HitDistance { get; internal set; }

    /// <summary>レイに沿って指定した距離だけ進んだ点を、コントローラー基準の座標で求めます。</summary>
    /// <param name="distance">始点からの距離。単位はメートルです。</param>
    /// <returns>コントローラー基準の座標。</returns>
    public Vector3 GetPoint(float distance) =>
        Offset + Vector3.Transform(-Vector3.UnitZ, Rotation) * distance;
}
