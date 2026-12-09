using System;
using MonoMod.RuntimeDetour;
using UnityEngine;

namespace SongCore.Hooks
{
    // TODO: Remove missing characteristic. Might end up in wiped save data.
    /// <summary>
    /// Adds support for custom characteristics to the game's <see cref="BeatmapCharacteristic"/> lookups.
    /// Not bound with Zenject, since the player data is parsed before the app container is installed and would discard
    /// the custom characteristic stats.
    /// The instance must be kept alive for the whole session, since a collected <see cref="Hook"/> undoes itself.
    /// </summary>
    internal sealed class CustomCharacteristicHooks
    {
        private readonly Hook _getBeatmapCharacteristicBySerializedNameHook;
        private readonly Hook _getBeatmapCharacteristicIconHook;
        private readonly Hook _serializedNameHook;
        private readonly Hook _beatmapCharacteristicFromSerializedNameHook;
        private readonly Hook _compoundIdPartNameHook;
        private readonly Hook _sortingOrderHook;
        private readonly Hook _containsRotationEventsHook;
        private readonly Hook _requires360MovementHook;
        private readonly Hook _nameLocalizationKeyHook;
        private readonly Hook _hintLocalizationKeyHook;

        public CustomCharacteristicHooks()
        {
            _getBeatmapCharacteristicBySerializedNameHook = new Hook(typeof(BeatmapCharacteristicCollection).GetMethod(nameof(BeatmapCharacteristicCollection.GetBeatmapCharacteristicBySerializedName))!, GetCustomCharacteristic, true);
            _getBeatmapCharacteristicIconHook = new Hook(typeof(BeatmapCharacteristicCollection).GetMethod(nameof(BeatmapCharacteristicCollection.GetBeatmapCharacteristicIcon))!, GetCustomCharacteristicIcon, true);
            _serializedNameHook = new Hook(typeof(BeatmapCharacteristicExtensions).GetMethod(nameof(BeatmapCharacteristicExtensions.SerializedName), [typeof(BeatmapCharacteristic)])!, GetCustomCharacteristicSerializedName, true);
            _beatmapCharacteristicFromSerializedNameHook = new Hook(typeof(BeatmapCharacteristicExtensions).GetMethod(nameof(BeatmapCharacteristicExtensions.BeatmapCharacteristicFromSerializedName))!, GetCustomCharacteristicFromSerializedName, true);
            _compoundIdPartNameHook = new Hook(typeof(BeatmapCharacteristicExtensions).GetMethod(nameof(BeatmapCharacteristicExtensions.CompoundIdPartName))!, GetCustomCharacteristicCompoundIdPartName, true);
            _sortingOrderHook = new Hook(typeof(BeatmapCharacteristicExtensions).GetMethod(nameof(BeatmapCharacteristicExtensions.SortingOrder))!, GetCustomCharacteristicSortingOrder, true);
            _containsRotationEventsHook = new Hook(typeof(BeatmapCharacteristicExtensions).GetMethod(nameof(BeatmapCharacteristicExtensions.ContainsRotationEvents))!, GetCustomCharacteristicContainsRotationEvents, true);
            _requires360MovementHook = new Hook(typeof(BeatmapCharacteristicExtensions).GetMethod(nameof(BeatmapCharacteristicExtensions.Requires360Movement))!, GetCustomCharacteristicRequires360Movement, true);
            _nameLocalizationKeyHook = new Hook(typeof(BeatmapCharacteristicExtensions).GetMethod(nameof(BeatmapCharacteristicExtensions.NameLocalizationKey))!, GetCustomCharacteristicNameLocalizationKey, true);
            _hintLocalizationKeyHook = new Hook(typeof(BeatmapCharacteristicExtensions).GetMethod(nameof(BeatmapCharacteristicExtensions.HintLocalizationKey))!, GetCustomCharacteristicHintLocalizationKey, true);
        }

        private delegate bool BeatmapCharacteristicFromSerializedNameDelegate(string name, out BeatmapCharacteristic characteristic);

        private BeatmapCharacteristic? FindCustomCharacteristic(string serializedName)
        {
            var customCharacteristics = Collections.customCharacteristics;
            for (var i = 0; i < customCharacteristics.Count; i++)
            {
                if (customCharacteristics[i].serializedName == serializedName)
                {
                    return BeatmapCharacteristic.Degree90 + 1 + i;
                }
            }

            return null;
        }

        private BeatmapCharacteristicSO? FindCustomCharacteristic(BeatmapCharacteristic characteristic)
        {
            var index = characteristic - BeatmapCharacteristic.Degree90 - 1;
            return index >= 0 ? Collections.customCharacteristics[index] : null;
        }

