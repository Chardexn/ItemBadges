using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.UI;

namespace ItemBadges
{
    /// <summary>
    /// 在物品实际占用格的角落画角标（叠在图标之上）。
    /// 不规则形状（枪械）贴最近的实心格，不落到包围盒缺口里。
    /// middle 仍是未旋转本地尺寸，要用 globalWidth/Height。
    /// </summary>
    internal static class BadgeRenderer
    {
        private const int InsetPx = 1;
        private const float AlternateIntervalSec = 1.0f;

        private static readonly ConditionalWeakTable<GameItemElement, Nodes> NodeTable =
            new ConditionalWeakTable<GameItemElement, Nodes>();

        private static readonly List<WeakReference<GameItemElement>> Tracked =
            new List<WeakReference<GameItemElement>>();

        private static bool loggedError;
        private static bool loopRunning;
        private static bool showLabelPhase;
        private static bool holdKeyDown;

        #region MARK: 循环驱动
        public static void StartLoop()
        {
            if (loopRunning)
            {
                return;
            }

            loopRunning = true;
            ModHelper.StartCoroutine(ModEntry.MOD_ID, DualUpdateLoop());
        }

        public static void StopLoop()
        {
            loopRunning = false;
            showLabelPhase = false;
            holdKeyDown = false;
        }

        private static IEnumerator DualUpdateLoop()
        {
            float elapsed = 0f;
            while (loopRunning)
            {
                if (BadgeConfig.UseBothPurity)
                {
                    DualDisplayMode mode = BadgeConfig.DualDisplay;
                    if (mode == DualDisplayMode.Alternate)
                    {
                        elapsed += Time.unscaledDeltaTime;
                        if (elapsed >= AlternateIntervalSec)
                        {
                            elapsed = 0f;
                            showLabelPhase = !showLabelPhase;
                            RefreshDualOnly();
                        }
                    }
                    else if (mode == DualDisplayMode.HoldKey)
                    {
                        elapsed = 0f;
                        bool pressed = IsHoldKeyPressed();
                        if (pressed != holdKeyDown)
                        {
                            holdKeyDown = pressed;
                            RefreshDualOnly();
                        }
                    }
                    else
                    {
                        elapsed = 0f;
                    }
                }
                else
                {
                    elapsed = 0f;
                }

                yield return null;
            }
        }

        private static bool ShowingHoldLabel()
        {
            bool defaultLabel = BadgeConfig.HoldDefaultIsLabel;
            return holdKeyDown ? !defaultLabel : defaultLabel;
        }

        private static bool IsHoldKeyPressed()
        {
            switch (BadgeConfig.HoldKey)
            {
                case HoldSwapKey.Shift:
                    return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                case HoldSwapKey.Ctrl:
                    return Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
                case HoldSwapKey.Tab:
                    return Input.GetKey(KeyCode.Tab);
                case HoldSwapKey.Space:
                    return Input.GetKey(KeyCode.Space);
                default:
                    return Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
            }
        }

        private static void RefreshDualOnly()
        {
            for (int i = Tracked.Count - 1; i >= 0; i--)
            {
                if (!Tracked[i].TryGetTarget(out GameItemElement element) || element.IsDestroyed())
                {
                    Tracked.RemoveAt(i);
                    continue;
                }

                if (NodeTable.TryGetValue(element, out Nodes nodes) && nodes.HasDual)
                {
                    Apply(element);
                }
            }
        }
        #endregion

        #region MARK: 应用
        public static void Apply(GameItemElement element)
        {
            try
            {
                ApplyUnchecked(element);
            }
            catch (Exception ex)
            {
                if (!loggedError)
                {
                    loggedError = true;
                    ModEntry.Instance?.Log.Error("BadgeRenderer.Apply failed: " + ex);
                }
            }
        }

        public static void RefreshAll()
        {
            ToolAccess.Invalidate();
            PruneTracked();
            for (int i = 0; i < Tracked.Count; i++)
            {
                if (Tracked[i].TryGetTarget(out GameItemElement element) && !element.IsDestroyed())
                {
                    Apply(element);
                }
            }
        }

        public static void RefreshWorld()
        {
            ToolAccess.Scan();
            ToolAccess.ForEachItem(ApplyItem);
        }

        public static void ApplyItem(GameItem item)
        {
            if (item is GameItemElement element)
            {
                Apply(element);
            }
        }

        private static void PruneTracked()
        {
            for (int i = Tracked.Count - 1; i >= 0; i--)
            {
                if (!Tracked[i].TryGetTarget(out GameItemElement element) || element.IsDestroyed())
                {
                    Tracked.RemoveAt(i);
                }
            }
        }

