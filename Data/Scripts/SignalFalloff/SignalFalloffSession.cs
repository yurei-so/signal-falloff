using System;
using VRage.Game.Components;
using VRage.Utils;

namespace SignalFalloff
{
    [MySessionComponentDescriptor(MyUpdateOrder.NoUpdate)]
    public sealed class SignalFalloffSession : MySessionComponentBase
    {
        public override void BeforeStart()
        {
            MyLog.Default.WriteLineAndConsole("SignalFalloff: session loaded.");
        }

        protected override void UnloadData()
        {
            MyLog.Default.WriteLineAndConsole("SignalFalloff: session unloaded.");
        }
    }
}
