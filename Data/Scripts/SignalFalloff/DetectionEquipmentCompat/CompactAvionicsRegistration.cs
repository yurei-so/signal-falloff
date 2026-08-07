using Sandbox.Common.ObjectBuilders;
using Sandbox.Definitions;
using Sandbox.ModAPI;
using System;
using System.Collections.Generic;
using VRage;
using VRage.Game;
using VRage.Game.Components;
using VRage.Utils;
using DetectionEquipment.BaseDefinitions;

namespace SignalFalloff.DetectionEquipmentCompat
{
    [MySessionComponentDescriptor(MyUpdateOrder.NoUpdate, int.MinValue + 1)]
    public sealed class CompactAvionicsRegistration : MySessionComponentBase
    {
        private const long DefinitionApiChannel = 8754;
        private const int MinimumApiVersion = 1;
        private const int MaximumApiVersion = 2;
        private const ulong DetectionEquipmentWorkshopId = 3476173167UL;

        public const string AggregatorSubtype =
            "SignalFalloff_CompactDetEqAggregator";
        public const string IffAggregatorSubtype =
            "SignalFalloff_CompactDetEqIffAggregator";
        public const string HudControllerSubtype =
            "SignalFalloff_CompactDetEqHudController";
        public const string SearcherSubtype =
            "SignalFalloff_CompactDetEqSearcher";
        public const string TrackerSubtype =
            "SignalFalloff_CompactDetEqTracker";
        public const string ManualSubtype =
            "SignalFalloff_CompactDetEqManual";
        public const string IffReflectorSubtype =
            "SignalFalloff_CompactDetEqIffReflector";

        private static readonly Registration[] Registrations =
        {
            new Registration(
                "SignalFalloff_CompactAggregator",
                AggregatorSubtype,
                ControlBlockDefinition.LogicType.Aggregator),
            new Registration(
                "SignalFalloff_CompactIffAggregator",
                IffAggregatorSubtype,
                ControlBlockDefinition.LogicType.IffAggregator),
            new Registration(
                "SignalFalloff_CompactHudController",
                HudControllerSubtype,
                ControlBlockDefinition.LogicType.HudController),
            new Registration(
                "SignalFalloff_CompactSearcher",
                SearcherSubtype,
                ControlBlockDefinition.LogicType.Searcher),
            new Registration(
                "SignalFalloff_CompactTracker",
                TrackerSubtype,
                ControlBlockDefinition.LogicType.Tracker),
            new Registration(
                "SignalFalloff_CompactManualController",
                ManualSubtype,
                ControlBlockDefinition.LogicType.Manual),
            new Registration(
                "SignalFalloff_CompactIffReflector",
                IffReflectorSubtype,
                ControlBlockDefinition.LogicType.IffReflector)
        };

        private bool _handlerRegistered;
        private bool _definitionsRegistered;
        private bool _apiReady;

        public override void LoadData()
        {
            SetDefinitionsVisible(false);

            MyAPIGateway.Utilities.RegisterMessageHandler(
                DefinitionApiChannel,
                HandleDefinitionApiMessage);
            _handlerRegistered = true;

            MyAPIGateway.Utilities.SendModMessage(
                DefinitionApiChannel,
                "ApiEndpointRequest");

            MyLog.Default.WriteLineAndConsole(
                "SignalFalloff: compact DetEq avionics waiting for " +
                "Definition API v1/v2.");
        }

        public override void BeforeStart()
        {
            _apiReady = _definitionsRegistered &&
                IsDetectionEquipmentLoaded();
            SetDefinitionsVisible(_apiReady);

            if (!_apiReady)
            {
                MyLog.Default.WriteLineAndConsole(
                    "SignalFalloff: compact DetEq avionics unavailable - " +
                    (_definitionsRegistered ?
                        "Detection Equipment is not loaded; " :
                        "Definition API did not answer; ") +
                    "7 compact blocks hidden from the build menu.");
            }
            else
            {
                MyLog.Default.WriteLineAndConsole(
                    "SignalFalloff: compact DetEq avionics READY - " +
                    "7 compact blocks available in the build menu.");
            }
        }

