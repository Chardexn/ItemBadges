using System;
using System.Collections.Generic;

namespace ItemBadges
{
    /// <summary>
    /// 真实纯度：葡萄要放大镜、水要检测仪、化学品要成分光谱仪。
    /// 单遍图遍历并去重，集齐三类工具即提前短路；支持判断单个物品/容器是否可能影响工具状态。
    /// </summary>
    internal static class ToolAccess
    {
        private static bool cacheValid;
        private static bool hasMagnifier;
        private static bool hasWaterTester;
        private static bool hasChemScanner;

        // 复用遍历容器减少 GC；重入时自动回退到局部集合。
        private static bool scratchBusy;
        private static readonly Queue<GraphNodeStorage> ScratchQueue = new Queue<GraphNodeStorage>(128);
        private static readonly HashSet<GraphNodeStorage> ScratchVisited = new HashSet<GraphNodeStorage>();

        #region MARK: 查询
        public static bool HasMagnifier()
        {
            Ensure();
            return hasMagnifier;
        }

        public static bool HasWaterTester()
        {
            Ensure();
            return hasWaterTester || hasChemScanner;
        }

        public static bool HasChemScanner()
        {
            Ensure();
            return hasChemScanner;
        }

        public static bool IsTool(GameItem item)
        {
            return item != null && IsTool(item.identifier, item);
        }

        public static bool IsTool(string identifier)
        {
            return identifier == "magnifier"
                || identifier == "aquascan"
                || identifier == "water_test_strip"
                || identifier == "chem_scanner";
        }

        /// <summary>
        /// 物品本身是检测工具，或其嵌套容器内包含至少一件可用检测工具时返回 true。
        /// </summary>
        public static bool MayAffectTools(GameItem item)
        {
            if (item == null)
            {
                return false;
            }

            if (IsTool(item))
            {
                return true;
            }

            if (item.contentWindow == null)
            {
                return false;
            }

            return ContainsTool(item.contentWindow);
        }

        public static void Invalidate()
        {
            cacheValid = false;
        }

        public static void Scan()
        {
            cacheValid = false;
            Ensure();
        }

        /// <summary>
        /// 重新扫描工具并报告能力是否有变化；此前未初始化过时视为有变化。
        /// </summary>
        public static bool RescanAndDetectChange()
        {
            bool hadCache = cacheValid;
            bool prevMag = hasMagnifier;
            bool prevWater = hasWaterTester || hasChemScanner;
            bool prevChem = hasChemScanner;

            cacheValid = false;
            Ensure();

            if (!hadCache)
            {
                return true;
            }

            bool curWater = hasWaterTester || hasChemScanner;
            return prevMag != hasMagnifier || prevWater != curWater || prevChem != hasChemScanner;
        }

        public static void ForEachItem(Action<GameItem> visit)
        {
            if (visit == null)
            {
                return;
            }

            try
            {
                VisitAll(delegate(GameItem item)
                {
                    visit(item);
                    return true;
                });
            }
            catch (Exception ex)
            {
                ModEntry.Instance?.Log.Warning("ToolAccess.ForEachItem failed: " + ex.Message);
            }
        }

        public static string Dump()
        {
            Invalidate();
            Ensure();
            return "magnifier=" + hasMagnifier
                + " water=" + (hasWaterTester || hasChemScanner)
                + " chem=" + hasChemScanner
                + " toolboxes=" + CountToolboxes();
        }
        #endregion

        #region MARK: 扫描
        private static void Ensure()
        {
            if (cacheValid)
            {
                return;
            }

            bool magnifier = false;
            bool water = false;
            bool chem = false;
            try
            {
                VisitAll(delegate(GameItem item)
                {
                    if (!magnifier && MatchesMagnifier(item))
                    {
                        magnifier = true;
                    }

                    if (!water && (Matches(item, "aquascan", true) || Matches(item, "water_test_strip", false)))
                    {
                        water = true;
                    }

                    if (!chem && Matches(item, "chem_scanner", true))
                    {
                        chem = true;
                    }

                    // 放大镜与成分光谱仪均已确认（光谱仪兼测水）即可提前终止整次遍历。
                    return !(magnifier && chem);
                });
            }
            catch (Exception ex)
            {
                ModEntry.Instance?.Log.Warning("ToolAccess scan failed: " + ex.Message);
                return;
            }

            hasMagnifier = magnifier;
            hasWaterTester = water;
            hasChemScanner = chem;
            cacheValid = true;
        }

        private static bool ContainsTool(GraphNodeStorage root)
        {
            if (root == null)
            {
                return false;
            }

            bool found = false;
            try
            {
                TraverseRoots(
                    new GraphNodeStorage[] { root },
                    delegate(GameItem item)
                    {
                        if (MatchesMagnifier(item)
                            || Matches(item, "aquascan", true)
                            || Matches(item, "water_test_strip", false)
                            || Matches(item, "chem_scanner", true))
                        {
                            found = true;
                            return false;
                        }

                        return true;
                    });
            }
            catch (Exception)
            {
                // 容器遍历异常时保守视为可能含工具，交由帧末全量扫描兜底。
                return true;
            }

            return found;
        }