        // Unused since 1.44.2.
        private BeatmapCharacteristicSO? GetCustomCharacteristic(Func<BeatmapCharacteristicCollection, string, BeatmapCharacteristicSO> original, BeatmapCharacteristicCollection instance, string serializedName)
        {
            var result = original(instance, serializedName);

            if (result != null)
            {
                return result;
            }

            var customCharacteristic = FindCustomCharacteristic(serializedName) ?? FindCustomCharacteristic("MissingCharacteristic");
            return customCharacteristic != null ? FindCustomCharacteristic((BeatmapCharacteristic)customCharacteristic) : null;
        }

        private Sprite GetCustomCharacteristicIcon(Func<BeatmapCharacteristicCollection, BeatmapCharacteristic, Sprite> original, BeatmapCharacteristicCollection instance, BeatmapCharacteristic characteristic)
        {
            // We can't run the original first as it'll throw a NRE.
            var customCharacteristic = FindCustomCharacteristic(characteristic);
            return customCharacteristic != null ? customCharacteristic._icon : original(instance, characteristic);
        }

        private string GetCustomCharacteristicSerializedName(Func<BeatmapCharacteristic, string> original, BeatmapCharacteristic characteristic)
        {
            var result = original(characteristic);

            if (characteristic <= BeatmapCharacteristic.Degree90)
            {
                return result;
            }

            var customCharacteristic = FindCustomCharacteristic(characteristic);
            return customCharacteristic != null ? customCharacteristic._serializedName : result;
        }

        private bool GetCustomCharacteristicFromSerializedName(BeatmapCharacteristicFromSerializedNameDelegate original, string name, out BeatmapCharacteristic characteristic)
        {
            if (original(name, out characteristic))
            {
                return true;
            }

            var customCharacteristic = FindCustomCharacteristic(name) ?? FindCustomCharacteristic("MissingCharacteristic");

            if (customCharacteristic == null)
            {
                return false;
            }

            characteristic = (BeatmapCharacteristic)customCharacteristic;
            return true;
        }

        private string GetCustomCharacteristicCompoundIdPartName(Func<BeatmapCharacteristic, string> original, BeatmapCharacteristic characteristic)
        {
            var result = original(characteristic);

            if (characteristic <= BeatmapCharacteristic.Degree90)
            {
                return result;
            }

            var customCharacteristic = FindCustomCharacteristic(characteristic);
            return customCharacteristic != null ? customCharacteristic._compoundIdPartName : result;
        }

        private int GetCustomCharacteristicSortingOrder(Func<BeatmapCharacteristic, int> original, BeatmapCharacteristic characteristic)
        {
            var result = original(characteristic);

            if (characteristic <= BeatmapCharacteristic.Degree90)
            {
                return result;
            }

            var customCharacteristic = FindCustomCharacteristic(characteristic);
            return customCharacteristic != null ? customCharacteristic._sortingOrder : result;
        }

        private bool GetCustomCharacteristicContainsRotationEvents(Func<BeatmapCharacteristic, bool> original, BeatmapCharacteristic characteristic)
        {
            if (original(characteristic))
            {
                return true;
            }

            var customCharacteristic = FindCustomCharacteristic(characteristic);
            return customCharacteristic != null && customCharacteristic._containsRotationEvents;
        }

        private bool GetCustomCharacteristicRequires360Movement(Func<BeatmapCharacteristic, bool> original, BeatmapCharacteristic characteristic)
        {
            if (original(characteristic))
            {
                return true;
            }

            var customCharacteristic = FindCustomCharacteristic(characteristic);
            return customCharacteristic != null && customCharacteristic._requires360Movement;
        }

        private string GetCustomCharacteristicNameLocalizationKey(Func<BeatmapCharacteristic, string> original, BeatmapCharacteristic characteristic)
        {
            var result = original(characteristic);

            if (characteristic <= BeatmapCharacteristic.Degree90)
            {
                return result;
            }

            var customCharacteristic = FindCustomCharacteristic(characteristic);
            return customCharacteristic != null ? customCharacteristic._characteristicNameLocalizationKey : result;
        }

        private string GetCustomCharacteristicHintLocalizationKey(Func<BeatmapCharacteristic, string> original, BeatmapCharacteristic characteristic)
        {
            var result = original(characteristic);

            if (characteristic <= BeatmapCharacteristic.Degree90)
            {
                return result;
            }

            var customCharacteristic = FindCustomCharacteristic(characteristic);
            return customCharacteristic != null ? customCharacteristic._descriptionLocalizationKey : result;
        }
    }
}