        protected override void UnloadData()
        {
            if (_handlerRegistered && MyAPIGateway.Utilities != null)
            {
                MyAPIGateway.Utilities.UnregisterMessageHandler(
                    DefinitionApiChannel,
                    HandleDefinitionApiMessage);
            }

            _handlerRegistered = false;
            _definitionsRegistered = false;
            _apiReady = false;
        }

        private void HandleDefinitionApiMessage(object message)
        {
            if (_definitionsRegistered || message == null || message is string)
                return;

            try
            {
                var response =
                    (MyTuple<int,
                        IReadOnlyDictionary<string, Delegate>>)message;

                Delegate endpoint;
                if (response.Item2 == null ||
                    !response.Item2.TryGetValue(
                        "RegisterDefinition",
                        out endpoint))
                {
                    MyLog.Default.WriteLineAndConsole(
                        "SignalFalloff: compact DetEq avionics registration " +
                        "failed - RegisterDefinition endpoint missing.");
                    return;
                }

                var register = endpoint as Action<string, Type, byte[]>;
                if (register == null)
                {
                    MyLog.Default.WriteLineAndConsole(
                        "SignalFalloff: compact DetEq avionics registration " +
                        "failed - RegisterDefinition signature mismatch.");
                    return;
                }

                if (response.Item1 < MinimumApiVersion ||
                    response.Item1 > MaximumApiVersion)
                {
                    MyLog.Default.WriteLineAndConsole(
                        "SignalFalloff: WARNING - compact DetEq avionics " +
                        "supports Definition API v1/v2 but received v" +
                        response.Item1 + ".");
                }

                int registered = 0;
                for (int i = 0; i < Registrations.Length; i++)
                {
                    var registration = Registrations[i];
                    var definition = new ControlBlockDefinition
                    {
                        SubtypeIds = new[] { registration.Subtype },
                        Type = registration.Type
                    };

                    byte[] payload =
                        MyAPIGateway.Utilities.SerializeToBinary(definition);
                    register(
                        registration.DefinitionName,
                        typeof(ControlBlockDefinition),
                        payload);
                    registered++;
                }

                _definitionsRegistered =
                    registered == Registrations.Length;
                _apiReady = _definitionsRegistered &&
                    IsDetectionEquipmentLoaded();
                SetDefinitionsVisible(_apiReady);

                MyLog.Default.WriteLineAndConsole(
                    "SignalFalloff: compact DetEq avionics " +
                    (_definitionsRegistered ? "API REGISTERED" : "DEGRADED") +
                    " - registered " +
                    registered + "/" + Registrations.Length +
                    " native control-block definitions.");
            }
            catch (Exception exception)
            {
                MyLog.Default.WriteLineAndConsole(
                    "SignalFalloff: compact DetEq avionics registration " +
                    "failed: " + exception);
            }
        }

        private static bool IsDetectionEquipmentLoaded()
        {
            if (MyAPIGateway.Session == null ||
                MyAPIGateway.Session.Mods == null)
            {
                return false;
            }

            for (int i = 0; i < MyAPIGateway.Session.Mods.Count; i++)
            {
                var mod = MyAPIGateway.Session.Mods[i];
                if (mod.PublishedFileId == DetectionEquipmentWorkshopId)
                    return true;

                if (mod.FriendlyName == "Detection Equipment")
                    return true;
            }

            return false;
        }

        private static void SetDefinitionsVisible(bool visible)
        {
            for (int i = 0; i < Registrations.Length; i++)
            {
                var id = new MyDefinitionId(
                    typeof(MyObjectBuilder_ConveyorSorter),
                    Registrations[i].Subtype);
                MyCubeBlockDefinition definition;
                if (MyDefinitionManager.Static.TryGetCubeBlockDefinition(
                    id,
                    out definition) && definition != null)
                {
                    definition.Public = visible;
                    definition.GuiVisible = visible;
                }
            }
        }

        private struct Registration
        {
            public readonly string DefinitionName;
            public readonly string Subtype;
            public readonly ControlBlockDefinition.LogicType Type;

            public Registration(
                string definitionName,
                string subtype,
                ControlBlockDefinition.LogicType type)
            {
                DefinitionName = definitionName;
                Subtype = subtype;
                Type = type;
            }
        }
    }
}
