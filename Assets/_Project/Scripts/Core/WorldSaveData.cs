using System;
using System.Collections.Generic;

namespace WanderingCrafter.Core
{
    [Serializable]
    public class GatherChargeSave
    {
        public string locationId;
        public int    charges;
    }

    [Serializable]
    public class GatherTimeSave
    {
        public string locationId;
        public long   timestamp;
    }

    public partial class WorldSaveData
    {
        public string              currentLocationId   = "";
        public List<string>        discoveredLocations = new();
        public List<GatherChargeSave> gatherCharges    = new();
        public List<GatherTimeSave>   lastGatherTimes  = new();
    }
}
