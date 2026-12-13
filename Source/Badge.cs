using UnityEngine;

namespace ItemBadges
{
    /// <summary>
    /// 角标数据。provider 返回 null 表示该物品不显示角标。
    /// </summary>
    internal readonly struct Badge
    {
        public readonly Color Color;
        public readonly string Number;
        public readonly string Arrow;

        public Badge(Color color, string number, string arrow)
        {
            Color = color;
            Number = number ?? "";
            Arrow = string.IsNullOrEmpty(arrow) ? "-" : arrow;
        }

        public string Glyph(BadgeStyle style)
        {
            switch (style)
            {
                case BadgeStyle.Number:
                    return Number;
                case BadgeStyle.Arrow:
                    return Arrow;
                default:
                    return "";
            }
        }

        public static string FormatDelta(int delta)
        {
            if (delta > 0)
            {
                return "+" + delta;
            }

            if (delta == 0)
            {
                return "+0";
            }

            return delta.ToString();
        }

        public static string ArrowForDelta(int delta)
        {
            if (delta > 0)
            {
                return "^";
            }

            if (delta < 0)
            {
                return "v";
            }

            return "-";
        }

        public static Badge FromDelta(int delta, Color? color = null)
        {
            Color fill = color ?? BadgePalette.ForDelta(delta);
            return new Badge(fill, FormatDelta(delta), ArrowForDelta(delta));
        }

        public bool VisuallyEquals(Badge other, BadgeStyle style)
        {
            Color32 a = Color;
            Color32 b = other.Color;
            if (a.r != b.r || a.g != b.g || a.b != b.b)
            {
                return false;
            }

            return Glyph(style) == other.Glyph(style);
        }
    }

    /// <summary>
    /// 解析结果：Primary 为主角标（或真实纯度），Secondary 为可选次角标（标签纯度）。
    /// </summary>
    internal readonly struct BadgeResult
    {
        public readonly Badge Primary;
        public readonly Badge? Secondary;

        public bool HasDual => Secondary.HasValue;

        public BadgeResult(Badge primary, Badge? secondary = null)
        {
            Primary = primary;
            Secondary = secondary;
        }

        public static BadgeResult Single(Badge badge)
        {
            return new BadgeResult(badge, null);
        }

        public static BadgeResult Dual(Badge real, Badge label)
        {
            if (real.VisuallyEquals(label, BadgeConfig.Style))
            {
                return new BadgeResult(real, null);
            }

            return new BadgeResult(real, label);
        }

        public static implicit operator BadgeResult(Badge badge)
        {
            return new BadgeResult(badge, null);
        }
    }
}
