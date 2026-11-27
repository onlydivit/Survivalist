namespace Survivalist
{
    public enum ObjectiveKind { Sweep, Supplies, Lockdown, Blackout, Extract, Rescue }

    public readonly struct Mission
    {
        public readonly int Number;
        public int District => (Number - 1) / 10;
        public int Tier => (Number - 1) / 5;
        public int Pass => Tier % 2;
        public ObjectiveKind Objective => Number % 10 == 6 ? ObjectiveKind.Rescue : (ObjectiveKind)((Number - 1) % 5);
        public int Capacity => Objective is ObjectiveKind.Supplies or ObjectiveKind.Rescue
            ? System.Math.Min(12, 7 + Tier / 2) : System.Math.Min(8, 3 + Tier / 2);
        public int Targets => Objective == ObjectiveKind.Sweep ? 3 + Tier * 2 : System.Math.Min(4, 2 + Tier / 3);
        public float SpawnInterval => Objective is ObjectiveKind.Supplies or ObjectiveKind.Rescue
            ? 1.15f - Tier * 0.055f : 2.6f - Tier * 0.12f;
        public int HordeSize => 14 + Tier * 3;
        public bool HasBrutes => Number >= 23;
        public bool HasPouncers => Number >= 34;
        public bool Jungle => District == CampaignCatalog.Districts.Length - 1;
        public float HoldTime => 24f + Tier * 3f;
        public float ExtractionTime => 37f - Tier * 1.1f;
        public int StartingReserve => Objective is ObjectiveKind.Supplies or ObjectiveKind.Rescue
            ? 54 - Tier * 2 : System.Math.Max(18, 36 - Tier * 2);
        public bool GunfireAttracts => Number >= 2;
        public string Name => CampaignCatalog.Names[Number - 1];
        public string DistrictName => CampaignCatalog.Districts[District];
        public string Order => CampaignCatalog.Orders[(int)Objective];
        public string Brief => CampaignCatalog.Briefs[(int)Objective];

        public Mission(int number)
        {
            if (number < 1 || number > CampaignCatalog.Count)
                throw new System.ArgumentOutOfRangeException(nameof(number));
            Number = number;
        }
    }

    public static class CampaignCatalog
    {
        public const int Count = 50;
        public const int DistrictSize = 10;
        public static readonly string[] Districts =
        {
            "Hollow Market", "Ashline Foundry", "Dead Mile", "Floodlight Stadium", "The Overgrowth"
        };
        public static readonly string[] DistrictNotes =
        {
            "Half-collapsed grocery store and loading yard",
            "Furnaces, hot pipework and service corridors",
            "Destroyed cars and an abandoned highway",
            "Empty stands around a ruined football pitch",
            "Dense jungle with blind corners and mutant ambushes"
        };
        public static readonly string[] Orders =
        {
            "Clear the route", "Transport supplies", "Hold the shelter", "Restore power", "Reach extraction", "Rescue hostages"
        };
        internal static readonly string[] Briefs =
        {
            "Clear the infected from the approach. Use the marked supply boxes to keep your weapon loaded.",
            "Carry the marked caches to the safe gate. Opening a cache brings a horde from the surrounding streets.",
            "Start the gate timer. Hold to repair the barriers when they take damage, then enter the shelter.",
            "Restore the marked fuse boxes. Each one lights a route and sounds an alarm. Watch for faster infected.",
            "Call for pickup and cross the district before it closes. Throw a decoy to pull infected off your route.",
            "Reach the hostage rally point and escort both hostages to the marked refuge. All three of you must survive."
        };
        internal static readonly string[] Names =
        {
            "First Contact", "Empty Shelves", "Shutter Hold", "Cold Circuit", "Loading Bay",
            "Checkout Rescue", "Stockroom Run", "Back Door", "Emergency Current", "Lot Evacuation",
            "Hot Metal", "Lost Shipment", "Furnace Watch", "Dead Switch", "Freight Departure",
            "Furnace Rescue", "Backlot Stock", "Pressure Hold", "Red Line", "Last Transport",
            "Quiet Highway", "Roadside Rations", "Underpass Stand", "Signal Failure", "Wrong Way Out",
            "Wreckage Rescue", "Buried Cargo", "Median Defense", "Dead Signals", "Last Exit",
            "Empty Stands", "Concession Run", "Hold the Tunnel", "Floodlight Failure", "Pitch Pickup",
            "Locker Room Rescue", "Stadium Stores", "Gate Defense", "Night Match", "Final Whistle",
            "Tree Line", "Lost Expedition", "Camp Under Siege", "No Signal", "Canopy Crossing",
            "Canopy Rescue", "Supply Trail", "The Break Point", "Black Canopy", "Last Light"
        };
    }
}
