using VRage.Game.ModAPI;

namespace SignalFalloff
{
    internal static class LidarBlockIdentity
    {
        public const string LargeSubtype = "SignalFalloff_LidarCamera_Large";
        public const string SmallSubtype = "SignalFalloff_LidarCamera_Small";

        public static bool IsLidar(IMyCubeBlock block)
        {
            if (block == null)
                return false;

            string subtype = block.BlockDefinition.SubtypeName;
            return subtype == LargeSubtype || subtype == SmallSubtype;
        }

        public static bool IsSmall(IMyCubeBlock block)
        {
            if (block == null)
                return false;

            string subtype = block.BlockDefinition.SubtypeName;
            return subtype == SmallSubtype;
        }
    }
}
