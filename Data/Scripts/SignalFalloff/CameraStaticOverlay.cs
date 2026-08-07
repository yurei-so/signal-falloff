using System;
using Sandbox.ModAPI;
using SignalFalloff.Core;
using VRage.Game;
using VRage.Game.Components;
using VRage.Utils;
using VRageMath;
using VRageRender;

namespace SignalFalloff
{
    [MySessionComponentDescriptor(MyUpdateOrder.AfterSimulation)]
    public sealed class CameraStaticOverlay : MySessionComponentBase
    {
        private const double LocalRangeMeters = 250d;
        private const double MaximumRemoteRangeMeters = 50000d;
        private const double OverlayDistanceFromView = 0.1d;
        private const float MaximumStaticAlpha = 0.14f;
        private const int StaticFrameHold = 2;

        private static readonly MyStringId[] StaticMaterials =
        {
            MyStringId.GetOrCompute("SignalFalloff_Static_0"),
            MyStringId.GetOrCompute("SignalFalloff_Static_1"),
            MyStringId.GetOrCompute("SignalFalloff_Static_2"),
            MyStringId.GetOrCompute("SignalFalloff_Static_3"),
            MyStringId.GetOrCompute("SignalFalloff_Static_4"),
            MyStringId.GetOrCompute("SignalFalloff_Static_5"),
            MyStringId.GetOrCompute("SignalFalloff_Static_6"),
            MyStringId.GetOrCompute("SignalFalloff_Static_7"),
            MyStringId.GetOrCompute("SignalFalloff_Static_8"),
            MyStringId.GetOrCompute("SignalFalloff_Static_9"),
            MyStringId.GetOrCompute("SignalFalloff_Static_10"),
            MyStringId.GetOrCompute("SignalFalloff_Static_11")
        };

        private IMyCameraBlock _activeCamera;
        private bool _ready;
        private int _frame;
        private long _loggedCameraEntityId;
        private float _staticStrength;

        public override void BeforeStart()
        {
            if (MyAPIGateway.Utilities.IsDedicated)
                return;

            _ready = true;

            MyLog.Default.WriteLineAndConsole("SignalFalloff: camera static overlay is ready.");
        }

        public override void UpdateAfterSimulation()
        {
            _staticStrength = 0f;

            if (!_ready ||
                MyAPIGateway.Session == null ||
                MyAPIGateway.Session.Player == null ||
                MyAPIGateway.Session.Camera == null)
                return;

            IMyCameraBlock camera = FindActiveCamera();
            if (camera == null)
            {
                _loggedCameraEntityId = 0L;
                return;
            }

            Vector3D receiverPosition = MyAPIGateway.Session.Player.Character != null
                ? MyAPIGateway.Session.Player.Character.GetPosition()
                : MyAPIGateway.Session.Player.GetPosition();

            double distanceMeters = Vector3D.Distance(receiverPosition, camera.GetPosition());
            if (_loggedCameraEntityId != camera.EntityId)
            {
                _loggedCameraEntityId = camera.EntityId;
                MyLog.Default.WriteLineAndConsole(
                    "SignalFalloff: active local camera detected at " +
                    Math.Round(distanceMeters) + " m.");
            }

            if (distanceMeters <= LocalRangeMeters)
                return;

            double quality = SignalLink.CalculateQuality(
                distanceMeters - LocalRangeMeters,
                MaximumRemoteRangeMeters);
            _staticStrength = (float)(1d - quality);
        }

        public override void Draw()
        {
            if (_staticStrength <= 0f ||
                MyAPIGateway.Session == null ||
                MyAPIGateway.Session.Camera == null)
                return;

            IMyCameraBlock currentCamera =
                MyAPIGateway.Session.CameraController as IMyCameraBlock;
            if (currentCamera == null && MyAPIGateway.Session.CameraController != null)
                currentCamera = MyAPIGateway.Session.CameraController.Entity as IMyCameraBlock;
            if (!ReferenceEquals(currentCamera, _activeCamera))
                return;

            _frame++;
            DrawStatic(_staticStrength);
        }

        public override void UpdatingStopped()
        {
            _activeCamera = null;
            _loggedCameraEntityId = 0L;
            _staticStrength = 0f;
        }

        protected override void UnloadData()
        {
            _ready = false;
            _activeCamera = null;
            _loggedCameraEntityId = 0L;
            _staticStrength = 0f;
        }

        private IMyCameraBlock FindActiveCamera()
        {
            // Camera blocks are fat blocks inside grids and are not returned by
            // the global entity enumeration. The active view controller is the
            // authoritative local-player source for this check.
            _activeCamera = MyAPIGateway.Session.CameraController as IMyCameraBlock;
            if (_activeCamera == null && MyAPIGateway.Session.CameraController != null)
                _activeCamera = MyAPIGateway.Session.CameraController.Entity as IMyCameraBlock;

            if (_activeCamera != null &&
                (_activeCamera.Closed || _activeCamera.MarkedForClose))
                _activeCamera = null;

            return _activeCamera;
        }

        private void DrawStatic(float strength)
        {
            if (strength <= 0f)
                return;
            if (strength > 1f)
                strength = 1f;

            MatrixD cameraMatrix = MyAPIGateway.Session.Camera.WorldMatrix;
            Vector2 viewport = MyAPIGateway.Session.Camera.ViewportSize;
            if (viewport.Y <= 0f)
                return;

            double halfHeight = OverlayDistanceFromView *
                Math.Tan(MyAPIGateway.Session.Camera.FovWithZoom * 0.5d);
            double aspectRatio = viewport.X / viewport.Y;
            float width = (float)(halfHeight * 2.1d * aspectRatio);
            float height = (float)(halfHeight * 2.1d);
            Vector3D position = cameraMatrix.Translation +
                (cameraMatrix.Forward * OverlayDistanceFromView);
            int materialIndex = (_frame / StaticFrameHold) % StaticMaterials.Length;
            Vector4 color = new Vector4(1f, 1f, 1f, MaximumStaticAlpha * strength);

            MyTransparentGeometry.AddBillboardOriented(
                StaticMaterials[materialIndex],
                color,
                position,
                (Vector3)cameraMatrix.Left,
                (Vector3)cameraMatrix.Up,
                width,
                height,
                Vector2.Zero,
                MyBillboard.BlendTypeEnum.Standard);
        }

    }
}
