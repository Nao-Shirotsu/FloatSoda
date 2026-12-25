using System.Numerics;
using FloatSoda.OVR.Overlay;

namespace FloatSoda.OVR.Test.Overlay;

public class OverlayRaycastTest
{
    private static readonly Matrix4x4 InFront = Matrix4x4.CreateTranslation(0f, 1f, -2f);

    [Fact]
    public void Intersect_中央へ向けたレイ_中央の位置と距離を返す()
    {
        var hit = OverlayRaycast.Intersect(new(0, 1, 0), new(0, 0, -5), InFront, 1f, 0.5f);

        Assert.Equal(new OverlayRaycastHit(new Vector2(0.5f, 0.5f), 2f), hit);
    }

    [Fact]
    public void Intersect_右上へ向けたレイ_左上原点で右上寄りの位置を返す()
    {
        var hit = OverlayRaycast.Intersect(new(0.4f, 1.2f, 0), new(0, 0, -1), InFront, 1f, 0.5f);

        Assert.Equal(0.9f, hit!.Value.Position.X, 1e-4f);
        Assert.Equal(0.1f, hit.Value.Position.Y, 1e-4f);
    }

    [Fact]
    public void Intersect_回転したオーバーレイ_オーバーレイの座標軸で位置を返す()
    {
        // 左を向いて(+X側から見て)置いた板へ、+X側からレイを当てる。
        var pose = Matrix4x4.CreateFromAxisAngle(Vector3.UnitY, MathF.PI / 2);

        var hit = OverlayRaycast.Intersect(new(3, 0, -0.25f), new(-1, 0, 0), pose, 1f, 1f);

        Assert.Equal(0.75f, hit!.Value.Position.X, 1e-4f);
        Assert.Equal(3f, hit.Value.Distance, 1e-4f);
    }

    [Theory]
    [InlineData(0.51f, 1f, 0f, -1f)] // 右へ外れる
    [InlineData(0f, 1.26f, 0f, -1f)] // 上へ外れる
    [InlineData(0f, 1f, 0f, 1f)] // 反対を向く
    [InlineData(0f, 1f, -4f, 1f)] // 裏側から当てる
    public void Intersect_当たらないレイ_nullを返す(float x, float y, float z, float directionZ) =>
        Assert.Null(
            OverlayRaycast.Intersect(new(x, y, z), new(0, 0, directionZ), InFront, 1f, 0.5f)
        );

    [Fact]
    public void Intersect_大きさがゼロ_nullを返す() =>
        Assert.Null(OverlayRaycast.Intersect(new(0, 1, 0), new(0, 0, -1), InFront, 0f, 0f));
}
