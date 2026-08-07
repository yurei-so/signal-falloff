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
        private const double SensorVisionBackdropDistanceFromView = 1d;
        private const float SensorVisionBackdropOverscan = 4f;
        private const float GlobalOverlayOpacity = 0.6f;
        private const float MaximumStaticAlpha = 0.14f;
        private const float MaximumScanlineAlpha = 0.08f;
        private const float ScanlineStartStrength = 0.08f;
        private const float GlitchStartStrength = 0.28f;
        private const int StaticFrameHold = 2;
        private const int ScanlineFrameHold = 8;
        private const int GlitchWindowFrames = 90;
        private const int MaterialWarmupFrames = 180;
        private const float WarmupBillboardSize = 0.0001f;

        private static readonly MyStringId SensorVisionBackdropMaterial =
            MyStringId.GetOrCompute("SignalFalloff_SensorVisionBackdrop");
        private static readonly MyStringId SensorVisionForegroundMaterial =
            MyStringId.GetOrCompute("SignalFalloff_SensorVisionForeground");

        private static readonly MyStringId[] ScanlineMaterials =
        {
            MyStringId.GetOrCompute("SignalFalloff_Scanlines_0"),
            MyStringId.GetOrCompute("SignalFalloff_Scanlines_1"),
            MyStringId.GetOrCompute("SignalFalloff_Scanlines_2"),
            MyStringId.GetOrCompute("SignalFalloff_Scanlines_3"),
            MyStringId.GetOrCompute("SignalFalloff_Scanlines_4"),
            MyStringId.GetOrCompute("SignalFalloff_Scanlines_5"),
            MyStringId.GetOrCompute("SignalFalloff_Scanlines_6"),
            MyStringId.GetOrCompute("SignalFalloff_Scanlines_7"),
            MyStringId.GetOrCompute("SignalFalloff_Scanlines_8"),
            MyStringId.GetOrCompute("SignalFalloff_Scanlines_9"),
            MyStringId.GetOrCompute("SignalFalloff_Scanlines_10"),
            MyStringId.GetOrCompute("SignalFalloff_Scanlines_11")
        };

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
        private bool _sensorVisionActive;
        private bool _warmupSubmitted;
        private bool _materialsReady;
        private int _warmupFramesRemaining;
        private IMyShipController _suppressedController;
        private bool _originalShowHorizon;

        public override void BeforeStart()
        {
            if (MyAPIGateway.Utilities.IsDedicated)
                return;

            _ready = true;
            _warmupSubmitted = false;
            _materialsReady = false;
            _warmupFramesRemaining = MaterialWarmupFrames;

            MyLog.Default.WriteLineAndConsole("SignalFalloff: camera static overlay is ready.");
        }

        public override void UpdateAfterSimulation()
        {
            _staticStrength = 0f;
            _sensorVisionActive = false;

            if (!_ready ||
                MyAPIGateway.Session == null ||
                MyAPIGateway.Session.Player == null ||
                MyAPIGateway.Session.Camera == null)
            {
                RestoreVanillaHud();
                return;
            }

            IMyCameraBlock camera = FindActiveCamera();
            if (camera == null)
            {
                _loggedCameraEntityId = 0L;
                RestoreVanillaHud();
                return;
            }

            // Lidar views carry a sparse local scan instead of a video stream.
            // Their separate presentation component owns the screen entirely.
            if (LidarBlockIdentity.IsLidar(camera))
            {
                _loggedCameraEntityId = 0L;
                RestoreVanillaHud();
                return;
            }

            if (SensorVisionBlockIdentity.IsSensorVision(camera))
            {
                _sensorVisionActive = true;
                SuppressVanillaHud();
                if (_loggedCameraEntityId != camera.EntityId)
                {
                    _loggedCameraEntityId = camera.EntityId;
                    MyLog.Default.WriteLineAndConsole(
                        "SignalFalloff: blind sensor vision active; " +
                        "tactical backdrop submitted beneath HUD layers.");
                }
                return;
            }

            RestoreVanillaHud();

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
            if (MyAPIGateway.Session == null ||
                MyAPIGateway.Session.Camera == null)
                return;

            if (!UpdateMaterialWarmup())
                return;

            if (!_sensorVisionActive && _staticStrength <= 0f)
                return;

            IMyCameraBlock currentCamera =
                MyAPIGateway.Session.CameraController as IMyCameraBlock;
            if (currentCamera == null && MyAPIGateway.Session.CameraController != null)
                currentCamera = MyAPIGateway.Session.CameraController.Entity as IMyCameraBlock;
            if (!ReferenceEquals(currentCamera, _activeCamera))
                return;

            _frame++;
            if (_sensorVisionActive)
            {
                SensorVisionDisplaySettings settings =
                    SensorVisionDisplaySettingsStore.Read(_activeCamera);
                DrawSensorVisionBackdrop(settings);
                DrawSensorVisionGrid(settings.ForegroundColor);
                if (settings.App == SensorVisionApp.ArtificialHorizon)
                    DrawArtificialHorizon(settings.ForegroundColor);
                return;
            }

            DrawStatic(_staticStrength);
            DrawScanlines(_staticStrength);
            DrawGlitchBurst(_staticStrength);
        }

        public override void UpdatingStopped()
        {
            _activeCamera = null;
            _loggedCameraEntityId = 0L;
            _staticStrength = 0f;
            _sensorVisionActive = false;
            RestoreVanillaHud();
        }

        protected override void UnloadData()
        {
            _ready = false;
            _activeCamera = null;
            _loggedCameraEntityId = 0L;
            _staticStrength = 0f;
            _sensorVisionActive = false;
            RestoreVanillaHud();
            _warmupSubmitted = false;
            _materialsReady = false;
            _warmupFramesRemaining = 0;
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
            Vector4 color = new Vector4(
                1f,
                1f,
                1f,
                MaximumStaticAlpha * strength * GlobalOverlayOpacity);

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

        private bool UpdateMaterialWarmup()
        {
            if (_materialsReady)
                return true;

            if (!_warmupSubmitted)
            {
                MatrixD cameraMatrix = MyAPIGateway.Session.Camera.WorldMatrix;
                Vector3D position = cameraMatrix.Translation +
                    (cameraMatrix.Forward * OverlayDistanceFromView);

                for (int i = 0; i < StaticMaterials.Length; i++)
                    SubmitWarmupBillboard(StaticMaterials[i], position, cameraMatrix);
                for (int i = 0; i < ScanlineMaterials.Length; i++)
                    SubmitWarmupBillboard(ScanlineMaterials[i], position, cameraMatrix);
                SubmitWarmupBillboard(
                    SensorVisionBackdropMaterial,
                    position,
                    cameraMatrix);
                SubmitWarmupBillboard(
                    SensorVisionForegroundMaterial,
                    position,
                    cameraMatrix);

                _warmupSubmitted = true;
                return false;
            }

            if (_warmupFramesRemaining > 0)
            {
                _warmupFramesRemaining--;
                return false;
            }

            _materialsReady = true;
            MyLog.Default.WriteLineAndConsole(
                "SignalFalloff: camera overlay materials are prewarmed.");
            return true;
        }

        private static void SubmitWarmupBillboard(
            MyStringId material,
            Vector3D position,
            MatrixD cameraMatrix)
        {
            MyTransparentGeometry.AddBillboardOriented(
                material,
                new Vector4(1f, 1f, 1f, 0.001f),
                position,
                (Vector3)cameraMatrix.Left,
                (Vector3)cameraMatrix.Up,
                WarmupBillboardSize,
                WarmupBillboardSize,
                Vector2.Zero,
                MyBillboard.BlendTypeEnum.Standard);
        }

        private static void DrawSensorVisionBackdrop(
            SensorVisionDisplaySettings settings)
        {
            MatrixD cameraMatrix = MyAPIGateway.Session.Camera.WorldMatrix;
            Vector2 viewport = MyAPIGateway.Session.Camera.ViewportSize;
            if (viewport.Y <= 0f)
                return;

            // Camera blocks already reject rotation input in the vanilla
            // controller. A moving grid can nevertheless update the render
            // camera after transparent geometry is submitted, making a
            // viewport-sized near-plane quad expose a diagonal edge for one
            // frame. Move this presentation-only backdrop farther forward and
            // heavily overscan it so that small view-matrix timing deltas never
            // reveal the optical scene.
            double halfHeight = SensorVisionBackdropDistanceFromView *
                Math.Tan(MyAPIGateway.Session.Camera.FovWithZoom * 0.5d);
            double aspectRatio = viewport.X / viewport.Y;
            float width = (float)(halfHeight * 2d * aspectRatio) *
                SensorVisionBackdropOverscan;
            float height = (float)(halfHeight * 2d) *
                SensorVisionBackdropOverscan;
            Vector3D position = cameraMatrix.Translation +
                (cameraMatrix.Forward * SensorVisionBackdropDistanceFromView);

            MyTransparentGeometry.AddBillboardOriented(
                SensorVisionBackdropMaterial,
                settings.BackgroundColor.ToVector4(),
                position,
                (Vector3)cameraMatrix.Left,
                (Vector3)cameraMatrix.Up,
                width,
                height,
                Vector2.Zero,
                MyBillboard.BlendTypeEnum.Standard);
        }

        private static void DrawArtificialHorizon(Color foregroundColor)
        {
            IMyShipController controller =
                MyAPIGateway.Session.ControlledObject as IMyShipController;
            if (controller == null)
                return;

            Vector3D gravity = controller.GetTotalGravity();
            if (gravity.LengthSquared() < 0.000001d)
                return;

            MatrixD cameraMatrix = MyAPIGateway.Session.Camera.WorldMatrix;
            Vector2 viewport = MyAPIGateway.Session.Camera.ViewportSize;
            if (viewport.Y <= 0f)
                return;

            const double foregroundDistance =
                SensorVisionBackdropDistanceFromView * 0.98d;
            double halfHeight = foregroundDistance *
                Math.Tan(MyAPIGateway.Session.Camera.FovWithZoom * 0.5d);
            double halfWidth = halfHeight * (viewport.X / viewport.Y);
            Vector3D worldUp = -Vector3D.Normalize(gravity);
            double rightDot = Vector3D.Dot(cameraMatrix.Right, worldUp);
            double upDot = Vector3D.Dot(cameraMatrix.Up, worldUp);
            double forwardDot = Vector3D.Dot(cameraMatrix.Forward, worldUp);
            double projectedUpLengthSquared =
                (rightDot * rightDot) + (upDot * upDot);

            Vector4 color = foregroundColor.ToVector4();
            Vector3D center = cameraMatrix.Translation +
                (cameraMatrix.Forward * foregroundDistance);

            // Compact fixed aircraft datum, modeled after the vanilla cockpit
            // LCD app instead of the much larger flight HUD furniture.
            float wingWidth = (float)(halfWidth * 0.055d);
            float wingHeight = (float)(halfHeight * 0.0025d);
            float wingOffset = (float)(halfWidth * 0.07d);
            DrawSensorVisionQuad(
                center + (cameraMatrix.Left * wingOffset),
                cameraMatrix.Left,
                cameraMatrix.Up,
                wingWidth,
                wingHeight,
                color);
            DrawSensorVisionQuad(
                center + (cameraMatrix.Right * wingOffset),
                cameraMatrix.Left,
                cameraMatrix.Up,
                wingWidth,
                wingHeight,
                color);
            DrawSensorVisionQuad(
                center - (cameraMatrix.Up * (halfHeight * 0.012d)),
                cameraMatrix.Left,
                cameraMatrix.Up,
                (float)(halfWidth * 0.003d),
                (float)(halfHeight * 0.022d),
                color);

            if (projectedUpLengthSquared < 0.000001d)
                return;

            // Project the gravity plane onto the camera plane. Every ray on
            // this line is perpendicular to gravity, so it is the true visual
            // horizon rather than a decorative roll indicator.
            double offsetScale =
                (-foregroundDistance * forwardDot) /
                projectedUpLengthSquared;
            double offsetX = rightDot * offsetScale;
            double offsetY = upDot * offsetScale;
            if (Math.Abs(offsetX) > halfWidth * 1.2d ||
                Math.Abs(offsetY) > halfHeight * 1.2d)
                return;

            Vector3D horizonCenter = center +
                (cameraMatrix.Right * offsetX) +
                (cameraMatrix.Up * offsetY);
            Vector3D horizonDirection =
                (cameraMatrix.Right * upDot) -
                (cameraMatrix.Up * rightDot);
            horizonDirection.Normalize();
            Vector3D horizonNormal = Vector3D.Cross(
                cameraMatrix.Forward,
                horizonDirection);
            horizonNormal.Normalize();

            DrawSensorVisionQuad(
                horizonCenter,
                horizonDirection,
                horizonNormal,
                (float)(halfWidth * 0.54d),
                (float)(halfHeight * 0.0025d),
                color);

            DrawPitchLadder(
                horizonCenter,
                horizonDirection,
                horizonNormal,
                halfWidth,
                foregroundDistance,
                color);
        }

        private static void DrawSensorVisionGrid(Color foregroundColor)
        {
            MatrixD cameraMatrix = MyAPIGateway.Session.Camera.WorldMatrix;
            Vector2 viewport = MyAPIGateway.Session.Camera.ViewportSize;
            if (viewport.Y <= 0f)
                return;

            const double gridDistance =
                SensorVisionBackdropDistanceFromView * 0.995d;
            double halfHeight = gridDistance *
                Math.Tan(MyAPIGateway.Session.Camera.FovWithZoom * 0.5d);
            double halfWidth = halfHeight * (viewport.X / viewport.Y);
            Vector3D center = cameraMatrix.Translation +
                (cameraMatrix.Forward * gridDistance);
            Vector4 gridColor = foregroundColor.ToVector4();
            gridColor.W = 0.10f;

            const int verticalDivisions = 20;
            const int horizontalDivisions = 12;
            for (int i = -verticalDivisions / 2;
                i <= verticalDivisions / 2;
                i++)
            {
                double normalized = i / (verticalDivisions * 0.5d);
                Vector3D position = center +
                    (cameraMatrix.Right * (halfWidth * normalized));
                DrawSensorVisionQuad(
                    position,
                    cameraMatrix.Left,
                    cameraMatrix.Up,
                    (float)(halfWidth * 0.0008d),
                    (float)(halfHeight * 1.05d),
                    gridColor);
            }

            for (int i = -horizontalDivisions / 2;
                i <= horizontalDivisions / 2;
                i++)
            {
                double normalized = i / (horizontalDivisions * 0.5d);
                Vector3D position = center +
                    (cameraMatrix.Up * (halfHeight * normalized));
                DrawSensorVisionQuad(
                    position,
                    cameraMatrix.Left,
                    cameraMatrix.Up,
                    (float)(halfWidth * 1.05d),
                    (float)(halfHeight * 0.0008d),
                    gridColor);
            }
        }

        private static void DrawPitchLadder(
            Vector3D horizonCenter,
            Vector3D horizonDirection,
            Vector3D screenUp,
            double halfWidth,
            double foregroundDistance,
            Vector4 color)
        {
            int[] pitchAngles = { 10, 20, 30 };
            for (int i = 0; i < pitchAngles.Length; i++)
            {
                double offset = foregroundDistance *
                    Math.Tan(MathHelper.ToRadians(pitchAngles[i]));
                float segmentWidth = (float)(halfWidth *
                    (0.075d - (i * 0.012d)));
                float segmentOffset = (float)(halfWidth * 0.105d);
                float thickness = (float)(halfWidth * 0.0008d);

                DrawPitchPair(
                    horizonCenter + (screenUp * offset),
                    horizonDirection,
                    screenUp,
                    segmentWidth,
                    segmentOffset,
                    thickness,
                    color);
                DrawPitchPair(
                    horizonCenter - (screenUp * offset),
                    horizonDirection,
                    screenUp,
                    segmentWidth,
                    segmentOffset,
                    thickness,
                    color);
            }
        }

        private static void DrawPitchPair(
            Vector3D center,
            Vector3D horizontal,
            Vector3D vertical,
            float segmentWidth,
            float segmentOffset,
            float thickness,
            Vector4 color)
        {
            DrawSensorVisionQuad(
                center + (horizontal * segmentOffset),
                horizontal,
                vertical,
                segmentWidth,
                thickness,
                color);
            DrawSensorVisionQuad(
                center - (horizontal * segmentOffset),
                horizontal,
                vertical,
                segmentWidth,
                thickness,
                color);
        }

        private static void DrawSensorVisionQuad(
            Vector3D position,
            Vector3D horizontal,
            Vector3D vertical,
            float width,
            float height,
            Vector4 color)
        {
            MyTransparentGeometry.AddBillboardOriented(
                SensorVisionForegroundMaterial,
                color,
                position,
                (Vector3)horizontal,
                (Vector3)vertical,
                width,
                height,
                Vector2.Zero,
                MyBillboard.BlendTypeEnum.Standard);
        }

        private void DrawScanlines(float strength)
        {
            float scanlineStrength = Ramp(strength, ScanlineStartStrength);
            if (scanlineStrength <= 0f)
                return;

            scanlineStrength = (float)Math.Sqrt(scanlineStrength);

            MatrixD cameraMatrix;
            float width;
            float height;
            GetOverlayGeometry(out cameraMatrix, out width, out height);
            if (height <= 0f)
                return;

            int materialIndex =
                (_frame / ScanlineFrameHold) % ScanlineMaterials.Length;
            Vector3D position = cameraMatrix.Translation +
                (cameraMatrix.Forward * OverlayDistanceFromView);
            Vector4 color = new Vector4(
                1f,
                1f,
                1f,
                MaximumScanlineAlpha * scanlineStrength * GlobalOverlayOpacity);

            MyTransparentGeometry.AddBillboardOriented(
                ScanlineMaterials[materialIndex],
                color,
                position,
                (Vector3)cameraMatrix.Left,
                (Vector3)cameraMatrix.Up,
                width * 1.02f,
                height * 1.02f,
                Vector2.Zero,
                MyBillboard.BlendTypeEnum.Standard);
        }

        private void DrawGlitchBurst(float strength)
        {
            float glitchStrength = Ramp(strength, GlitchStartStrength);
            if (glitchStrength <= 0f || _activeCamera == null)
                return;

            int window = _frame / GlitchWindowFrames;
            int phase = _frame % GlitchWindowFrames;
            float chance = 0.08f + (0.72f * glitchStrength);
            if (Hash01(_activeCamera.EntityId, window, 17) > chance)
                return;

            int duration = 4 + (int)(Hash01(_activeCamera.EntityId, window, 29) * 8f);
            if (phase >= duration)
                return;

            MatrixD cameraMatrix;
            float screenWidth;
            float screenHeight;
            GetOverlayGeometry(out cameraMatrix, out screenWidth, out screenHeight);
            if (screenHeight <= 0f)
                return;

            int bandCount = 1 + (int)(glitchStrength * 3f);
            for (int band = 0; band < bandCount; band++)
            {
                int salt = 101 + (band * 37);
                float vertical = (Hash01(_activeCamera.EntityId, window, salt) * 1.7f) - 0.85f;
                float horizontal = (Hash01(_activeCamera.EntityId, window, salt + 1) * 2f) - 1f;
                float bandHeight = screenHeight *
                    (0.012f + (Hash01(_activeCamera.EntityId, window, salt + 2) * 0.035f));
                float horizontalOffset = screenWidth * horizontal *
                    (0.006f + (0.035f * glitchStrength));
                Vector3D position = cameraMatrix.Translation +
                    (cameraMatrix.Forward * (OverlayDistanceFromView * 0.99d)) +
                    (cameraMatrix.Up * (vertical * screenHeight * 0.5f)) +
                    (cameraMatrix.Right * horizontalOffset);
                int materialIndex = (window + band) % StaticMaterials.Length;
                float alpha =
                    (0.08f + (0.10f * glitchStrength)) * GlobalOverlayOpacity;

                MyTransparentGeometry.AddBillboardOriented(
                    StaticMaterials[materialIndex],
                    new Vector4(1f, 1f, 1f, alpha),
                    position,
                    (Vector3)cameraMatrix.Left,
                    (Vector3)cameraMatrix.Up,
                    screenWidth * 0.96f,
                    bandHeight,
                    Vector2.Zero,
                    MyBillboard.BlendTypeEnum.Standard);
            }
        }

        private static void GetOverlayGeometry(
            out MatrixD cameraMatrix,
            out float width,
            out float height)
        {
            cameraMatrix = MyAPIGateway.Session.Camera.WorldMatrix;
            Vector2 viewport = MyAPIGateway.Session.Camera.ViewportSize;
            if (viewport.Y <= 0f)
            {
                width = 0f;
                height = 0f;
                return;
            }

            double halfHeight = OverlayDistanceFromView *
                Math.Tan(MyAPIGateway.Session.Camera.FovWithZoom * 0.5d);
            double aspectRatio = viewport.X / viewport.Y;
            width = (float)(halfHeight * 2.1d * aspectRatio);
            height = (float)(halfHeight * 2.1d);
        }

        private static float Ramp(float value, float start)
        {
            if (value <= start)
                return 0f;
            if (value >= 1f)
                return 1f;
            return (value - start) / (1f - start);
        }

        private void SuppressVanillaHud()
        {
            IMyShipController controller =
                MyAPIGateway.Session.ControlledObject as IMyShipController;
            if (!ReferenceEquals(controller, _suppressedController))
            {
                if (_suppressedController != null)
                    _suppressedController.ShowHorizonIndicator =
                        _originalShowHorizon;

                _suppressedController = controller;
                if (_suppressedController != null)
                    _originalShowHorizon =
                        _suppressedController.ShowHorizonIndicator;
            }

            if (_suppressedController != null)
                _suppressedController.ShowHorizonIndicator = false;
        }

        private void RestoreVanillaHud()
        {
            if (_suppressedController != null)
            {
                _suppressedController.ShowHorizonIndicator =
                    _originalShowHorizon;
                _suppressedController = null;
            }
        }

        private static float Hash01(long sourceId, int bucket, int salt)
        {
            uint value = unchecked((uint)sourceId);
            value ^= unchecked((uint)(sourceId >> 32));
            value ^= unchecked((uint)bucket * 0x9E3779B9u);
            value ^= unchecked((uint)salt * 0x85EBCA6Bu);
            value ^= value >> 16;
            value *= 0x7FEB352Du;
            value ^= value >> 15;
            value *= 0x846CA68Bu;
            value ^= value >> 16;
            return (value & 0x00FFFFFFu) / 16777216f;
        }

    }
}
