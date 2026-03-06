using System.Collections.Generic;
using UnityEngine;
using WanderingCrafter.Data;

namespace WanderingCrafter.World
{
    public enum LocationType
    {
        Town,       // город — торговля, квесты, найм NPC
        Village,    // деревня — простые ресурсы, дешёвая торговля
        Forest,     // лес — дерево, травы, животные
        Cave,       // пещера — руда, кристаллы, опасность
        Ruins,      // руины — редкие артефакты, лор
        Crossroads, // перекрёсток — быстрый привал
    }

    [CreateAssetMenu(fileName = "Location_", menuName = "WC/World/Location")]
    public class LocationSO : ScriptableObject
    {
        [Header("Identity")]
        public string       id;
        public string       displayName;
        [TextArea]
        public string       description;
        public LocationType locationType;
        public Sprite       icon;          // иконка на карте
        public Sprite       background;    // фон панели локации

        [Header("Map Position")]
        [Tooltip("Позиция узла на карте в локальных координатах WorldMap")]
        public Vector2      mapPosition;

        [Header("Unlock")]
        public bool         isStartLocation = false;
        public int          requiredPlayerLevel = 0;
        [Tooltip("Локации которые нужно посетить чтобы открыть эту")]
        public List<LocationSO> requiredVisits = new();

        [Header("Travel")]
        public float        travelTimeSeconds = 10f;

        [Header("Resources")]
        public List<LootEntry> lootTable = new();
        [Tooltip("Сколько раз можно собрать ресурсы до восстановления")]
        public int          gatherCharges = 3;
        public float        gatherCooldownSeconds = 300f;

        [Header("Connections")]
        [Tooltip("Список локаций напрямую связанных с этой")]
        public List<LocationSO> connections = new();
    }
}
