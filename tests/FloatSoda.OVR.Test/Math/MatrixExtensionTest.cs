using System.Numerics;
using FloatSoda.OVR.Math;

namespace FloatSoda.OVR.Test.Math;

public class MatrixExtensionTest
{
    private static readonly Matrix4x4 Pose =
        Matrix4x4.CreateFromQuaternion(Quaternion.CreateFromYawPitchRoll(0.4f, -0.9f, 0.2f))
        * Matrix4x4.CreateTranslation(1f, 2f, 3f);

    [Fact]
    public void ToHmdMatrix34_t_回転と平行移動を含む行列_OpenVRの列ベクトル規約で同じ点へ写す()
    {
        var point = new Vector3(0.3f, -0.7f, 1.1f);
        var expected = Vector3.Transform(point, Pose);

        var m = Pose.ToHmdMatrix34_t();
        var actual = new Vector3(
            m.m0 * point.X + m.m1 * point.Y + m.m2 * point.Z + m.m3,
            m.m4 * point.X + m.m5 * point.Y + m.m6 * point.Z + m.m7,
            m.m8 * point.X + m.m9 * point.Y + m.m10 * point.Z + m.m11
        );

        Assert.True(Vector3.Distance(expected, actual) < 1e-5f, $"{expected} != {actual}");
    }

    [Fact]
    public void ToMatrix4x4_ToHmdMatrix34_tの結果を渡す_元の行列へ戻る() =>
        Assert.Equal(Pose, Pose.ToHmdMatrix34_t().ToMatrix4x4());
}
