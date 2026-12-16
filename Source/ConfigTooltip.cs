using System;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace ItemBadges
{
    /// <summary>
    /// 本模组设置页感叹号：加宽提示框并开启换行。只作用于本模组 CustomLinks。
    /// 用 TooltipManager 的公开物体改宽度，避免 FieldRefAccess 触发 reflection-external。
    /// </summary>
    [HarmonyPatch(typeof(TooltipManager), nameof(TooltipManager.SetAndShowTooltip), new[] { typeof(string), typeof(Component) })]
    internal static class ConfigTooltip
    {
        #region MARK: 加宽
        private const float MinWidth = 240f;
        private const float MaxWidth = 560f;

        private static bool widePending;

        public static Func<string> Wrap(Func<string> provider)
        {
            if (provider == null)
            {
                return null;
            }

            return () =>
            {
                widePending = true;
                try
                {
                    return provider() ?? "";
                }
                catch
                {
                    widePending = false;
                    throw;
                }
            };
        }

        private static void Postfix(TooltipManager __instance, string message)
        {
            if (!widePending)
            {
                return;
            }

            widePending = false;
            if (__instance == null)
            {
                return;
            }

            TMP_Text content = __instance.content;
            if (content != null)
            {
                content.enableWordWrapping = true;
                content.overflowMode = TextOverflowModes.Overflow;
            }

            GameObject tip = __instance.tooltipGameobject;
            RectTransform rect = tip != null ? tip.GetComponent<RectTransform>() : null;
            if (rect == null)
            {
                return;
            }

            float preferred = content != null ? content.GetPreferredValues(message ?? "").x : MaxWidth;
            float width = Mathf.Clamp(preferred + 12f, MinWidth, MaxWidth);
            rect.sizeDelta = new Vector2(width, rect.sizeDelta.y);
            __instance.UpdateTooltipPosition();
        }
        #endregion
    }
}