        private static void ApplyUnchecked(GameItemElement element)
        {
            if (element == null || element.IsDestroyed() || element.middle == null)
            {
                return;
            }

            Nodes nodes = GetOrCreate(element);
            bool hide = element.isDebugMenu
                || element.background == null
                || element.background.image == null
                || !element.background.image.enabled;

            BadgeResult? resolved = hide ? null : BadgeRegistry.Resolve(element);
            if (!resolved.HasValue)
            {
                nodes.HasDual = false;
                Hide(nodes);
                return;
            }

            BadgeResult result = resolved.Value;
            nodes.HasDual = result.HasDual;
            TreeNodeRender primaryNode = EnsureImage(ref nodes.Image, element.middle, "ItemBadge");

            if (!result.HasDual)
            {
                HideSecondary(nodes);
                Sprite sprite = BadgeSprite.Create(result.Primary, BadgeConfig.Style);
                LayoutSprite(primaryNode, element, sprite, BadgeConfig.Corner, false);
                return;
            }

            Badge real = result.Primary;
            Badge label = result.Secondary.Value;
            DualDisplayMode dualMode = BadgeConfig.DualDisplay;

            if (dualMode == DualDisplayMode.SplitCorners)
            {
                BadgeCorner realCorner = BadgeConfig.Corner;
                BadgeCorner labelCorner = OppositeHorizontal(realCorner);
                Sprite realSprite = BadgeSprite.Create(real, BadgeConfig.Style);
                Sprite labelSprite = BadgeSprite.Create(label, BadgeConfig.Style, 1, BadgePalette.LabelBorder);
                TreeNodeRender secondaryNode = EnsureImage(ref nodes.SecondaryImage, element.middle, "ItemBadgeLabel");
                LayoutSprite(primaryNode, element, realSprite, realCorner, true);
                LayoutSprite(secondaryNode, element, labelSprite, labelCorner, true);
                return;
            }

            HideSecondary(nodes);

            if (dualMode == DualDisplayMode.Slash)
            {
                Sprite slashSprite = BadgeSprite.CreateSlash(label, real, BadgeConfig.Style);
                LayoutSprite(primaryNode, element, slashSprite, BadgeConfig.Corner, false);
                return;
            }

            bool showingLabel = dualMode == DualDisplayMode.HoldKey
                ? ShowingHoldLabel()
                : showLabelPhase;
            Sprite chosen = showingLabel
                ? BadgeSprite.Create(label, BadgeConfig.Style, 1, BadgePalette.LabelBorder)
                : BadgeSprite.Create(real, BadgeConfig.Style);
            LayoutSprite(primaryNode, element, chosen, BadgeConfig.Corner, false);
        }
        #endregion

        #region MARK: 节点
        private static Nodes GetOrCreate(GameItemElement element)
        {
            if (NodeTable.TryGetValue(element, out Nodes existing))
            {
                return existing;
            }

            Nodes created = new Nodes();
            NodeTable.Add(element, created);
            PruneTracked();
            Tracked.Add(new WeakReference<GameItemElement>(element));
            return created;
        }

        private static TreeNodeRender EnsureImage(ref TreeNodeRender slot, TreeNodeRender parent, string objectName)
        {
            if (slot == null)
            {
                TreeNodeRender node = TreeNodeRender.Instantiate().SetParent(parent);
                node.gameObject.name = objectName;
                node.image.raycastTarget = false;
                node.image.type = Image.Type.Simple;
                node.image.preserveAspect = true;
                slot = node;
            }
            else if (parent != null && slot.rectTransform.parent != parent.rectTransform)
            {
                slot.SetParent(parent);
            }

            return slot;
        }
        #endregion

        #region MARK: 布局
        private static void LayoutSprite(
            TreeNodeRender node,
            GameItemElement element,
            Sprite sprite,
            BadgeCorner corner,
            bool splitDual)
        {
            int grid = UISettings.current.gridSize;
            int px = Mathf.Max(1, grid / 16);
            bool singleCell = IsSingleCell(element.modifiedShape);
            float scale = singleCell ? (splitDual ? 0.5f : 0.6f) : 1f;
            float width = sprite.rect.width * px * scale;
            float height = sprite.rect.height * px * scale;

            // 单格物品上的斜杠合体角标过宽时按格宽钳制，避免溢出。
            float maxWidth = singleCell ? grid - InsetPx * px * 2f : grid * 2f;
            if (width > maxWidth && width > 0f)
            {
                float ratio = maxWidth / width;
                width *= ratio;
                height *= ratio;
                scale *= ratio;
            }

            RectTransform rect = node.rectTransform;
            rect.localEulerAngles = Vector3.zero;
            rect.localScale = Vector3.one;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.SetAsLastSibling();
            rect.sizeDelta = new Vector2(width, height);
            ApplyVisualCorner(rect, element, corner, px, scale);
            node.image.sprite = sprite;
            node.image.color = Color.white;
            node.image.enabled = true;
        }