        private static void VisitAll(Func<GameItem, bool> visit)
        {
            Queue<GraphNodeStorage> queue;
            HashSet<GraphNodeStorage> visited;
            bool borrowed = AcquireScratch(out queue, out visited);
            try
            {
                // 优先检查手持装备与主物品栏，工具齐全时可极速短路。
                ItemSelectHandler handler = ItemSelectHandler.current;
                GameItem equipped = handler != null ? handler.GetEquippedItem() : null;
                EnqueueNode(equipped, queue, visited);

                EmporiumEntry shop = EmporiumEntry.Instance;
                if (shop != null)
                {
                    EnqueueNode(shop.invElement, queue, visited);
                    EnqueueNode(shop.invWindow, queue, visited);
                    EnqueueNode(shop.backInvinvElement, queue, visited);
                    EnqueueNode(shop.backInvWindow, queue, visited);
                    EnqueueNode(shop.backInvinvElementCounter, queue, visited);
                    EnqueueNode(shop.frontInvinvElement, queue, visited);
                    EnqueueNode(shop.frontInvWindow, queue, visited);
                    EnqueueNode(shop.docInvElement, queue, visited);
                    EnqueueNode(shop.docInvWindow, queue, visited);
                    EnqueueNode(shop.showcaseElement, queue, visited);
                    EnqueueNode(shop.showcaseWindow, queue, visited);
                    EnqueueNode(shop.hiddenElement, queue, visited);
                    EnqueueNode(shop.hiddenWindow, queue, visited);
                    EnqueueNode(shop.afterhourWindow, queue, visited);
                    EnqueueNode(shop.trashInvElement, queue, visited);
                    EnqueueNode(shop.trashInvWindow, queue, visited);
                    EnqueueNode(shop.vendingFountainElement, queue, visited);
                    EnqueueNode(shop.vendingFountainWindow, queue, visited);
                    EnqueueNode(shop.vendingMachineElement, queue, visited);
                    EnqueueNode(shop.vendingMachineWindow, queue, visited);
                }

                WindowsHandler windows = WindowsHandler.current;
                if (windows != null && windows.visibleWindows != null)
                {
                    List<PixelWindow> visible = windows.visibleWindows;
                    for (int i = 0; i < visible.Count; i++)
                    {
                        EnqueueNode(visible[i], queue, visited);
                    }
                }

                DrainQueue(queue, visited, visit);
            }
            finally
            {
                ReleaseScratch(borrowed, queue, visited);
            }
        }

        private static void TraverseRoots(GraphNodeStorage[] roots, Func<GameItem, bool> visit)
        {
            Queue<GraphNodeStorage> queue;
            HashSet<GraphNodeStorage> visited;
            bool borrowed = AcquireScratch(out queue, out visited);
            try
            {
                for (int i = 0; i < roots.Length; i++)
                {
                    EnqueueNode(roots[i], queue, visited);
                }

                DrainQueue(queue, visited, visit);
            }
            finally
            {
                ReleaseScratch(borrowed, queue, visited);
            }
        }

        private static void DrainQueue(
            Queue<GraphNodeStorage> queue,
            HashSet<GraphNodeStorage> visited,
            Func<GameItem, bool> visit)
        {
            while (queue.Count > 0)
            {
                GraphNodeStorage node = queue.Dequeue();
                if (node is GameItem item)
                {
                    if (!visit(item))
                    {
                        return;
                    }

                    // 直接展开内容窗与检视窗，避免访问 item.children 产生临时 List 分配。
                    EnqueueNode(item.contentWindow, queue, visited);
                    EnqueueNode(item.examineWindow, queue, visited);
                    continue;
                }

                if (node is GameSlotInventory slot && !slot.stealUI)
                {
                    EnqueueNode(slot.childItem, queue, visited);
                    continue;
                }

                List<GraphNodeStorage> children;
                try
                {
                    children = node.children;
                }
                catch (Exception)
                {
                    continue;
                }

                if (children == null)
                {
                    continue;
                }

                for (int i = 0; i < children.Count; i++)
                {
                    EnqueueNode(children[i], queue, visited);
                }
            }
        }

        private static void EnqueueNode(
            GraphNodeStorage node,
            Queue<GraphNodeStorage> queue,
            HashSet<GraphNodeStorage> visited)
        {
            if (node != null && visited.Add(node))
            {
                queue.Enqueue(node);
            }
        }

        private static bool AcquireScratch(out Queue<GraphNodeStorage> queue, out HashSet<GraphNodeStorage> visited)
        {
            if (!scratchBusy)
            {
                scratchBusy = true;
                queue = ScratchQueue;
                visited = ScratchVisited;
                return true;
            }

            queue = new Queue<GraphNodeStorage>(32);
            visited = new HashSet<GraphNodeStorage>();
            return false;
        }

        private static void ReleaseScratch(
            bool borrowed,
            Queue<GraphNodeStorage> queue,
            HashSet<GraphNodeStorage> visited)
        {
            queue.Clear();
            visited.Clear();
            if (borrowed)
            {
                scratchBusy = false;
            }
        }

        private static bool IsToolbox(GameItem item)
        {
            if (item == null)
            {
                return false;
            }

            return item.identifier == "toolbox" || item.IsTag(ToolboxHelper.TOOLBOX_TAG);
        }

        private static bool MatchesMagnifier(GameItem item)
        {
            if (item == null)
            {
                return false;
            }

            return item.identifier == "magnifier" || item.IsTag(ToolDirectory.MAGNIFYING_GLASS);
        }

        private static bool Matches(GameItem item, string id, bool spentOk)
        {
            if (item == null || item.identifier != id)
            {
                return false;
            }

            return spentOk || !item.IsTag("IS_SPENT");
        }

        private static bool IsTool(string identifier, GameItem item)
        {
            return IsTool(identifier) || MatchesMagnifier(item);
        }

        private static int CountToolboxes()
        {
            int count = 0;
            VisitAll(delegate(GameItem item)
            {
                if (IsToolbox(item))
                {
                    count++;
                }

                return true;
            });
            return count;
        }
        #endregion
    }
}
