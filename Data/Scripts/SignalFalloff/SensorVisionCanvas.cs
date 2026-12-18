using System;
using VRage.Game;
using VRage.Utils;
using VRageMath;
using VRageRender;

namespace SignalFalloff
{
    // Small normalized drawing surface for manually recreated Sensor Vision
    // apps. Coordinates use the visible half-width/half-height as one unit.
    internal sealed class SensorVisionCanvas
    {
        private readonly MatrixD _cameraMatrix;
        private readonly Vector3D _center;
        private readonly double _halfWidth;
        private readonly double _halfHeight;
        private readonly double _distance;
        private readonly MyStringId _material;

        public double HalfWidth { get { return _halfWidth; } }
        public double HalfHeight { get { return _halfHeight; } }
        public double Distance { get { return _distance; } }

        public float AspectCorrectWidth(float normalizedHeight)
        {
            return (float)(normalizedHeight * (_halfHeight / _halfWidth));
        }

        public SensorVisionCanvas(
            MatrixD cameraMatrix,
            Vector2 viewport,
            double distance,
            double fov,
            MyStringId material)
        {
            _cameraMatrix = cameraMatrix;
            _distance = distance;
            _halfHeight = distance * Math.Tan(fov * 0.5d);
            _halfWidth = _halfHeight * (viewport.X / viewport.Y);
            _center = cameraMatrix.Translation +
                (cameraMatrix.Forward * distance);
            _material = material;
        }

        public void DrawRect(
            Vector2 normalizedCenter,
            Vector2 normalizedSize,
            Vector4 color)
        {
            DrawOrientedRect(
                normalizedCenter,
                Vector2.UnitX,
                Vector2.UnitY,
                normalizedSize,
                color);
        }

        public void DrawBox(
            Vector2 minimum,
            Vector2 maximum,
            float thickness,
            Vector4 color)
        {
            DrawLine(new Vector2(minimum.X, minimum.Y),
                new Vector2(maximum.X, minimum.Y), thickness, color);
            DrawLine(new Vector2(maximum.X, minimum.Y),
                new Vector2(maximum.X, maximum.Y), thickness, color);
            DrawLine(new Vector2(maximum.X, maximum.Y),
                new Vector2(minimum.X, maximum.Y), thickness, color);
            DrawLine(new Vector2(minimum.X, maximum.Y),
                new Vector2(minimum.X, minimum.Y), thickness, color);
        }

        public void DrawLine(
            Vector2 start,
            Vector2 end,
            float thickness,
            Vector4 color)
        {
            if (!ClipLine(ref start, ref end))
                return;

            Vector2 delta = end - start;
            double physicalX = delta.X * _halfWidth;
            double physicalY = delta.Y * _halfHeight;
            double physicalLength = Math.Sqrt(
                (physicalX * physicalX) + (physicalY * physicalY));
            if (physicalLength <= 0.00001d)
                return;

            Vector3D worldHorizontal =
                (_cameraMatrix.Right * physicalX) +
                (_cameraMatrix.Up * physicalY);
            worldHorizontal.Normalize();
            Vector3D worldVertical = Vector3D.Cross(
                _cameraMatrix.Forward,
                worldHorizontal);
            worldVertical.Normalize();
            Vector2 normalizedCenter = (start + end) * 0.5f;
            Vector3D position = _center +
                (_cameraMatrix.Right *
                    (_halfWidth * normalizedCenter.X)) +
                (_cameraMatrix.Up *
                    (_halfHeight * normalizedCenter.Y));

            SubmitRect(
                position,
                worldHorizontal,
                worldVertical,
                (float)(physicalLength * 0.5d),
                (float)(_halfHeight * thickness),
                color);
        }

        private void DrawOrientedRect(
            Vector2 normalizedCenter,
            Vector2 horizontal,
            Vector2 vertical,
            Vector2 normalizedSize,
            Vector4 color)
        {
            Vector3D position = _center +
                (_cameraMatrix.Right * (_halfWidth * normalizedCenter.X)) +
                (_cameraMatrix.Up * (_halfHeight * normalizedCenter.Y));
            Vector3D worldHorizontal =
                (_cameraMatrix.Right * horizontal.X) +
                (_cameraMatrix.Up * horizontal.Y);
            Vector3D worldVertical =
                (_cameraMatrix.Right * vertical.X) +
                (_cameraMatrix.Up * vertical.Y);

            SubmitRect(
                position,
                worldHorizontal,
                worldVertical,
                (float)(_halfWidth * normalizedSize.X),
                (float)(_halfHeight * normalizedSize.Y),
                color);
        }

        private void SubmitRect(
            Vector3D position,
            Vector3D horizontal,
            Vector3D vertical,
            float width,
            float height,
            Vector4 color)
        {
            MyTransparentGeometry.AddBillboardOriented(
                _material,
                color,
                position,
                (Vector3)horizontal,
                (Vector3)vertical,
                width,
                height,
                Vector2.Zero,
                MyBillboard.BlendTypeEnum.Standard);
        }

        // Cohen-Sutherland clipping against the normalized viewport.
        private static bool ClipLine(ref Vector2 start, ref Vector2 end)
        {
            int startCode = RegionCode(start);
            int endCode = RegionCode(end);
            while (true)
            {
                if ((startCode | endCode) == 0)
                    return true;
                if ((startCode & endCode) != 0)
                    return false;

                int code = startCode != 0 ? startCode : endCode;
                float x = 0f;
                float y = 0f;
                if ((code & 8) != 0)
                {
                    y = 1f;
                    x = start.X + ((end.X - start.X) *
                        ((1f - start.Y) / (end.Y - start.Y)));
                }
                else if ((code & 4) != 0)
                {
                    y = -1f;
                    x = start.X + ((end.X - start.X) *
                        ((-1f - start.Y) / (end.Y - start.Y)));
                }
                else if ((code & 2) != 0)
                {
                    x = 1f;
                    y = start.Y + ((end.Y - start.Y) *
                        ((1f - start.X) / (end.X - start.X)));
                }
                else
                {
                    x = -1f;
                    y = start.Y + ((end.Y - start.Y) *
                        ((-1f - start.X) / (end.X - start.X)));
                }

                if (code == startCode)
                {
                    start = new Vector2(x, y);
                    startCode = RegionCode(start);
                }
                else
                {
                    end = new Vector2(x, y);
                    endCode = RegionCode(end);
                }
            }
        }

        private static int RegionCode(Vector2 point)
        {
            int code = 0;
            if (point.X < -1f) code |= 1;
            if (point.X > 1f) code |= 2;
            if (point.Y < -1f) code |= 4;
            if (point.Y > 1f) code |= 8;
            return code;
        }
    }
}
