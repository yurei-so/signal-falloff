using ProtoBuf;

namespace DetectionEquipment.BaseDefinitions
{
    // Wire-compatible subset of Detection Equipment's published client-mod
    // contract. Only the fields required to attach native control-block logic
    // are included here.
    [ProtoContract(UseProtoMembersOnly = true)]
    public sealed class ControlBlockDefinition
    {
        [ProtoMember(1)]
        public string[] SubtypeIds;

        [ProtoMember(2)]
        public LogicType Type;

        [ProtoContract]
        public enum LogicType
        {
            None = 0,
            Aggregator = 1,
            IffAggregator = 2,
            HudController = 3,
            IffReflector = 4,
            Searcher = 5,
            Tracker = 6,
            Manual = 7
        }
    }
}
