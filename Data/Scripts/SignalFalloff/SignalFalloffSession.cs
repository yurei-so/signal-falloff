using System;
using System.Collections.Generic;
using Sandbox.ModAPI;
using VRage.Game.Components;
using VRage.Game.ModAPI;
using VRage.Utils;
using VRageMath;
using SignalFalloff.Core;

namespace SignalFalloff
{
    [MySessionComponentDescriptor(MyUpdateOrder.AfterSimulation)]
    public sealed class SignalFalloffSession : MySessionComponentBase
    {
        private const double LocalRangeMeters = 250d;
        private const double MaximumRemoteRangeMeters = 50000d;
        private const double NoSignalQuality = 0.05d;
        private const double MaximumDriftMeters = 2000d;
        private const double MaximumAxisDriftMeters = 1154.7005383792517d;
        private const string ProxyDescription = "SIGNAL_FALLOFF_LOCAL_PROXY";
        private const int UpdateIntervalFrames = 30;
        private static readonly long NoiseBucketTicks = TimeSpan.FromSeconds(10).Ticks;

        private readonly List<IMyGps> _gpsEntries = new List<IMyGps>();
        private readonly List<GpsShadow> _shadows = new List<GpsShadow>();
        private int _framesUntilUpdate;

        public override void BeforeStart()
        {
            MyLog.Default.WriteLineAndConsole("SignalFalloff: session loaded; local GPS falloff is active.");
            _framesUntilUpdate = 0;
        }

        public override void UpdateAfterSimulation()
        {
            if (MyAPIGateway.Utilities.IsDedicated)
                return;

            if (_framesUntilUpdate > 0)
            {
                _framesUntilUpdate--;
                return;
            }

            _framesUntilUpdate = UpdateIntervalFrames - 1;
            UpdateGpsShadows();
        }

        protected override void UnloadData()
        {
            RestoreAllGps();
            MyLog.Default.WriteLineAndConsole("SignalFalloff: session unloaded.");
        }

        private void UpdateGpsShadows()
        {
            if (MyAPIGateway.Session == null ||
                MyAPIGateway.Session.Player == null ||
                MyAPIGateway.Session.GPS == null)
                return;

            long identityId = MyAPIGateway.Session.Player.IdentityId;
            long elapsedTicks = MyAPIGateway.Session.ElapsedPlayTime.Ticks;
            Vector3D receiverPosition = MyAPIGateway.Session.Player.GetPosition();

            for (int i = 0; i < _shadows.Count; i++)
                _shadows[i].Seen = false;

            _gpsEntries.Clear();
            MyAPIGateway.Session.GPS.GetGpsList(identityId, _gpsEntries);

            for (int i = 0; i < _gpsEntries.Count; i++)
            {
                IMyGps gps = _gpsEntries[i];
                if (gps == null || IsOurProxy(gps))
                    continue;

                GpsShadow shadow = FindShadow(gps);
                if (shadow != null)
                {
                    shadow.Seen = true;

                    // Turning off the visible proxy is treated like turning off
                    // the original HUD marker. Keep the original locally hidden.
                    if (shadow.Proxy != null && !shadow.Proxy.ShowOnHud)
                    {
                        RemoveShadow(shadow, false);
                        i--;
                        continue;
                    }
                }
                else if (gps.ShowOnHud)
                {
                    shadow = new GpsShadow(gps);
                    shadow.Seen = true;
                    _shadows.Add(shadow);
                }

                if (shadow != null)
                    UpdateShadow(shadow, receiverPosition, identityId, elapsedTicks);
            }

            for (int i = _shadows.Count - 1; i >= 0; i--)
            {
                if (!_shadows[i].Seen)
                    RemoveShadow(_shadows[i], false);
            }
        }

        private void UpdateShadow(
            GpsShadow shadow,
            Vector3D receiverPosition,
            long receiverId,
            long elapsedTicks)
        {
            double distanceMeters = Vector3D.Distance(receiverPosition, shadow.Original.Coords);
            if (distanceMeters <= LocalRangeMeters)
            {
                RemoveShadow(shadow, true);
                return;
            }

            HideOriginal(shadow, receiverId);

            double remoteDistance = distanceMeters - LocalRangeMeters;
            double quality = SignalLink.CalculateQuality(remoteDistance, MaximumRemoteRangeMeters);
            if (quality <= NoSignalQuality)
            {
                RemoveProxy(shadow);
                return;
            }

            Vector3D distortedPosition = CalculateDistortedPosition(
                shadow.Original.Coords,
                shadow.Original.Hash,
                receiverId,
                elapsedTicks,
                quality);

            if (shadow.Proxy == null)
            {
                shadow.Proxy = MyAPIGateway.Session.GPS.Create(
                    shadow.Original.Name,
                    ProxyDescription,
                    distortedPosition,
                    true,
                    false);

                if (shadow.Proxy == null)
                    return;

                shadow.Proxy.GPSColor = shadow.Original.GPSColor;
                MyAPIGateway.Session.GPS.AddLocalGps(shadow.Proxy);
            }
            else
            {
                shadow.Proxy.Name = shadow.Original.Name;
                shadow.Proxy.GPSColor = shadow.Original.GPSColor;
                shadow.Proxy.Coords = distortedPosition;
                shadow.Proxy.ShowOnHud = true;
            }
        }

