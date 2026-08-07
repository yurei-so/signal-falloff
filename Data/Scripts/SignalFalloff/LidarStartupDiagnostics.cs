using Sandbox.Common.ObjectBuilders;
using Sandbox.Definitions;
using Sandbox.ModAPI;
using VRage.Game;
using VRage.Game.Components;
using VRage.Utils;

namespace SignalFalloff
{
    [MySessionComponentDescriptor(MyUpdateOrder.NoUpdate)]
    public sealed class LidarStartupDiagnostics : MySessionComponentBase
    {
        private const ulong DetectionEquipmentWorkshopId = 3476173167UL;

        public override void BeforeStart()
        {
            int loadedDefinitions = 0;
            string[] subtypes =
            {
                LidarBlockIdentity.LargeSubtype,
                LidarBlockIdentity.SmallSubtype
            };

            for (int i = 0; i < subtypes.Length; i++)
            {
                var id = new MyDefinitionId(
                    typeof(MyObjectBuilder_CameraBlock),
                    subtypes[i]);
                MyCubeBlockDefinition definition;
                if (MyDefinitionManager.Static.TryGetCubeBlockDefinition(
                    id,
                    out definition) && definition != null &&
                    definition.Public)
                {
                    loadedDefinitions++;
                }
                else
                {
                    MyLog.Default.WriteLineAndConsole(
                        "SignalFalloff: ERROR - missing public lidar " +
                        "definition " + subtypes[i] + ".");
                }
            }

            bool detectionEquipmentLoaded = false;
            if (MyAPIGateway.Session != null &&
                MyAPIGateway.Session.Mods != null)
            {
                for (int i = 0;
                    i < MyAPIGateway.Session.Mods.Count;
                    i++)
                {
                    if (MyAPIGateway.Session.Mods[i].PublishedFileId ==
                        DetectionEquipmentWorkshopId)
                    {
                        detectionEquipmentLoaded = true;
                        break;
                    }
                }
            }

            MyLog.Default.WriteLineAndConsole(
                "SignalFalloff: startup " +
                (loadedDefinitions == subtypes.Length ? "READY" : "DEGRADED") +
                " - lidar definitions " + loadedDefinitions + "/" +
                subtypes.Length +
                "; vanilla cameras unchanged; third-person lidar " +
                "prototype disabled; Detection Equipment " +
                (detectionEquipmentLoaded ? "detected" :
                    "not loaded (standalone blocks remain available)") +
                ".");
        }
    }
}
