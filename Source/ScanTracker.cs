using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace ItemBadges
{
    /// <summary>
    /// 追踪未持有物品（商人/顾客商品）是否已被玩家扫描或检查。
    /// </summary>
    internal static class ScanTracker
    {
        private static readonly HashSet<int> ScannedIds = new HashSet<int>();
        private static readonly ConditionalWeakTable<GameItem, object> ScannedItems =
            new ConditionalWeakTable<GameItem, object>();
        private static readonly object Marker = new object();

        #region MARK: 记录
        public static void MarkScanned(GameItem item)
        {
            if (item == null)
            {
                return;
            }

            if (item.uniqueId != 0)
            {
                ScannedIds.Add(item.uniqueId);
            }

            if (!ScannedItems.TryGetValue(item, out _))
            {
                ScannedItems.Add(item, Marker);
            }

            BadgeRenderer.ApplyItem(item);
        }

        public static void Clear()
        {
            ScannedIds.Clear();
        }
        #endregion

        #region MARK: 查询
        public static bool CanShowReal(GameItem item)
        {
            if (!BadgeConfig.RequireScanUnowned || item == null)
            {
                return true;
            }

            if (GeneralHelper.IsItemEffectivelyOwned(item))
            {
                return true;
            }

            return IsScanned(item);
        }

        public static bool IsScanned(GameItem item)
        {
            if (item == null)
            {
                return false;
            }

            if (item.uniqueId != 0 && ScannedIds.Contains(item.uniqueId))
            {
                return true;
            }

            if (ScannedItems.TryGetValue(item, out _))
            {
                return true;
            }

            if (item.IsTag(WaterHelper.LAST_SCAN_RESULT_TAG) || item.IsTag(WaterHelper.STRIP_TESTED_TAG))
            {
                return true;
            }

            if (item.IsTag(IngotPurityHelper.INGOT_PURITY_TAG))
            {
                ItemFeature ingotFeature = item.FindItemFeatureByID(IngotPurityHelper.INGOT_PURITY_TAG);
                if (ingotFeature != null && (ingotFeature.IsFeatureDiscovered() || ingotFeature.IsExposed()))
                {
                    return true;
                }
            }

            if (IsCategoryExposed(item, "CATEGORY_WATER_PURITY")
                || IsCategoryExposed(item, "CATEGORY_CHEMICAL_PURITY")
                || IsCategoryExposed(item, GunBadge.Category))
            {
                return true;
            }

            return false;
        }

        private static bool IsCategoryExposed(GameItem item, string category)
        {
            ItemFeature feature = item.FindItemFeatureByCategory(category);
            return feature != null && feature.IsExposed();
        }
        #endregion
    }
}