        private static Vector3D CalculateDistortedPosition(
            Vector3D truePosition,
            long sourceId,
            long receiverId,
            long elapsedTicks,
            double quality)
        {
            DegradedSample x = SignalDegradation.Degrade(
                0d, sourceId + 101L, receiverId, elapsedTicks, quality,
                0d, MaximumAxisDriftMeters, NoiseBucketTicks);
            DegradedSample y = SignalDegradation.Degrade(
                0d, sourceId + 211L, receiverId, elapsedTicks, quality,
                0d, MaximumAxisDriftMeters, NoiseBucketTicks);
            DegradedSample z = SignalDegradation.Degrade(
                0d, sourceId + 307L, receiverId, elapsedTicks, quality,
                0d, MaximumAxisDriftMeters, NoiseBucketTicks);

            Vector3D offset = new Vector3D(x.PresentedValue, y.PresentedValue, z.PresentedValue);
            if (offset.LengthSquared() > MaximumDriftMeters * MaximumDriftMeters)
                offset = Vector3D.Normalize(offset) * MaximumDriftMeters;

            return truePosition + offset;
        }

        private GpsShadow FindShadow(IMyGps gps)
        {
            for (int i = 0; i < _shadows.Count; i++)
            {
                if (ReferenceEquals(_shadows[i].Original, gps))
                    return _shadows[i];
            }

            return null;
        }

        private static bool IsOurProxy(IMyGps gps)
        {
            return gps.Description == ProxyDescription;
        }

        private void RemoveShadow(GpsShadow shadow, bool restoreOriginal)
        {
            RemoveProxy(shadow);
            if (restoreOriginal)
                RestoreOriginal(shadow);
            _shadows.Remove(shadow);
        }

        private static void HideOriginal(GpsShadow shadow, long identityId)
        {
            if (shadow.OriginalHidden ||
                shadow.Original == null ||
                MyAPIGateway.Session == null ||
                MyAPIGateway.Session.GPS == null)
                return;

            // The public API has no client-local HUD unregister operation. This
            // supported call changes only visibility; GPS coordinates are never
            // sent or modified. It is issued once and reversed when released.
            MyAPIGateway.Session.GPS.SetShowOnHud(identityId, shadow.Original, false);
            shadow.OriginalHidden = true;
        }

        private static void RestoreOriginal(GpsShadow shadow)
        {
            if (!shadow.OriginalHidden || shadow.Original == null)
                return;

            if (MyAPIGateway.Session != null &&
                MyAPIGateway.Session.Player != null &&
                MyAPIGateway.Session.GPS != null)
            {
                MyAPIGateway.Session.GPS.SetShowOnHud(
                    MyAPIGateway.Session.Player.IdentityId,
                    shadow.Original,
                    true);
            }
            else
            {
                shadow.Original.ShowOnHud = true;
            }

            shadow.OriginalHidden = false;
        }

        private static void RemoveProxy(GpsShadow shadow)
        {
            if (shadow.Proxy == null)
                return;

            if (MyAPIGateway.Session != null && MyAPIGateway.Session.GPS != null)
                MyAPIGateway.Session.GPS.RemoveLocalGps(shadow.Proxy);
            shadow.Proxy = null;
        }

        private void RestoreAllGps()
        {
            for (int i = _shadows.Count - 1; i >= 0; i--)
            {
                GpsShadow shadow = _shadows[i];
                RemoveProxy(shadow);
                RestoreOriginal(shadow);
            }

            _shadows.Clear();
            _gpsEntries.Clear();
        }

        private sealed class GpsShadow
        {
            public readonly IMyGps Original;
            public IMyGps Proxy;
            public bool Seen;
            public bool OriginalHidden;

            public GpsShadow(IMyGps original)
            {
                Original = original;
            }
        }
    }
}
