namespace ItemBadges
{
    /// <summary>
    /// 压块物品已装数量。三台打包工具（废料压块机 / 零件收纳盒 / 电线卷线器）产出的六种压块物品。
    /// 数字显示实际数量（1-20，满载 20）；颜色与箭头按数量占满载比例分 7 档。不需要工具。
    /// </summary>
    internal static class CompactedBadge
    {
        public const string Key = "compacted";

        #region MARK: 注册
        public static void Register()
        {
            BadgeRegistry.Register(Key, TryGet);
        }
        #endregion

        #region MARK: 映射
        public static Badge? TryGet(GameItem item)
        {
            if (!BadgeConfig.CompactedEnabled || item == null || !item.IsTag(MaterialCompactorHelper.COMPACTED_TAG))
            {
                return null;
            }

            return Make(MaterialCompactorHelper.GetCount(item));
        }

        public static Badge[] Legend()
        {
            return new[]
            {
                Make(1), Make(4), Make(7), Make(10), Make(13), Make(16), Make(20)
            };
        }

        private static Badge Make(int count)
        {
            int delta = DeltaForCount(count);
            return new Badge(BadgePalette.ForDelta(delta), count.ToString(), Badge.ArrowForDelta(delta));
        }

        // 数量 1-20 分 7 档对齐现有色阶：1-3 → -3、4-6 → -2、7-9 → -1、10-12 → 0、13-15 → +1、16-18 → +2、19-20 → +3。
        private static int DeltaForCount(int count)
        {
            if (count <= 3)
            {
                return -3;
            }

            if (count <= 6)
            {
                return -2;
            }

            if (count <= 9)
            {
                return -1;
            }

            if (count <= 12)
            {
                return 0;
            }

            if (count <= 15)
            {
                return 1;
            }

            if (count <= 18)
            {
                return 2;
            }

            return 3;
        }
        #endregion

        #region MARK: 调试生成
        public static void SpawnSamples()
        {
            Spawn(MaterialCompactorHelper.COMPACTED_SCRAP_METAL_ID, 1);
            Spawn(MaterialCompactorHelper.COMPACTED_SCRAP_METAL_ID, 10);
            Spawn(MaterialCompactorHelper.COMPACTED_SCRAP_METAL_ID, 20);
            Spawn(MaterialCompactorHelper.COMPACTED_JUNK_ID, 20);
            Spawn(MaterialCompactorHelper.ELECTRONIC_TRAY_ID, 20);
            Spawn(MaterialCompactorHelper.SCREW_BOX_ID, 20);
            Spawn(MaterialCompactorHelper.WIRE_SPOOL_ID, 20);
            Spawn(MaterialCompactorHelper.FILAMENT_SPOOL_ID, 20);
        }

        private static void Spawn(string id, int count)
        {
            GameItem item = ModHelper.SpawnItem(id);
            if (item == null)
            {
                ModEntry.Instance?.Log.Warning(id + " spawn failed.");
                return;
            }

            item.ModifyTag(MaterialCompactorHelper.COMPACTED_COUNT_INT, (TagState state) =>
            {
                state.Enable().SetInt(count);
            });
            BadgeSpawn.Place(item);
        }
        #endregion
    }
}
