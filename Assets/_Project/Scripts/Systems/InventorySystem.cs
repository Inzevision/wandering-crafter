using System;
using System.Collections.Generic;
using UnityEngine;
using WanderingCrafter.Data;
using WanderingCrafter.Core;

namespace WanderingCrafter.Systems
{
    /// <summary>
    /// Pure C# service — no MonoBehaviour, no scene dependency.
    /// Injected as Singleton via VContainer.
    /// 
    /// Items are referenced by ItemSO.id (string) in save data,
    /// never by direct SO reference, to survive asset reimports.
    /// </summary>
    public class InventorySystem
    {
        // slot index → (itemId, amount)
        private readonly Dictionary<string, int> _slots = new();

        public event Action<string, int> OnItemChanged; // (itemId, newAmount)
        public event Action              OnInventoryChanged;

        // ── Queries ──────────────────────────────────────────────────────────────

        public int  GetAmount(string itemId)   => _slots.GetValueOrDefault(itemId, 0);
        public int  GetAmount(ItemSO item)     => GetAmount(item.id);
        public bool Has(string itemId, int n)  => GetAmount(itemId) >= n;
        public bool Has(ItemStack stack)       => Has(stack.item.id, stack.amount);

        public bool HasAll(IEnumerable<ItemStack> stacks)
        {
            foreach (var s in stacks)
                if (!Has(s)) return false;
            return true;
        }

        // ── Mutations ────────────────────────────────────────────────────────────

        public bool TryAdd(string itemId, int amount, int maxStack = 999)
        {
            if (amount <= 0) return false;
            var current = GetAmount(itemId);
            if (current + amount > maxStack)
            {
                Debug.LogWarning($"[Inventory] Stack overflow: {itemId}");
                return false;
            }

            _slots[itemId] = current + amount;
            Notify(itemId);
            return true;
        }

        public bool TryAdd(ItemSO item, int amount) => TryAdd(item.id, amount, item.stackSize);

        public bool TryRemove(string itemId, int amount)
        {
            if (!Has(itemId, amount)) return false;

            _slots[itemId] -= amount;
            if (_slots[itemId] <= 0) _slots.Remove(itemId);

            Notify(itemId);
            return true;
        }

        public bool TryRemoveAll(IEnumerable<ItemStack> stacks)
        {
            if (!HasAll(stacks)) return false;
            foreach (var s in stacks) TryRemove(s.item.id, s.amount);
            return true;
        }

        // ── Persistence ──────────────────────────────────────────────────────────

        public void LoadFrom(InventorySaveData data)
        {
            _slots.Clear();
            if (data?.entries == null) return;
            foreach (var e in data.entries)
                _slots[e.itemId] = e.amount;
            OnInventoryChanged?.Invoke();
        }

        public void WriteTo(InventorySaveData data)
        {
            data.entries = new List<InventoryEntry>();
            foreach (var kv in _slots)
                data.entries.Add(new InventoryEntry { itemId = kv.Key, amount = kv.Value });
        }

        // ── Private ──────────────────────────────────────────────────────────────

        private void Notify(string itemId)
        {
            OnItemChanged?.Invoke(itemId, GetAmount(itemId));
            OnInventoryChanged?.Invoke();
        }
    }
}
