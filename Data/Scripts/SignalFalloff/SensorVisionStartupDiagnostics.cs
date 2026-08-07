using Sandbox.Common.ObjectBuilders;
using Sandbox.Definitions;
using VRage.Game;
using VRage.Game.Components;
using VRage.Utils;

namespace SignalFalloff
{
    [MySessionComponentDescriptor(MyUpdateOrder.NoUpdate)]
    public sealed class SensorVisionStartupDiagnostics : MySessionComponentBase
    {
        public override void BeforeStart()
        {
            var id = new MyDefinitionId(
                typeof(MyObjectBuilder_CameraBlock),
                SensorVisionBlockIdentity.SmallSubtype);
            MyCubeBlockDefinition definition;
            bool ready = MyDefinitionManager.Static.TryGetCubeBlockDefinition(
                id,
                out definition) && definition != null && definition.Public;

            MyLog.Default.WriteLineAndConsole(
                "SignalFalloff: sensor vision suite " +
                (ready ? "READY" : "DEGRADED") +
                " - blind camera definition " +
                (ready ? "available; optical raycasts disabled." :
                    "missing or hidden."));
        }
    }
}
