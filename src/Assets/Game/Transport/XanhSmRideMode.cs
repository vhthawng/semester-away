using HocKyDauTien.Game.Contracts;

namespace HocKyDauTien.Game.Transport
{
    public enum XanhSmRideMode
    {
        BusTerminalToDorm = 0,
        DormToBusTerminal = 1
    }

    public enum BusTerminalMode
    {
        Arrival = 0,
        DepartureHome = 1
    }

    public struct XanhSmDialogueBeat
    {
        public string speaker;
        public string line;
        public bool useWhistlePortrait;

        public XanhSmDialogueBeat(string speaker, string line, bool useWhistlePortrait = false)
        {
            this.speaker = speaker;
            this.line = line;
            this.useWhistlePortrait = useWhistlePortrait;
        }
    }

    /// <summary>
    /// Lightweight session bridge deciding whether Scene_BusTerminal opens in Morning Arrival
    /// or Pre-Tet DepartureHome mode, with safe fallback from SaveSlotData.
    /// </summary>
    public static class BusTerminalSessionBridge
    {
        static BusTerminalMode? requestedMode;

        public static void RequestArrival() => requestedMode = BusTerminalMode.Arrival;
        public static void RequestDepartureHome() => requestedMode = BusTerminalMode.DepartureHome;
        public static void ClearRequest() => requestedMode = null;

        public static BusTerminalMode ResolveAndConsume(SaveSlotData slot)
        {
            if (requestedMode.HasValue)
            {
                BusTerminalMode mode = requestedMode.Value;
                requestedMode = null;
                return mode;
            }

            if (slot != null && slot.isReadyToGoHome)
                return BusTerminalMode.DepartureHome;

            return BusTerminalMode.Arrival;
        }
    }
}
