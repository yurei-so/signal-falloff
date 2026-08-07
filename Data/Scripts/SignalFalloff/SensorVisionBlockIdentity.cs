using VRage.Game.ModAPI;

namespace SignalFalloff
{
    internal static class SensorVisionBlockIdentity
    {
        public const string SmallSubtype =
            "SignalFalloff_SensorVisionSuite_Small";

        public static bool IsSensorVision(IMyCubeBlock block)
        {
            return block != null &&
                block.BlockDefinition.SubtypeName == SmallSubtype;
        }
    }
}
