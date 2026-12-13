using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace ItemBadges
{
    /// <summary>
    /// 物品刷新、旋转与拖拽显隐后重绘角标。标签匹配改写后补一次 Apply。
    /// 禁止在主菜单 PatchAll 阶段直接补丁 WaterFeatureHelper / WaterHelper / MachinePurifier / SpriteHelper：
    /// 会提前触发静态构造，把 PURE_WATER_DISPLAY、Liquid.Liquids 等锁死为系统默认语言。
    /// 这些补丁统一放到 LatePatches 在进游戏后应用。
    /// 拿起/放下检测仪、放大镜，或改走私者暗格时刷新全部。
    /// </summary>
    [HarmonyPatch]
    internal static class ValidateSelectLockedPatch
    {
        private static MethodBase TargetMethod()
        {
            return AccessTools.Method(typeof(GameItemElement), "ValidateSelectLocked");
        }

        private static void Postfix(GameItemElement __instance)
        {
            ApplyWithTools(__instance);
        }

        internal static void ApplyWithTools(GameItemElement element)
        {
            bool tool = ToolAccess.IsTool(element);
            if (tool)
            {
                ToolAccess.Invalidate();
            }

            BadgeRenderer.Apply(element);
            if (tool)
            {
                BadgeRenderer.RefreshAll();
            }
        }
    }

    [HarmonyPatch(typeof(GameItemElement), nameof(GameItemElement.ToggleBackground))]
    internal static class ToggleBackgroundPatch
    {
        private static void Postfix(GameItemElement __instance)
        {
            ValidateSelectLockedPatch.ApplyWithTools(__instance);
        }
    }

    [HarmonyPatch]
    internal static class ItemRotatePatch
    {
        private static System.Collections.Generic.IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(GameItemElement), nameof(GameItemElement.GridRotCCW));
            yield return AccessTools.Method(typeof(GameItemElement), nameof(GameItemElement.GridRotCW));
            yield return AccessTools.Method(typeof(GameItemElement), nameof(GameItemElement.GridRot180));
            yield return AccessTools.Method(typeof(GameItemElement), nameof(GameItemElement.GridFlipX));
            yield return AccessTools.Method(typeof(GameItemElement), nameof(GameItemElement.GridFlipY));
        }

        private static void Postfix(GameItemElement __instance)
        {
            BadgeRenderer.Apply(__instance);
        }
    }

    [HarmonyPatch(typeof(GameSlotInventory), nameof(GameSlotInventory.UncheckedAccept))]
    internal static class ToolboxSlotAcceptPatch
    {
        private static void Postfix(GameSlotInventory __instance, GameItem item)
        {
            BadgeRenderer.ApplyItem(item);
            if (IsToolboxSlot(__instance) || ToolAccess.IsTool(item))
            {
                ToolAccess.Invalidate();
                BadgeRenderer.RefreshAll();
            }
        }

        internal static bool IsToolboxSlot(GameSlotInventory slot)
        {
            string id = slot != null ? slot.identifier : null;
            return id != null && id.StartsWith(ToolboxHelper.TOOLBOX_SLOT_ID_PREFIX);
        }
    }

    [HarmonyPatch(typeof(GameSlotInventory), nameof(GameSlotInventory.Expel))]
    internal static class ToolboxSlotExpelPatch
    {
        private static void Postfix(GameSlotInventory __instance, GameItem item)
        {
            if (ToolboxSlotAcceptPatch.IsToolboxSlot(__instance) || ToolAccess.IsTool(item))
            {
                ToolAccess.Invalidate();
                BadgeRenderer.RefreshAll();
            }
        }
    }

    [HarmonyPatch(typeof(GameGridInventory), nameof(GameGridInventory.UncheckedAccept))]
    internal static class GridAcceptPatch
    {
        private static void Postfix(GameGridInventory __instance, GameItem item, bool __result)
        {
            if (!__result)
            {
                return;
            }

            BadgeRenderer.ApplyItem(item);
            if (ShouldRefresh(__instance, item))
            {
                ToolAccess.Invalidate();
                BadgeRenderer.RefreshAll();
            }
        }

        internal static bool ShouldRefresh(GameInventory inventory, GameItem item)
        {
            if (ToolAccess.IsTool(item) || IsSmugglerInventory(inventory))
            {
                return true;
            }

            return item != null && item.contentWindow != null;
        }

        internal static bool IsSmugglerInventory(GameInventory inventory)
        {
            return inventory != null && inventory.identifier == "smuggler_bay";
        }
    }

    [HarmonyPatch(typeof(GameGridInventory), nameof(GameGridInventory.Expel))]
    internal static class GridExpelPatch
    {
        private static void Postfix(GameGridInventory __instance, GameItem item, bool __result)
        {
            if (__result && GridAcceptPatch.ShouldRefresh(__instance, item))
            {
                ToolAccess.Invalidate();
                BadgeRenderer.RefreshAll();
            }
        }
    }

    [HarmonyPatch(typeof(ItemFeature), nameof(ItemFeature.ExposeFeature))]
    internal static class ExposeFeaturePatch
    {
        private static void Postfix(ItemFeature __instance)
        {
            if (__instance == null || EmporiumEntry.Instance == null)
            {
                return;
            }

            GameItem parent = __instance.GetParentItem();
            if (parent == null)
            {
                return;
            }

            BadgeRenderer.ApplyItem(parent);
            // MatchWaterLabel / OnMatch 在 ExposeFeature 之后才调 OnWaterLabelUpdated 写入 customIntValue1。
            ModHelper.Delay(ModEntry.MOD_ID, 0f, () => BadgeRenderer.ApplyItem(parent));
        }
    }

    [HarmonyPatch]
    internal static class LabelerElementStartPatch
    {
        private static MethodBase TargetMethod()
        {
            return AccessTools.Method(typeof(LabelerElement), "Start");
        }

        private static void Postfix(LabelerElement __instance, ItemFeature ___thisFeature)
        {
            if (__instance == null || __instance.dropdown == null || ___thisFeature == null || EmporiumEntry.Instance == null)
            {
                return;
            }

            GameItem parent = ___thisFeature.GetParentItem();
            if (parent == null)
            {
                return;
            }

            __instance.dropdown.onValueChanged.AddListener(_ =>
            {
                ModHelper.Delay(ModEntry.MOD_ID, 0f, () => BadgeRenderer.ApplyItem(parent));
            });
        }
    }

    [HarmonyPatch(typeof(LabelerUIManager), nameof(LabelerUIManager.CloseUI))]
    internal static class LabelerClosePatch
    {
        private static void Prefix(GameItem ___curItem, out GameItem __state)
        {
            __state = ___curItem;
        }

        private static void Postfix(GameItem __state)
        {
            BadgeRenderer.ApplyItem(__state);
        }
    }
}
