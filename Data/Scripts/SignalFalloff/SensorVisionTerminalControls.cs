using System.Collections.Generic;
using Sandbox.ModAPI;
using Sandbox.ModAPI.Interfaces.Terminal;
using VRage.Game.Components;
using VRage.Game.ModAPI;
using VRage.ModAPI;
using VRage.Utils;

namespace SignalFalloff
{
    [MySessionComponentDescriptor(MyUpdateOrder.NoUpdate)]
    public sealed class SensorVisionTerminalControls : MySessionComponentBase
    {
        private static bool _registered;

        public override void BeforeStart()
        {
            if (_registered)
                return;

            _registered = true;
            AddSeparator();
            AddApplicationSelector();
            AddColorControls();
        }

        private static bool IsVisible(IMyTerminalBlock block)
        {
            return SensorVisionBlockIdentity.IsSensorVision(block as IMyCubeBlock);
        }

        private static void AddSeparator()
        {
            var separator = MyAPIGateway.TerminalControls.CreateControl<
                IMyTerminalControlSeparator,
                IMyCameraBlock>("SignalFalloff_SensorVisionSeparator");
            separator.Visible = IsVisible;
            MyAPIGateway.TerminalControls.AddControl<IMyCameraBlock>(separator);
        }

        private static void AddApplicationSelector()
        {
            var control = MyAPIGateway.TerminalControls.CreateControl<
                IMyTerminalControlCombobox,
                IMyCameraBlock>("SignalFalloff_SensorVisionApp");
            control.Title = MyStringId.GetOrCompute("Application");
            control.Tooltip = MyStringId.GetOrCompute(
                "Select the tactical application drawn in Sensor Vision.");
            control.Visible = IsVisible;
            control.SupportsMultipleBlocks = true;
            control.ComboBoxContent = FillApplications;
            control.Getter = block =>
                (long)SensorVisionDisplaySettingsStore.Read(block).App;
            control.Setter = (block, value) =>
                SensorVisionDisplaySettingsStore.SetApp(
                    block,
                    (SensorVisionApp)value);
            MyAPIGateway.TerminalControls.AddControl<IMyCameraBlock>(control);
        }

        private static void FillApplications(
            List<MyTerminalControlComboBoxItem> items)
        {
            items.Add(new MyTerminalControlComboBoxItem
            {
                Key = (long)SensorVisionApp.TacticalBlank,
                Value = MyStringId.GetOrCompute("Tactical Blank")
            });
            items.Add(new MyTerminalControlComboBoxItem
            {
                Key = (long)SensorVisionApp.ArtificialHorizon,
                Value = MyStringId.GetOrCompute("Artificial Horizon")
            });
        }

        private static void AddColorControls()
        {
            var foreground = MyAPIGateway.TerminalControls.CreateControl<
                IMyTerminalControlColor,
                IMyCameraBlock>("SignalFalloff_SensorVisionForeground");
            foreground.Title = MyStringId.GetOrCompute("Foreground color");
            foreground.Tooltip = MyStringId.GetOrCompute(
                "Color used by the selected tactical application.");
            foreground.Visible = IsVisible;
            foreground.SupportsMultipleBlocks = true;
            foreground.Getter = block =>
                SensorVisionDisplaySettingsStore.Read(block).ForegroundColor;
            foreground.Setter = (block, value) =>
                SensorVisionDisplaySettingsStore.SetForegroundColor(block, value);
            MyAPIGateway.TerminalControls.AddControl<IMyCameraBlock>(foreground);

            var background = MyAPIGateway.TerminalControls.CreateControl<
                IMyTerminalControlColor,
                IMyCameraBlock>("SignalFalloff_SensorVisionBackground");
            background.Title = MyStringId.GetOrCompute("Background color");
            background.Tooltip = MyStringId.GetOrCompute(
                "Opaque background color of the tactical display.");
            background.Visible = IsVisible;
            background.SupportsMultipleBlocks = true;
            background.Getter = block =>
                SensorVisionDisplaySettingsStore.Read(block).BackgroundColor;
            background.Setter = (block, value) =>
                SensorVisionDisplaySettingsStore.SetBackgroundColor(block, value);
            MyAPIGateway.TerminalControls.AddControl<IMyCameraBlock>(background);
        }
    }
}