        private static BadgeCorner OppositeHorizontal(BadgeCorner corner)
        {
            switch (corner)
            {
                case BadgeCorner.TopLeft:
                    return BadgeCorner.TopRight;
                case BadgeCorner.TopRight:
                    return BadgeCorner.TopLeft;
                case BadgeCorner.BottomLeft:
                    return BadgeCorner.BottomRight;
                default:
                    return BadgeCorner.BottomLeft;
            }
        }

        private static void ApplyVisualCorner(
            RectTransform rect,
            GameItemElement element,
            BadgeCorner corner,
            int px,
            float scale)
        {
            int grid = UISettings.current.gridSize;
            float s = InsetPx * px * scale;
            float cellL = 0f;
            float cellT = 0f;
            GridShape shape = element.modifiedShape;
            if (TryOccupiedCell(shape, corner, out int col, out int row))
            {
                cellL = col * grid;
                cellT = -row * grid;
            }
            else
            {
                float gw = grid;
                float gh = grid;
                if (shape != null)
                {
                    gw = Mathf.Max(grid, shape.globalWidth * grid);
                    gh = Mathf.Max(grid, shape.globalHeight * grid);
                }

                if (corner == BadgeCorner.TopRight || corner == BadgeCorner.BottomRight)
                {
                    cellL = gw - grid;
                }

                if (corner == BadgeCorner.BottomLeft || corner == BadgeCorner.BottomRight)
                {
                    cellT = -gh + grid;
                }
            }

            Vector2 pivot;
            Vector2 pos;
            switch (corner)
            {
                case BadgeCorner.TopLeft:
                    pivot = new Vector2(0f, 1f);
                    pos = new Vector2(cellL + s, cellT - s);
                    break;
                case BadgeCorner.TopRight:
                    pivot = new Vector2(1f, 1f);
                    pos = new Vector2(cellL + grid - s, cellT - s);
                    break;
                case BadgeCorner.BottomLeft:
                    pivot = new Vector2(0f, 0f);
                    pos = new Vector2(cellL + s, cellT - grid + s);
                    break;
                default:
                    pivot = new Vector2(1f, 0f);
                    pos = new Vector2(cellL + grid - s, cellT - grid + s);
                    break;
            }

            rect.pivot = pivot;
            rect.anchoredPosition = pos;
        }

        private static bool TryOccupiedCell(GridShape shape, BadgeCorner corner, out int col, out int row)
        {
            col = 0;
            row = 0;
            if (shape == null)
            {
                return false;
            }

            int minX = shape.minX;
            int minY = shape.minY;
            int maxX = shape.maxX;
            int maxY = shape.maxY;
            bool preferRight = corner == BadgeCorner.TopRight || corner == BadgeCorner.BottomRight;
            bool preferBottom = corner == BadgeCorner.BottomLeft || corner == BadgeCorner.BottomRight;
            int targetX = preferRight ? maxX : minX;
            int targetY = preferBottom ? maxY : minY;

            bool found = false;
            int bestDist = 0;
            int bestTie = 0;
            int bestGx = minX;
            int bestGy = minY;
            for (int gy = minY; gy <= maxY; gy++)
            {
                for (int gx = minX; gx <= maxX; gx++)
                {
                    if (!shape.Intersects(gx, gy))
                    {
                        continue;
                    }

                    int dist = Math.Abs(gx - targetX) + Math.Abs(gy - targetY);
                    int tie = (preferRight ? gx : -gx) + (preferBottom ? gy : -gy);
                    if (!found || dist < bestDist || (dist == bestDist && tie > bestTie))
                    {
                        found = true;
                        bestDist = dist;
                        bestTie = tie;
                        bestGx = gx;
                        bestGy = gy;
                    }
                }
            }

            if (!found)
            {
                return false;
            }

            col = bestGx - minX;
            row = bestGy - minY;
            return true;
        }

        private static bool IsSingleCell(GridShape shape)
        {
            if (shape == null)
            {
                return true;
            }

            if (shape.globalWidth <= 1 && shape.globalHeight <= 1)
            {
                return true;
            }

            int count = 0;
            for (int gy = shape.minY; gy <= shape.maxY; gy++)
            {
                for (int gx = shape.minX; gx <= shape.maxX; gx++)
                {
                    if (!shape.Intersects(gx, gy))
                    {
                        continue;
                    }

                    count++;
                    if (count > 1)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private static void Hide(Nodes nodes)
        {
            if (nodes.Image != null && nodes.Image.image != null)
            {
                nodes.Image.image.enabled = false;
            }

            HideSecondary(nodes);
        }

        private static void HideSecondary(Nodes nodes)
        {
            if (nodes.SecondaryImage != null && nodes.SecondaryImage.image != null)
            {
                nodes.SecondaryImage.image.enabled = false;
            }
        }
        #endregion

        private sealed class Nodes
        {
            public TreeNodeRender Image;
            public TreeNodeRender SecondaryImage;
            public bool HasDual;
        }
    }
}
