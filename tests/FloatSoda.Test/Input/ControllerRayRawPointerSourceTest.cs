using System.Numerics;
using FloatSoda.Engine.Abstractions.Input;
using FloatSoda.Engine.OVR;
using FloatSoda.Geometry;
using FloatSoda.OVR.Overlay;

namespace FloatSoda.Test.Input;

public class ControllerRayRawPointerSourceTest
{
    private static readonly Offset A = new(10, 20);
    private static readonly Offset B = new(30, 40);

    private static List<RawPointerKind> Run(params ControllerRaySample[] samples)
    {
        var queue = new Queue<ControllerRaySample>(samples);
        using var source = new ControllerRayRawPointerSource(queue.Dequeue);
        var kinds = new List<RawPointerKind>();
        source.OnPointerEvent += e => kinds.Add(e.Kind);

        foreach (var _ in samples)
            source.Poll();

        return kinds;
    }

    [Fact]
    public void Poll_入って動いて押して離して出る_順番どおりに通知する() =>
        Assert.Equal(
            [
                RawPointerKind.Enter,
                RawPointerKind.Move,
                RawPointerKind.ButtonDown,
                RawPointerKind.ButtonUp,
                RawPointerKind.Leave,
            ],
            Run(new(null, false), new(A, false), new(B, true), new(B, false), new(null, false))
        );

    [Fact]
    public void Poll_位置が変わらない_Moveを通知しない() =>
        Assert.Equal([RawPointerKind.Enter], Run(new(A, false), new(A, false), new(A, false)));

    [Fact]
    public void Poll_押したまま入る_押し直すまで押下を通知しない() =>
        Assert.Equal(
            [RawPointerKind.Enter, RawPointerKind.ButtonDown],
            Run(new(null, true), new(A, true), new(A, false), new(A, true))
        );

    [Fact]
    public void Poll_押したまま出て戻る_離したことも押したことも通知しない() =>
        Assert.Equal(
            [
                RawPointerKind.Enter,
                RawPointerKind.ButtonDown,
                RawPointerKind.Leave,
                RawPointerKind.Enter,
            ],
            Run(new(A, true), new(null, true), new(A, true), new(A, false))
        );

    [Fact]
    public void GetPoint_始点と向きを指定_レイに沿った点を返す()
    {
        var pointer = new ControllerPointer
        {
            Device = TrackedDevice.RightController,
            Offset = new Vector3(1, 2, 3),
            Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI / 2),
        };

        // -Z を Y軸まわりに +90度回すと -X を向く。
        Assert.True(Vector3.Distance(new Vector3(-1, 2, 3), pointer.GetPoint(2)) < 1e-5f);
    }
}
