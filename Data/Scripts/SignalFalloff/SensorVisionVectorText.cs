using VRageMath;

namespace SignalFalloff
{
    // Tiny stroke font for flight instruments. It deliberately supports only
    // the characters used by the bounded built-in apps, not arbitrary LCD text.
    internal static class SensorVisionVectorText
    {
        private const int Top = 1;
        private const int UpperRight = 2;
        private const int LowerRight = 4;
        private const int Bottom = 8;
        private const int LowerLeft = 16;
        private const int UpperLeft = 32;
        private const int Middle = 64;

        public static void DrawCentered(
            SensorVisionCanvas canvas,
            string text,
            Vector2 center,
            float characterHeight,
            Vector4 color)
        {
            if (string.IsNullOrEmpty(text))
                return;

            float characterWidth =
                canvas.AspectCorrectWidth(characterHeight * 0.56f);
            float spacing = characterWidth * 0.32f;
            float totalWidth = (text.Length * characterWidth) +
                ((text.Length - 1) * spacing);
            float x = center.X - (totalWidth * 0.5f) +
                (characterWidth * 0.5f);

            for (int i = 0; i < text.Length; i++)
            {
                DrawCharacter(
                    canvas,
                    text[i],
                    new Vector2(x, center.Y),
                    characterWidth,
                    characterHeight,
                    color);
                x += characterWidth + spacing;
            }
        }

        private static void DrawCharacter(
            SensorVisionCanvas canvas,
            char character,
            Vector2 center,
            float width,
            float height,
            Vector4 color)
        {
            if (character == '.')
            {
                canvas.DrawRect(
                    new Vector2(center.X, center.Y - (height * 0.45f)),
                    new Vector2(width * 0.10f, height * 0.045f),
                    color);
                return;
            }
            if (character == '/')
            {
                canvas.DrawLine(
                    new Vector2(
                        center.X - (width * 0.45f),
                        center.Y - (height * 0.5f)),
                    new Vector2(
                        center.X + (width * 0.45f),
                        center.Y + (height * 0.5f)),
                    height * 0.035f,
                    color);
                return;
            }
            if (character == 'M')
            {
                float mLeft = center.X - (width * 0.5f);
                float mRight = center.X + (width * 0.5f);
                float mTop = center.Y + (height * 0.5f);
                float mBottom = center.Y - (height * 0.5f);
                float mThickness = height * 0.035f;
                canvas.DrawLine(new Vector2(mLeft, mBottom),
                    new Vector2(mLeft, mTop), mThickness, color);
                canvas.DrawLine(new Vector2(mRight, mBottom),
                    new Vector2(mRight, mTop), mThickness, color);
                canvas.DrawLine(new Vector2(mLeft, mTop),
                    new Vector2(center.X, center.Y), mThickness, color);
                canvas.DrawLine(new Vector2(center.X, center.Y),
                    new Vector2(mRight, mTop), mThickness, color);
                return;
            }

            int segments = GetSegments(character);
            float left = center.X - (width * 0.5f);
            float right = center.X + (width * 0.5f);
            float top = center.Y + (height * 0.5f);
            float middle = center.Y;
            float bottom = center.Y - (height * 0.5f);
            float insetX = width * 0.12f;
            float insetY = height * 0.08f;
            float thickness = height * 0.035f;

            if ((segments & Top) != 0)
                canvas.DrawLine(
                    new Vector2(left + insetX, top),
                    new Vector2(right - insetX, top), thickness, color);
            if ((segments & Middle) != 0)
                canvas.DrawLine(
                    new Vector2(left + insetX, middle),
                    new Vector2(right - insetX, middle), thickness, color);
            if ((segments & Bottom) != 0)
                canvas.DrawLine(
                    new Vector2(left + insetX, bottom),
                    new Vector2(right - insetX, bottom), thickness, color);
            if ((segments & UpperLeft) != 0)
                canvas.DrawLine(
                    new Vector2(left, top - insetY),
                    new Vector2(left, middle + insetY), thickness, color);
            if ((segments & UpperRight) != 0)
                canvas.DrawLine(
                    new Vector2(right, top - insetY),
                    new Vector2(right, middle + insetY), thickness, color);
            if ((segments & LowerLeft) != 0)
                canvas.DrawLine(
                    new Vector2(left, middle - insetY),
                    new Vector2(left, bottom + insetY), thickness, color);
            if ((segments & LowerRight) != 0)
                canvas.DrawLine(
                    new Vector2(right, middle - insetY),
                    new Vector2(right, bottom + insetY), thickness, color);
        }

        private static int GetSegments(char character)
        {
            switch (character)
            {
                case '0': return Top | UpperRight | LowerRight |
                    Bottom | LowerLeft | UpperLeft;
                case '1': return UpperRight | LowerRight;
                case '2': return Top | UpperRight | Middle |
                    LowerLeft | Bottom;
                case '3': return Top | UpperRight | Middle |
                    LowerRight | Bottom;
                case '4': return UpperLeft | Middle |
                    UpperRight | LowerRight;
                case '5': return Top | UpperLeft | Middle |
                    LowerRight | Bottom;
                case '6': return Top | UpperLeft | Middle |
                    LowerLeft | LowerRight | Bottom;
                case '7': return Top | UpperRight | LowerRight;
                case '8': return Top | UpperRight | LowerRight |
                    Bottom | LowerLeft | UpperLeft | Middle;
                case '9': return Top | UpperRight | LowerRight |
                    Bottom | UpperLeft | Middle;
                case 'A': return Top | UpperRight | LowerRight |
                    LowerLeft | UpperLeft | Middle;
                case 'D': return UpperRight | LowerRight |
                    Bottom | LowerLeft | Middle;
                case 'L': return UpperLeft | LowerLeft | Bottom;
                case 'P': return Top | UpperRight | LowerLeft |
                    UpperLeft | Middle;
                case 'S': return Top | UpperLeft | Middle |
                    LowerRight | Bottom;
                case 'T': return UpperLeft | LowerLeft | Middle | Bottom;
                case '-': return Middle;
                default: return 0;
            }
        }
    }
}
