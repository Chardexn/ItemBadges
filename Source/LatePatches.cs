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
            // PurifyContainer(machine, waterContainer)：角标要刷新的是第 1 参数的容器，不是第 0 参数的机器。
            PatchPostfix(
                AccessTools.Method(typeof(MachinePurifier), nameof(MachinePurifier.PurifyContainer)),
                nameof(OnItemArg1Apply));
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

            // AddWater / EmptyContainer / RemoveMl 会对全部 41 种液体逐一 ModifyTag，引发父容器 41 次全员 Validate。
            // 期间抑制中间态角标校验，结束后对目标容器统一刷新一次。
            PatchPrefixFinalizer(
                AccessTools.Method(typeof(WaterHelper), nameof(WaterHelper.AddWater)),
                nameof(OnWaterBatchPrefix),
                nameof(OnWaterBatchFinalizer));
            PatchPrefixFinalizer(
                AccessTools.Method(typeof(WaterHelper), nameof(WaterHelper.EmptyContainer)),
                nameof(OnWaterBatchPrefix),
                nameof(OnWaterBatchFinalizer));
            PatchPrefixFinalizer(
                AccessTools.Method(typeof(WaterHelper), nameof(WaterHelper.RemoveMl)),
                nameof(OnWaterBatchPrefix),
                nameof(OnWaterBatchFinalizer));

            // 倒水与水质更新会清掉上次扫描/试纸标记，扫描状态需跨操作保留（见回调区说明）。
            PatchPostfix(
                AccessTools.Method(typeof(WaterFeatureHelper), nameof(WaterFeatureHelper.OnLiquidContainerPourInto)),
                nameof(OnPourInto));
            PatchPrefixPostfix(
                AccessTools.Method(typeof(WaterFeatureHelper), nameof(WaterFeatureHelper.UpdateWaterFeature)),
                nameof(OnUpdateWaterFeaturePrefix),
                nameof(OnUpdateWaterFeaturePostfix));

            // 枪械成色变化
            PatchPostfix(
                AccessTools.Method(typeof(GunHelper), nameof(GunHelper.SetEquipmentCondition)),
                nameof(OnItemArg0));

            // 压块数量变化（打包 / 合并 / 手工加入 / 取出一个 / 消耗一个都经 SetCount）
            PatchPostfix(
                AccessTools.Method(typeof(MaterialCompactorHelper), "SetCount"),
                nameof(OnItemArg0));

            // 扫描与检查记录（未持有物品扫描后解锁真实品质显示；试纸消耗后预约工具状态复查）
            PatchPostfix(
                AccessTools.Method(typeof(WaterTestHelper), nameof(WaterTestHelper.HandleWaterCheckTestingStrip)),
                nameof(OnTestingStripSpent));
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

            // 所有权变化（购买后立刻刷新角标；若涉及工具则预约帧末复查）
            PatchPostfix(
                AccessTools.Method(typeof(GeneralHelper), nameof(GeneralHelper.SetItemOwned)),
                nameof(OnItemOwnedChanged));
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

        private static void PatchPrefixPostfix(MethodBase target, string prefixName, string postfixName)
        {
            if (target == null)
            {
                ModEntry.Instance?.Log.Warning("LatePatches target not found for " + prefixName + "/" + postfixName);
                return;
            }

            try
            {
                MethodInfo prefix = AccessTools.Method(typeof(LatePatches), prefixName);
                MethodInfo postfix = AccessTools.Method(typeof(LatePatches), postfixName);
                harmony.Patch(target, prefix: new HarmonyMethod(prefix), postfix: new HarmonyMethod(postfix));
                Patched.Add(target);
            }
            catch (Exception ex)
            {
                ModEntry.Instance?.Log.Warning("LatePatches.Patch failed for " + target.Name + ": " + ex.Message);
            }
        }

        private static void PatchPrefixFinalizer(MethodBase target, string prefixName, string finalizerName)
        {
            if (target == null)
            {
                ModEntry.Instance?.Log.Warning("LatePatches target not found for " + prefixName + "/" + finalizerName);
                return;
            }

            try
            {
                MethodInfo prefix = AccessTools.Method(typeof(LatePatches), prefixName);
                MethodInfo finalizer = AccessTools.Method(typeof(LatePatches), finalizerName);
                harmony.Patch(target, prefix: new HarmonyMethod(prefix), finalizer: new HarmonyMethod(finalizer));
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

        private static void OnItemArg1Apply(GameItem __1)
        {
            BadgeRenderer.ApplyItem(__1);
        }

        private static void OnWaterBatchPrefix()
        {
            BadgeRenderer.BeginValidateSuppression();
        }

        private static void OnWaterBatchFinalizer(GameItem __0, Exception __exception)
        {
            BadgeRenderer.EndValidateSuppression(__exception == null ? __0 : null);
        }

        private static void OnTestingStripSpent()
        {
            BadgeRenderer.ScheduleToolRefresh();
        }

        private static void OnItemOwnedChanged(GameItem __0)
        {
            BadgeRenderer.ApplyItem(__0);
            if (ToolAccess.MayAffectTools(__0))
            {
                BadgeRenderer.ScheduleToolRefresh();
            }
        }

        // UpdateWaterFeature 会在方法体内清掉 LAST_SCAN_RESULT_TAG 并（标签与实际不同时）清掉 STRIP_TESTED_TAG、把特征设为未暴露。
        // 前置先记下当前是否已被扫描/检查，后置把它恢复到 mod 侧扫描记录里；否则真实纯度会退化为仅显示标签（如水经水桶倒灌进净水器净化后）。
        private static bool OnUpdateWaterFeaturePrefix(GameItem __0, out GameItem __state)
        {
            __state = __0 != null && ScanTracker.IsScanned(__0) ? __0 : null;
            return true;
        }

        private static void OnUpdateWaterFeaturePostfix(GameItem __state)
        {
            if (__state != null)
            {
                ScanTracker.MarkScanned(__state);
            }
        }

        // 倒进空容器时其中的水是整体转移：目标容器继承来源容器的扫描状态（游戏只复制标签纯度，不复制扫描记录）。
        private static void OnPourInto(GameItem __0, GameItem __1, bool __2)
        {
            if (__2 && __0 != null && __1 != null && ScanTracker.IsScanned(__1))
            {
                ScanTracker.MarkScanned(__0);
            }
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
