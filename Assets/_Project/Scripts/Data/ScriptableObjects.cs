using System;
using System.Collections.Generic;
using UnityEngine;

namespace WanderingCrafter.Data
{
    // ────────────────────────────────────────────────────────────────────────────
    // ITEM
    // ────────────────────────────────────────────────────────────────────────────

    public enum ItemRarity { Common, Uncommon, Rare, Epic, Legendary }
    public enum ItemTag    { Resource, Food, Tool, Part, Fuel, KeyItem }

    [CreateAssetMenu(fileName = "Item_", menuName = "WC/Data/Item")]
    public class ItemSO : ScriptableObject
    {
        [Header("Identity")]
        public string   id;           // Stable string ID used in save data — NEVER change after ship
        public string   displayName;
        [TextArea] public string description;
        public Sprite   icon;

        [Header("Properties")]
        public ItemRarity rarity = ItemRarity.Common;
        public int        stackSize = 99;
        public List<ItemTag> tags = new();

        [Header("Addressables")]
        public string   prefabAddress; // Addressable key for world pickup prefab
    }

    // ────────────────────────────────────────────────────────────────────────────
    // RECIPE
    // ────────────────────────────────────────────────────────────────────────────

    [Serializable]
    public struct ItemStack
    {
        public ItemSO item;
        public int    amount;
    }

    [CreateAssetMenu(fileName = "Recipe_", menuName = "WC/Data/Recipe")]
    public class RecipeSO : ScriptableObject
    {
        public string        id;
        public string        displayName;
        public List<ItemStack> inputs  = new();
        public List<ItemStack> outputs = new();
        public float         craftTime = 1f;   // seconds
        public UnlockConditionSO unlockCondition; // null = always available
    }

    // ────────────────────────────────────────────────────────────────────────────
    // UPGRADE
    // ────────────────────────────────────────────────────────────────────────────

    public enum UpgradeCategory { Vehicle, Companion, Workshop, Skill }

    [CreateAssetMenu(fileName = "Upgrade_", menuName = "WC/Data/Upgrade")]
    public class UpgradeSO : ScriptableObject
    {
        public string          id;
        public string          displayName;
        public UpgradeCategory category;
        public int             maxLevel = 5;
        public List<ItemStack> costPerLevel = new();
        public UnlockConditionSO unlockCondition;

        [Tooltip("Flat numeric bonuses applied by UpgradeSystem")]
        public List<StatModifier> modifiers = new();
    }

    [Serializable]
    public struct StatModifier
    {
        public string statKey;  // e.g. "vehicle.speed", "craft.speed"
        public float  valuePerLevel;
    }

    // ────────────────────────────────────────────────────────────────────────────
    // UNLOCK CONDITION
    // ────────────────────────────────────────────────────────────────────────────

    public enum UnlockType { PlayerLevel, TerritoryCleared, ItemOwned, UpgradeLevel }

    [CreateAssetMenu(fileName = "Unlock_", menuName = "WC/Data/UnlockCondition")]
    public class UnlockConditionSO : ScriptableObject
    {
        public UnlockType type;
        public string     referenceId;  // territory id / item id / upgrade id
        public int        requiredValue;
    }

    // ────────────────────────────────────────────────────────────────────────────
    // TERRITORY
    // ────────────────────────────────────────────────────────────────────────────

    [CreateAssetMenu(fileName = "Territory_", menuName = "WC/Data/Territory")]
    public class TerritorySO : ScriptableObject
    {
        public string   id;
        public string   displayName;
        public Sprite   mapIcon;
        public int      unlockLevel;
        public float    travelTimeSeconds;

        [Header("Loot Table")]
        public List<LootEntry> lootTable = new();

        [Header("Hunting")]
        public List<AnimalSpawnEntry> animals = new();
    }

    [Serializable] public struct LootEntry       { public ItemSO item; public float weight; public int minAmount; public int maxAmount; }
    [Serializable] public struct AnimalSpawnEntry { public AnimalSO animal; public float spawnWeight; }

    // ────────────────────────────────────────────────────────────────────────────
    // COMPANION
    // ────────────────────────────────────────────────────────────────────────────

    [CreateAssetMenu(fileName = "Companion_", menuName = "WC/Data/Companion")]
    public class CompanionSO : ScriptableObject
    {
        public string   id;
        public string   displayName;
        public Sprite   portrait;
        public string   prefabAddress;

        [Header("Base Stats")]
        public float    baseAttack  = 10f;
        public float    baseDefense = 5f;
        public float    baseSpeed   = 3f;
    }

    // ────────────────────────────────────────────────────────────────────────────
    // ANIMAL (for hunting)
    // ────────────────────────────────────────────────────────────────────────────

    [CreateAssetMenu(fileName = "Animal_", menuName = "WC/Data/Animal")]
    public class AnimalSO : ScriptableObject
    {
        public string          id;
        public string          displayName;
        public string          prefabAddress;
        public float           maxHealth = 100f;
        public List<LootEntry> drops = new();
    }

    // ────────────────────────────────────────────────────────────────────────────
    // GAME CONFIG (master SO injected at bootstrap)
    // ────────────────────────────────────────────────────────────────────────────

    [CreateAssetMenu(fileName = "GameConfig", menuName = "WC/GameConfig")]
    public class GameConfigSO : ScriptableObject
    {
        [Header("Scene Names")]
        public string bootstrapScene  = "Bootstrap";
        public string mainGameScene   = "MainGame";
        public string uiOverlayScene  = "UI_Overlay";

        [Header("Auto-Save")]
        public float autoSaveIntervalSeconds = 60f;

        [Header("Databases — drag all SOs here")]
        public List<ItemSO>      allItems      = new();
        public List<RecipeSO>    allRecipes    = new();
        public List<UpgradeSO>   allUpgrades   = new();
        public List<TerritorySO> allTerritories = new();
        public List<CompanionSO> allCompanions  = new();
    }
}
