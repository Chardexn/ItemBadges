using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace ItemBadges
{
    /// <summary>
    /// 延迟补丁：在进游戏（语言已切换完毕）后再补丁可能间接触发 Liquid / WaterFeatureHelper 静态构造的类型，
    /// 避免主菜单 PatchAll 阶段把水质分析仪成分列表锁死为系统默认语言。
    /// </summary>
    internal static class LatePatches
    {
        private const string HarmonyId = "mod." + ModEntry.MOD_ID + ".late";

        private static Harmony harmony;
        private static readonly List<MethodBase> Patched = new List<MethodBase>();

        #region MARK: 生命周期
        public static void Apply()
        {
            if (harmony != null)
            {
                return;
            }

            harmony = new Harmony(HarmonyId);

            // 化学品纯度变化
            PatchPostfix(
                AccessTools.Method(typeof(ChemicalProductHelper), nameof(ChemicalProductHelper.GradeProduct)),
                nameof(OnItemArg0));
            PatchPostfix(
                AccessTools.Method(
                    typeof(ChemicalProductHelper),
                    nameof(ChemicalProductHelper.SetPurityFeature),
                    new Type[] { typeof(GameItem), typeof(ItemCondition), typeof(ItemCondition) }),
                nameof(OnItemArg0));

            // 净水与液体变化（方法体引用 Liquid.Liquids，禁止在主菜单 PatchAll）
            PatchPostfix(
                AccessTools.Method(typeof(MachinePurifier), nameof(MachinePurifier.PurifyContainer)),
                nameof(OnItemArg0));
            PatchPostfix(
                AccessTools.Method(typeof(SpriteHelper), nameof(SpriteHelper.UpdateWaterContainerSprite)),
                nameof(OnItemArg0));
            PatchPostfix(
                AccessTools.Method(typeof(WaterHelper), nameof(WaterHelper.OnWaterPurificationTabletAdded)),
                nameof(OnItemArg0));
            PatchPostfix(
                AccessTools.Method(typeof(WaterHelper), nameof(WaterHelper.OnWaterPurificationTabletAdded2)),
                nameof(OnItemArg0));
            PatchPostfix(
                AccessTools.Method(typeof(WaterHelper), nameof(WaterHelper.PurifyToBaseWater)),
                nameof(OnItemArg0));
            PatchPostfix(
                AccessTools.Method(typeof(WaterHelper), nameof(WaterHelper.OnUVUsed)),
                nameof(OnItemArg0));
            PatchPostfix(
                AccessTools.Method(typeof(WaterHelper), nameof(WaterHelper.RemoveContaminantFromContainer)),
                nameof(OnItemArg0));
            PatchPostfix(
                AccessTools.Method(typeof(WaterHelper), nameof(WaterHelper.EmptyContainer)),
                nameof(OnItemArg0));

            // 枪械成色变化
            PatchPostfix(
                AccessTools.Method(typeof(GunHelper), nameof(GunHelper.SetEquipmentCondition)),
                nameof(OnItemArg0));

            // 扫描与检查记录（未持有物品扫描后解锁真实品质显示）
            PatchPostfix(
                AccessTools.Method(typeof(WaterScannerUIManager), nameof(WaterScannerUIManager.Open)),
                nameof(OnScannerOpenArg1));
            PatchPostfix(
                AccessTools.Method(typeof(ChemScannerUIManager), nameof(ChemScannerUIManager.Open)),
                nameof(OnScannerOpenArg1));
            PatchPostfix(
                AccessTools.Method(typeof(WaterStripUIManager), nameof(WaterStripUIManager.Open)),
                nameof(OnWaterStripOpen));
            PatchPostfix(
                AccessTools.Method(typeof(InspectionUIManager), nameof(InspectionUIManager.OnInspectItem)),
                nameof(OnScannedArg0));
            PatchPostfix(
                AccessTools.Method(typeof(IngotPurityHelper), nameof(IngotPurityHelper.HandleIngotCheckFlashlight)),
                nameof(OnScannedArg0));
            PatchPostfix(
                AccessTools.Method(typeof(IngotPurityHelper), nameof(IngotPurityHelper.HandleIngotCheckAnalyser)),
                nameof(OnScannedArg0));

            // 所有权变化（购买后立刻刷新角标）
            PatchPostfix(
                AccessTools.Method(typeof(GeneralHelper), nameof(GeneralHelper.SetItemOwned)),
                nameof(OnItemArg0));
        }

        public static void Remove()
        {
            if (harmony == null)
            {
                return;
            }

            for (int i = 0; i < Patched.Count; i++)
            {
                try
                {
                    harmony.Unpatch(Patched[i], HarmonyPatchType.All, HarmonyId);
                }
                catch (Exception ex)
                {
                    ModEntry.Instance?.Log.Warning("LatePatches.Unpatch failed: " + ex.Message);
                }
            }

            Patched.Clear();
            harmony = null;
        }

        private static void PatchPostfix(MethodBase target, string postfixName)
        {
            if (target == null)
            {
                ModEntry.Instance?.Log.Warning("LatePatches target not found for " + postfixName);
                return;
            }

            try
            {
                MethodInfo postfix = AccessTools.Method(typeof(LatePatches), postfixName);
                harmony.Patch(target, postfix: new HarmonyMethod(postfix));
                Patched.Add(target);
            }
            catch (Exception ex)
            {
                ModEntry.Instance?.Log.Warning("LatePatches.Patch failed for " + target.Name + ": " + ex.Message);
            }
        }
        #endregion

        #region MARK: 回调
        private static void OnItemArg0(GameItem __0)
        {
            BadgeRenderer.ApplyItem(__0);
        }

        private static void OnScannedArg0(GameItem __0)
        {
            ScanTracker.MarkScanned(__0);
        }

        private static void OnScannerOpenArg1(GameItem __1)
        {
            ScanTracker.MarkScanned(__1);
        }

        private static void OnWaterStripOpen(WaterStripUIManager __instance)
        {
            if (__instance != null)
            {
                ScanTracker.MarkScanned(__instance.currentWaterContainer);
            }
        }
        #endregion
    }
}
