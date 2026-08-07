using System;
using Sandbox.ModAPI;
using VRage.Game;
using VRage.Utils;
using VRageMath;
using VRageRender;

namespace SignalFalloff
{
    internal static class SensorVisionRenderer
    {
        public const double BackdropDistanceFromView = 1d;
        private const float BackdropOverscan = 4f;
        private const double GridDistanceFromView =
            BackdropDistanceFromView * 0.995d;
        private const double ForegroundDistanceFromView =
            BackdropDistanceFromView * 0.98d;

        public static readonly MyStringId BackdropMaterial =
            MyStringId.GetOrCompute("SignalFalloff_SensorVisionBackdrop");
        public static readonly MyStringId ForegroundMaterial =
            MyStringId.GetOrCompute("SignalFalloff_SensorVisionForeground");

        public static void Draw(SensorVisionDisplaySettings settings)
        {
            MatrixD cameraMatrix = MyAPIGateway.Session.Camera.WorldMatrix;
            Vector2 viewport = MyAPIGateway.Session.Camera.ViewportSize;
            if (viewport.Y <= 0f)
                return;

            DrawBackdrop(settings, cameraMatrix, viewport);

            var gridCanvas = new SensorVisionCanvas(
                cameraMatrix,
                viewport,
                GridDistanceFromView,
                MyAPIGateway.Session.Camera.FovWithZoom,
                ForegroundMaterial);
            DrawGrid(gridCanvas, settings.ForegroundColor);

            var appCanvas = new SensorVisionCanvas(
                cameraMatrix,
                viewport,
                ForegroundDistanceFromView,
                MyAPIGateway.Session.Camera.FovWithZoom,
                ForegroundMaterial);
            SensorVisionFrameModel frame =
                SensorVisionFrameModelBuilder.Capture(cameraMatrix);
            DrawApplication(appCanvas, frame, settings);
        }

        private static void DrawApplication(
            SensorVisionCanvas canvas,
            SensorVisionFrameModel frame,
            SensorVisionDisplaySettings settings)
        {
            switch (settings.App)
            {
                case SensorVisionApp.ArtificialHorizon:
                    DrawArtificialHorizon(canvas, frame, settings.ForegroundColor);
                    break;
                case SensorVisionApp.TacticalBlank:
                default:
                    break;
            }
        }

        private static void DrawBackdrop(
            SensorVisionDisplaySettings settings,
            MatrixD cameraMatrix,
            Vector2 viewport)
        {
            double halfHeight = BackdropDistanceFromView *
                Math.Tan(MyAPIGateway.Session.Camera.FovWithZoom * 0.5d);
            double aspectRatio = viewport.X / viewport.Y;
            float width = (float)(halfHeight * 2d * aspectRatio) *
                BackdropOverscan;
            float height = (float)(halfHeight * 2d) * BackdropOverscan;
            Vector3D position = cameraMatrix.Translation +
                (cameraMatrix.Forward * BackdropDistanceFromView);

            MyTransparentGeometry.AddBillboardOriented(
                BackdropMaterial,
                settings.BackgroundColor.ToVector4(),
                position,
                (Vector3)cameraMatrix.Left,
                (Vector3)cameraMatrix.Up,
                width,
                height,
                Vector2.Zero,
                MyBillboard.BlendTypeEnum.Standard);
        }

        private static void DrawGrid(
            SensorVisionCanvas canvas,
            Color foregroundColor)
        {
            Vector4 color = foregroundColor.ToVector4();
            color.W = 0.10f;
            const int verticalDivisions = 20;
            const int horizontalDivisions = 12;

            for (int i = -verticalDivisions / 2;
                i <= verticalDivisions / 2;
                i++)
            {
                float x = i / (verticalDivisions * 0.5f);
                canvas.DrawLine(
                    new Vector2(x, -1f),
                    new Vector2(x, 1f),
                    0.0008f,
                    color);
            }

            for (int i = -horizontalDivisions / 2;
                i <= horizontalDivisions / 2;
                i++)
            {
                float y = i / (horizontalDivisions * 0.5f);
                canvas.DrawLine(
                    new Vector2(-1f, y),
                    new Vector2(1f, y),
                    0.0008f,
                    color);
            }
        }

        private static void DrawArtificialHorizon(
            SensorVisionCanvas canvas,
            SensorVisionFrameModel frame,
            Color foregroundColor)
        {
            Vector4 color = foregroundColor.ToVector4();

            // Fixed aircraft datum.
            canvas.DrawRect(new Vector2(-0.07f, 0f),
                new Vector2(0.055f, 0.0025f), color);
            canvas.DrawRect(new Vector2(0.07f, 0f),
                new Vector2(0.055f, 0.0025f), color);
            canvas.DrawRect(new Vector2(0f, -0.012f),
                new Vector2(0.003f, 0.022f), color);

            if (!frame.HasGravity)
                return;

            double rightDot = frame.GravityDirectionInView.X;
            double upDot = frame.GravityDirectionInView.Y;
            double forwardDot = frame.GravityDirectionInView.Z;
            double projectedLengthSquared =
                (rightDot * rightDot) + (upDot * upDot);
            if (projectedLengthSquared < 0.000001d)
                return;

            double offsetScale =
                (-canvas.Distance * forwardDot) /
                projectedLengthSquared;
            Vector2 center = new Vector2(
                (float)((rightDot * offsetScale) / canvas.HalfWidth),
                (float)((upDot * offsetScale) / canvas.HalfHeight));
            if (Math.Abs(center.X) > 1.2f || Math.Abs(center.Y) > 1.2f)
                return;

            Vector2 direction = new Vector2((float)upDot, (float)-rightDot);
            direction.Normalize();
            Vector2 screenUp = new Vector2(-direction.Y, direction.X);

            canvas.DrawLine(
                center - (direction * 0.54f),
                center + (direction * 0.54f),
                0.0025f,
                color);
            DrawPitchLadder(canvas, center, direction, screenUp, color);
        }

        private static void DrawPitchLadder(
            SensorVisionCanvas canvas,
            Vector2 horizonCenter,
            Vector2 horizontal,
            Vector2 screenUp,
            Vector4 color)
        {
            int[] pitchAngles = { 10, 20, 30 };
            for (int i = 0; i < pitchAngles.Length; i++)
            {
                float offset = (float)((canvas.Distance * Math.Tan(
                    MathHelper.ToRadians(pitchAngles[i]))) /
                    canvas.HalfHeight);
                float segmentWidth = 0.075f - (i * 0.012f);
                DrawPitchPair(canvas,
                    horizonCenter + (screenUp * offset), horizontal,
                    segmentWidth, color);
                DrawPitchPair(canvas,
                    horizonCenter - (screenUp * offset), horizontal,
                    segmentWidth, color);
            }
        }

        private static void DrawPitchPair(
            SensorVisionCanvas canvas,
            Vector2 center,
            Vector2 horizontal,
            float segmentWidth,
            Vector4 color)
        {
            const float segmentOffset = 0.105f;
            const float thickness = 0.0008f;
            Vector2 leftCenter = center - (horizontal * segmentOffset);
            Vector2 rightCenter = center + (horizontal * segmentOffset);
            canvas.DrawLine(
                leftCenter - (horizontal * segmentWidth),
                leftCenter + (horizontal * segmentWidth),
                thickness,
                color);
            canvas.DrawLine(
                rightCenter - (horizontal * segmentWidth),
                rightCenter + (horizontal * segmentWidth),
                thickness,
                color);
        }
    }
}
