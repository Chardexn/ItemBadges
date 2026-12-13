namespace ItemBadges
{
    /// <summary>
    /// 金属锭纯度。平均 (Fair, 售价±0%) 为 0。
    /// 标签档读假标签，真实档读实际纯度。
    /// 极低 -2 / 低 -1 / 平均 0 / 高 +1 / 极高 +2 / 完美 +3。
    /// </summary>
    internal static class IngotBadge
    {
        public const string Key = "ingot";
        private const int BaselineLevel = 7;

        #region MARK: 注册
        public static void Register()
        {
            BadgeRegistry.Register(Key, TryGetResult);
        }
        #endregion

        #region MARK: 映射
        public static BadgeResult? TryGetResult(GameItem item)
        {
            if (!BadgeConfig.IngotEnabled || item == null || !item.IsTag(IngotPurityHelper.INGOT_PURITY_TAG))
            {
                return null;
            }

            string realId = IngotPurityHelper.GetPurity(item);
            string fakeId = IngotPurityHelper.GetFakePurity(item);
            Badge? real = BadgeFromPurity(realId);
            Badge? label = BadgeFromPurity(string.IsNullOrEmpty(fakeId) ? realId : fakeId);

            PurityMode mode = BadgeConfig.PurityDisplay;
            if (mode == PurityMode.Label)
            {
                return label.HasValue ? BadgeResult.Single(label.Value) : (BadgeResult?)null;
            }

            bool canSeeReal = ScanTracker.CanShowReal(item);
            if (mode == PurityMode.Real)
            {
                return canSeeReal && real.HasValue ? BadgeResult.Single(real.Value) : (BadgeResult?)null;
            }

            if (!canSeeReal)
            {
                return label.HasValue ? BadgeResult.Single(label.Value) : (BadgeResult?)null;
            }

            if (real.HasValue && label.HasValue)
            {
                return BadgeResult.Dual(real.Value, label.Value);
            }

            Badge? fallback = real ?? label;
            return fallback.HasValue ? BadgeResult.Single(fallback.Value) : (BadgeResult?)null;
        }

        private static Badge? BadgeFromPurity(string purity)
        {
            if (string.IsNullOrEmpty(purity)
                || !IngotPurityHelper.ingotPurities.TryGetValue(purity, out IngotPurityHelper.IngotPurity data))
            {
                return null;
            }

            return Badge.FromDelta(data.PurityLevel - BaselineLevel);
        }

        public static Badge[] Legend()
        {
            return new[]
            {
                Badge.FromDelta(-2),
                Badge.FromDelta(-1),
                Badge.FromDelta(0),
                Badge.FromDelta(1),
                Badge.FromDelta(2),
                Badge.FromDelta(3)
            };
        }
        #endregion

        #region MARK: 调试生成
        public static void SpawnSamples()
        {
            Spawn(IngotPurityHelper.INGOT_PURITY_VERY_LOW);
            Spawn(IngotPurityHelper.INGOT_PURITY_LOW);
            Spawn(IngotPurityHelper.INGOT_PURITY_FAIR);
            Spawn(IngotPurityHelper.INGOT_PURITY_HIGH);
            Spawn(IngotPurityHelper.INGOT_PURITY_VERY_HIGH);
            Spawn(IngotPurityHelper.INGOT_PURITY_PERFECT);
        }

        private static void Spawn(string purity)
        {
            GameItem item = ModHelper.SpawnItem("metal_ingot");
            if (item == null)
            {
                ModEntry.Instance?.Log.Warning("metal_ingot spawn failed.");
                return;
            }

            IngotPurityHelper.SetPurity(item, purity);
            BadgeSpawn.Place(item);
        }
        #endregion
    }
}
