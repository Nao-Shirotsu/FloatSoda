using System.Numerics;
using System.Runtime.InteropServices;
using FloatSoda.Geometry;
using FloatSoda.OVR;
using FloatSoda.OVR.Math;
using FloatSoda.OVR.Overlay;
using SkiaSharp;

namespace FloatSoda.Engine.OVR;

/// <summary>OpenVR からコントローラーの姿勢とトリガーを読み、オーバーレイ上の当たり位置を求めます。</summary>
internal sealed class ControllerRaySampler(IMovableOverlay overlay, ControllerPointer pointer)
{
    private const ulong TriggerMask = 1UL << (int)EVRButtonId.k_EButton_SteamVR_Trigger;

    private static readonly uint ControllerStateSize = (uint)Marshal.SizeOf<VRControllerState_t>();

    private readonly TrackedDevicePose_t[] _poses = new TrackedDevicePose_t[
        OpenVR.k_unMaxTrackedDeviceCount
    ];

    public ControllerRaySample Sample(SKSizeI pixelSize, float widthInMeters)
    {
        pointer.HitDistance = null;

        var deviceIndex = pointer.Device.ResolveIndex();
        if (deviceIndex >= _poses.Length)
            return default;

        var state = new VRControllerState_t();
        var isPressed =
            OpenVR.System.GetControllerState(deviceIndex, ref state, ControllerStateSize)
            && (state.ulButtonPressed & TriggerMask) != 0;

        // 当たらないときもボタンの状態は返す。押したまま領域へ入った場合に、押下とみなさないため。
        if (!pointer.Enabled || pixelSize.IsEmpty || !overlay.Visibility.Visible)
            return new ControllerRaySample(null, isPressed);

        var origin = overlay.Transform is WorldOverlayTransform world
            ? world.Origin
            : ETrackingUniverseOrigin.TrackingUniverseStanding;
        OpenVR.System.GetDeviceToAbsoluteTrackingPose(origin, 0f, _poses);

        if (GetPose(deviceIndex) is not { } controller || GetOverlayPose() is not { } overlayPose)
            return new ControllerRaySample(null, isPressed);

        var hit = OverlayRaycast.Intersect(
            Vector3.Transform(pointer.Offset, controller),
            Vector3.TransformNormal(
                Vector3.Transform(-Vector3.UnitZ, pointer.Rotation),
                controller
            ),
            overlayPose,
            widthInMeters,
            widthInMeters * pixelSize.Height / pixelSize.Width
        );
        if (hit is not { } result)
            return new ControllerRaySample(null, isPressed);

        pointer.HitDistance = result.Distance;
        return new ControllerRaySample(
            new Offset(
                result.Position.X * pixelSize.Width,
                result.Position.Y * pixelSize.Height
            ),
            isPressed
        );
    }

    private Matrix4x4? GetPose(uint deviceIndex) =>
        deviceIndex < _poses.Length && _poses[deviceIndex].bPoseIsValid
            ? _poses[deviceIndex].mDeviceToAbsoluteTracking.ToMatrix4x4()
            : null;

    private Matrix4x4? GetOverlayPose()
    {
        var local =
            Matrix4x4.CreateFromQuaternion(overlay.Transform.Rotation)
            * Matrix4x4.CreateTranslation(overlay.Transform.Position);

        return overlay.Transform is DeviceTrackedOverlayTransform tracked
            ? GetPose(tracked.Target.ResolveIndex()) is { } device
                ? local * device
                : null
            : local;
    }
}
