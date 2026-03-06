using System.Collections.Generic;
using UnityEngine;
using WanderingCrafter.World;

namespace WanderingCrafter.World
{
    /// <summary>
    /// Мастер-конфиг карты мира.
    /// Содержит все локации и стартовую точку.
    /// Редактируется в инспекторе — просто перетащи LocationSO в список.
    /// </summary>
    [CreateAssetMenu(fileName = "WorldMap", menuName = "WC/World/WorldMap")]
    public class WorldMapSO : ScriptableObject
    {
        [Header("Locations")]
        public List<LocationSO> allLocations = new();
        public LocationSO       startLocation;

        /// <summary>
        /// Найти локацию по id (используется при загрузке сохранения)
        /// </summary>
        public LocationSO GetById(string id)
        {
            foreach (var loc in allLocations)
                if (loc.id == id) return loc;
            return null;
        }

        /// <summary>
        /// Все локации доступные из данной (соседи)
        /// </summary>
        public List<LocationSO> GetConnections(LocationSO from) => from.connections;
    }
}
