using Sandbox.ModAPI;
using VRage.Game.ModAPI.Ingame.Utilities;
using VRage.Game.ModAPI;
using VRageMath;

namespace SignalFalloff
{
    internal enum SensorVisionApp : long
    {
        TacticalBlank = 0L,
        ArtificialHorizon = 1L
    }

    internal struct SensorVisionDisplaySettings
    {
        public SensorVisionApp App;
        public Color ForegroundColor;
        public Color BackgroundColor;
    }

    internal static class SensorVisionDisplaySettingsStore
    {
        private const string Section = "SignalFalloff.SensorVision";
        private const string AppKey = "Application";
        private const string ForegroundKey = "ForegroundColor";
        private const string BackgroundKey = "BackgroundColor";

        public static readonly Color DefaultForeground =
            new Color(205, 232, 238, 255);
        public static readonly Color DefaultBackground =
            new Color(24, 112, 170, 255);

        public static SensorVisionDisplaySettings Read(IMyTerminalBlock block)
        {
            var settings = new SensorVisionDisplaySettings
            {
                App = SensorVisionApp.ArtificialHorizon,
                ForegroundColor = DefaultForeground,
                BackgroundColor = DefaultBackground
            };

            if (block == null)
                return settings;

            var ini = new MyIni();
            MyIniParseResult parseResult;
            if (!ini.TryParse(block.CustomData, out parseResult))
                return settings;

            long appValue = ini.Get(Section, AppKey).ToInt64((long)settings.App);
            if (appValue == (long)SensorVisionApp.TacticalBlank ||
                appValue == (long)SensorVisionApp.ArtificialHorizon)
                settings.App = (SensorVisionApp)appValue;

            uint foreground = ini.Get(Section, ForegroundKey)
                .ToUInt32(settings.ForegroundColor.PackedValue);
            uint background = ini.Get(Section, BackgroundKey)
                .ToUInt32(settings.BackgroundColor.PackedValue);
            settings.ForegroundColor = new Color(foreground);
            settings.BackgroundColor = new Color(background);
            settings.ForegroundColor.A = 255;
            settings.BackgroundColor.A = 255;
            return settings;
        }

        public static void SetApp(IMyTerminalBlock block, SensorVisionApp app)
        {
            SetValue(block, AppKey, (long)app);
        }

        public static void SetForegroundColor(IMyTerminalBlock block, Color color)
        {
            color.A = 255;
            SetValue(block, ForegroundKey, color.PackedValue);
        }

        public static void SetBackgroundColor(IMyTerminalBlock block, Color color)
        {
            color.A = 255;
            SetValue(block, BackgroundKey, color.PackedValue);
        }

        private static void SetValue(
            IMyTerminalBlock block,
            string key,
            object value)
        {
            if (block == null)
                return;

            var ini = new MyIni();
            MyIniParseResult parseResult;
            if (!ini.TryParse(block.CustomData, out parseResult))
            {
                MyAPIGateway.Utilities.ShowNotification(
                    "Sensor Vision: Custom Data must contain valid INI text.",
                    3000,
                    "Red");
                return;
            }

            ini.Set(Section, key, value.ToString());
            block.CustomData = ini.ToString();
        }
    }
}
