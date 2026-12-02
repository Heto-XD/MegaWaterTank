// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.

using System;
using System.Collections.Generic;
using UnityEngine;

namespace MegaTank
{
    /// <summary>电话商城的三件商品。</summary>
    internal enum ShopItem
    {
        Tank,
        Cell,
        Expand,
    }

    /// <summary>
    /// 扣费失败口径（供 <see cref="Services.Buy"/> 选拒绝文案）：
    /// 不能再把“退款失败”误报成“今天已经买过”，也不能在未扣款时谎称余额不足以外的结论。
    /// </summary>
    internal enum PayFailure
    {
        /// <summary>扣费成功。</summary>
        None,
        /// <summary>钱没动（余额不足 / 存档不可用 / 拆分失败），按余额类拒绝文案处理。</summary>
        NoCharge,
        /// <summary>扣过钱、中途异常后已按原拆分退回（交易未成交，钱已回）。</summary>
        Refunded,
        /// <summary>扣过钱但退款失败；必须提示故障并置保护位，不能谎称已退。</summary>
        RefundFailed,
    }

    /// <summary>
    /// 电话商城（0.16.0 起完全自持）。
    ///
    /// ★ 为什么搬出「王尔德人脉」窗口（0.15.x 的做法）：
    ///   0.15.x 用 `ModHelper.AddNetworkUpgrade(..., tab:"Water")` 把三件商品塞进原版
    ///   `WildNetworkUI`。那个窗口同时承载原版「基础」和「高科技（tab="Advanced"）」两页，
    ///   玩家反馈变成"mod 抢了原版高科技升级界面"。三条结构性冲突：
    ///     · 页签是**全局静态命名空间**（`NetworkUpgrade.tab` + `tabLabels`），
    ///       `SetNetworkTabLabel` 没有官方撤销口，停用 mod 后标签仍占着；
    ///     · 窗口是单例 id `wilds_network`，`WildNetworkUI.Open()` 里 `if (IsOpen) return RefreshAll()`
    ///       会早退 —— 电话 UI 还压着时窗口就已 Show()，之后原版入口再打开只会刷新一个看不见的窗；
    ///     · `tab` 字段是 `[ES3NonSerializable]`、`subtitle` 却进存档，读档后口径不一致。
    ///   现在改成**只在自家电话对话里下单**：不注册升级、不加页签、不开原版窗口，
    ///   对原版界面零占用（根 `AGENTS.md` 硬规则 25 的"Add* 必配 Remove*"也一并满足）。
    ///
    /// ★ 存档兼容：老档里 `PlayerStore.networkUpgrade` 可能还留着 `megatank.tank/cell/expand` 三条
    ///   记录（`RemoveNetworkUpgrades` 只摘静态定义，不动存档）。这些记录没有定义就永远不会被画出来，
    ///   属于惰性数据，**不主动删存档**（删了才是动玩家存档）。<see cref="PurgeLegacy"/> 只清静态表。
    ///
    /// ★ 扣费口径与原版 `WildNetworkUI.OnUseClicked` 一致：先扣人情（wildFavor），不足再扣现金，
    ///   并记账给 `RunStats.OnWildUpgradeBought` —— 玩家的人情余额不会被 mod 躲过去。
    ///   价格乘数（难度/声望）不再经过 `NetworkUpgrade.GetCost`，这里就是最终价。
    /// </summary>
    internal static class Services
    {
        // ── 定价（唯一出处，改价只动这里）──
        // 依据：原版 `WaterTankHelper` 扩容先例 ≈ 5 元/L（材料价）；本 mod 单档 +100 L 覆盖全部容器。
        internal const int TankCost = 500;
        internal const int CellCost = 250;
        internal const int ExpandCost = 150;

        /// <summary>0.15.x 用过的页签名，0.16.0 起退役；仅用于清掉遗留标签。</summary>
        private const string LegacyTab = "Water";

        // ── 冷却（ModData，随存档走）──
        // 语义与 `NetworkUpgrade.OnDayStart` 对齐：买完置 1，起床（新的一天）减到 0。
        private const string CdTankKey = "svc_cd_tank";
        private const string CdCellKey = "svc_cd_cell";
        private const int CooldownDays = 1;

        /// <summary>
        /// 进档 / 新开局就绪：清 0.15.x 的遗留注册，并把存档里的冷却脏值夹回来。
        /// 幂等 —— 每次进档都跑，代价只是两次字典查询。
        /// </summary>
        internal static void BootReady()
        {
            PurgeLegacy();
            ClampCd(CdTankKey);
            ClampCd(CdCellKey);
        }

        /// <summary>停用 / 退出时撤销：把 0.15.x 的静态注册和页签标签摘干净。</summary>
        internal static void Unregister()
        {
            PurgeLegacy();
        }

        private static void PurgeLegacy()
        {
            try
            {
                int n = ModHelper.RemoveNetworkUpgrades(Ids.ModId);
                if (n > 0) Log.Info("已摘除 0.15.x 的人脉升级注册（" + n + " 条），商品改走电话对话");
            }
            catch (Exception e)
            {
                Log.Once("svc-purge-upg", "摘除旧人脉升级注册失败：" + e.Message);
            }

            try
            {
                // `tabLabels` 是静态表，没有公开 Remove；传 null 即摘除（NetworkUpgrade.RegisterTabLabel）。
                // 不清的话，同一进程内重开 mod 会把旧 lambda 一直挂在静态表上。
                NetworkUpgrade.RegisterTabLabel(LegacyTab, null);
            }
            catch (Exception e)
            {
                Log.Once("svc-purge-tab", "清除旧页签标签失败：" + e.Message);
            }
        }

        // ───────────────────────── 冷却 ─────────────────────────

        /// <summary>起床（新的一天）时递减冷却。由 <c>ModHook.OnWakingUpLate</c> 触发。</summary>
        internal static void OnWakingUp()
        {
            DecCd(CdTankKey);
            DecCd(CdCellKey);
        }

        private static int GetCd(string key)
        {
            try
            {
                int v = ModHelper.GetModDataInt(Ids.ModId, key, 0);
                return v < 0 ? 0 : v;
            }
            catch (Exception e)
            {
                // EXC: boundary owner=核桃 expires=2027-06-01 — 冷却读取失败按可购买处理，不能挡住电话 UI
                Log.Once("svc-cd-read-" + key, "读冷却失败（按可购买处理）：" + e.Message);
                return 0;
            }
        }

        private static void SetCd(string key, int days)
        {
            try
            {
                ModHelper.SetModDataInt(Ids.ModId, key, days);
            }
            catch (Exception e)
            {
                // EXC: best-effort owner=核桃 expires=2027-06-01 — 写冷却失败不影响成交，下次进档会自愈
                Log.Once("svc-cd-write-" + key, "写冷却失败（下次进档会自愈）：" + e.Message);
            }
        }

        private static void DecCd(string key)
        {
            int v = GetCd(key);
            if (v > 0) SetCd(key, v - 1);
        }

        private static void ClampCd(string key)
        {
            int v = GetCd(key);
            if (v > CooldownDays) SetCd(key, CooldownDays);
        }

        // ───────────────────────── 状态查询 ─────────────────────────

        /// <summary>钱包口径 = 现金 + 人情（与 `WildNetworkUI` 的可用额度一致）。</summary>
        private static int Funds()
        {
            try
            {
                var ps = PlayerStore.Instance;
                if (ps == null) return 0;
                return ps.playerCash + ps.wildFavor;
            }
            catch (Exception e)
            {
                // EXC: boundary owner=核桃 expires=2027-06-01 — 读余额失败按 0 处理，电话选项只会显示余额不足
                Log.Once("svc-funds", "读余额失败（按 0 处理）：" + e.Message);
                return 0;
            }
        }

        private static int CostOf(ShopItem item)
        {
            switch (item)
            {
                case ShopItem.Tank: return TankCost;
                case ShopItem.Cell: return CellCost;
                default: return ExpandCost;
            }
        }

        /// <summary>能不能买（供对话选项的 `choiceEnabled` 用，每次显示都会重新求值）。</summary>
        internal static bool CanBuy(ShopItem item)
        {
            if (item == ShopItem.Tank && GetCd(CdTankKey) > 0) return false;
            if (item == ShopItem.Cell && GetCd(CdCellKey) > 0) return false;
            if (item == ShopItem.Expand && !Capacity.CanUpgrade) return false;
            return Funds() >= CostOf(item);
        }

        // ───────────────────────── 菜单文案 ─────────────────────────

        /// <summary>
        /// 三个商品选项的按钮文字。
        /// ★ 电话对话里**按钮文字 = 选项指向的那句对话的正文**（`DialoguePhoneUIManager.DisplayChoice`
        ///   读的是 `choices[i].Item2.plainText`），所以文案必须在 PhoneCard 建图时写进那些节点，
        ///   而且买完要刷新一次，否则玩家会看到上一轮的状态。
        /// </summary>
        internal static string Label(ShopItem item)
        {
            switch (item)
            {
                case ShopItem.Tank:
                    return Text.T("megatank.shop.tank",
                        "巨型水箱 · {0}：主池 + 1 个内胆",
                        "Mega Water Tank - {0}: tank + 1 cell", TankCost) + Suffix(item);

                case ShopItem.Cell:
                    return Text.T("megatank.shop.cell",
                        "追加内胆 · {0}：1 个内胆",
                        "Extra cell - {0}: 1 cell", CellCost) + Suffix(item);

                default:
                    if (!Capacity.CanUpgrade)
                    {
                        return Text.T("megatank.shop.expand.maxed",
                            "扩容 · 已到上限 {0} L",
                            "Expand - already at {0} L", Ids.CapacityMl / 1000);
                    }
                    return Text.T("megatank.shop.expand",
                        "扩容 · {0}：全部容器 {1} → {2} L",
                        "Expand - {0}: every container {1} -> {2} L",
                        ExpandCost, Capacity.CurrentMl / 1000, (Capacity.CurrentMl + Ids.ExpandStepMl) / 1000)
                        + Suffix(item);
            }
        }

        /// <summary>后缀：当天已购 / 钱不够。</summary>
        private static string Suffix(ShopItem item)
        {
            bool cooling = (item == ShopItem.Tank && GetCd(CdTankKey) > 0)
                           || (item == ShopItem.Cell && GetCd(CdCellKey) > 0);
            if (cooling)
            {
                return Text.T("megatank.shop.suffix.cooldown", "（今天已经买过）", " (already bought today)");
            }
            if (Funds() < CostOf(item))
            {
                return Text.T("megatank.shop.suffix.nomoney", "（余额不足）", " (not enough funds)");
            }
            return "";
        }

        // ───────────────────────── 购买 ─────────────────────────

        /// <summary>
        /// 下单。**先校验再扣费，扣费后按整单交付**：
        ///   · 任何一件没落进后仓 ⇒ 已交付的件回滚销毁，已扣的钱按原拆分退回；
        ///   · 全部交付成功后才写冷却；
        ///   · 不允许“扣了钱但物品留在无父状态”或“catch 说没扣其实扣了”。
        /// 返回给玩家看的结果文案（成交 / 拒绝原因），由 PhoneCard 显示在下一句对话里。
        /// </summary>
        internal static string Buy(ShopItem item)
        {
            var granted = new List<GameItem>(2);
            Payment payment = default;
            bool paid = false;

            try
            {
                // 1) 状态闸（选项已置灰时点不动，这里是防竞态 / 防旧文案的第二道）
                if (item == ShopItem.Tank && GetCd(CdTankKey) > 0) return CooldownText();
                if (item == ShopItem.Cell && GetCd(CdCellKey) > 0) return CooldownText();
                if (item == ShopItem.Expand && !Capacity.CanUpgrade)
                {
                    return Text.T("megatank.shop.refuse.maxed",
                        "已经扩到上限 {0} L 了，没得再扩。",
                        "Already at the {0} L ceiling.", Ids.CapacityMl / 1000);
                }

                int cost = CostOf(item);
                if (Funds() < cost)
                {
                    return Text.T("megatank.shop.refuse.money",
                        "这单要 {0}，现金加人情不够。",
                        "That costs {0}; cash plus favours does not cover it.", cost);
                }

                // 2) 扣费（人情优先，与原版一致）
                //    失败要分三种口径：没扣钱 / 扣过钱已退回 / 扣过钱但退款失败，
                //    不能再用“今天已经买过”一刀切，也不能在退款失败时谎称已退。
                PayFailure payFailure;
                if (!TryPay(cost, out payment, out payFailure))
                {
                    if (payFailure == PayFailure.RefundFailed)
                    {
                        Fault.Mark(Fault.Protection);
                        Log.Once("svc-pay-refund-fail", "扣费后退款失败，交易未成交（详见 svc-pay / svc-refund 日志）");
                        return Text.T("megatank.shop.refuse.error.refund",
                            "这单出岔子了，没有成交；退款没成功，请把日志报给作者。",
                            "Something broke; the order did not complete and the refund failed. Please report this log line.");
                    }
                    if (payFailure == PayFailure.Refunded)
                    {
                        // 扣过钱、中途异常但已按原拆分退回：走“异常已退款”口径，不谎称余额不足。
                        return Text.T("megatank.shop.refuse.error",
                            "这单出岔子了，没有成交；若已扣费，钱已经退给你了。把这条日志报给作者。",
                            "Something broke; the order did not complete. Any charge was refunded. Please report this log line.");
                    }
                    // 未扣钱：按余额类拒绝文案处理。
                    return Text.T("megatank.shop.refuse.money",
                        "这单要 {0}，现金加人情不够。",
                        "That costs {0}; cash plus favours does not cover it.", cost);
                }
                paid = true;

                // 3) 发货：整单要么全成，要么回滚
                switch (item)
                {
                    case ShopItem.Tank:
                    {
                        GameItem tank = Grant(Ids.Tank);
                        if (tank == null)
                        {
                            paid = false;   // DeliveryFailed 负责退款，避免 catch 二次退款
                            return DeliveryFailed(granted, payment);
                        }
                        granted.Add(tank);

                        GameItem cell = Grant(Ids.Cell);      // 首购：主池 + 1 个内胆
                        if (cell == null)
                        {
                            paid = false;
                            return DeliveryFailed(granted, payment);
                        }
                        granted.Add(cell);

                        // 两件都落进后仓即成交：先落成交标志，后续冷却/音效/日志/文案
                        // 失败都不回滚物品、不清冷却、不触发退款。
                        granted.Clear();   // 已成交，catch 不再回滚
                        paid = false;      // 已成交，catch 不再退款

                        SafeSetCd(CdTankKey, CooldownDays);
                        SafePlayRegister();
                        SafeLog("svc-buy-tank", "电话下单：水箱（-" + cost + "），余额 " + Funds());

                        string success;
                        try
                        {
                            success = Text.T("megatank.shop.bought.tank",
                                "成交。水箱和 1 个内胆已经放到后仓，余额 {0}。",
                                "Deal. The tank and 1 cell are in the back room. Balance {0}.", Funds());
                        }
                        catch (Exception e)
                        {
                            // EXC: best-effort owner=核桃 expires=2027-06-01 — 成交文案失败不能退回“已退款”分支，走兜底成交文案
                            Log.Once("svc-text-tank", "水箱成交文案失败（用兜底文案）：" + e.Message);
                            success = PlainDealText();
                        }
                        return success;
                    }

                    case ShopItem.Cell:
                    {
                        GameItem cell = Grant(Ids.Cell);
                        if (cell == null)
                        {
                            paid = false;
                            return DeliveryFailed(granted, payment);
                        }
                        granted.Add(cell);

                        // 落进后仓即成交：先落成交标志，后续冷却/音效/日志/文案失败都不回滚、不清冷却。
                        granted.Clear();
                        paid = false;

                        SafeSetCd(CdCellKey, CooldownDays);
                        SafePlayRegister();
                        SafeLog("svc-buy-cell", "电话下单：内胆（-" + cost + "），余额 " + Funds());

                        string success;
                        try
                        {
                            success = Text.T("megatank.shop.bought.cell",
                                "成交。1 个内胆已经放到后仓，余额 {0}。",
                                "Deal. 1 cell is in the back room. Balance {0}.", Funds());
                        }
                        catch (Exception e)
                        {
                            // EXC: best-effort owner=核桃 expires=2027-06-01 — 成交文案失败不能退回“已退款”分支，走兜底成交文案
                            Log.Once("svc-text-cell", "内胆成交文案失败（用兜底文案）：" + e.Message);
                            success = PlainDealText();
                        }
                        return success;
                    }

                    default:
                    {
                        bool committed;
                        int lv = Capacity.Upgrade(out committed);
                        if (lv < 0 || !committed)
                        {
                            // 写档失败：按原拆分退款，避免玩家白花钱
                            paid = false;
                            bool refunded = Refund(payment);
                            Log.Once("svc-expand-fail", "扩容写档失败，按原拆分退款" + (refunded ? "成功 " : "失败 ") + cost);
                            if (!refunded)
                            {
                                return Text.T("megatank.shop.refuse.fail.refund",
                                    "扩容没写进存档，退款也没成功，请把日志报给作者。",
                                    "The expansion did not reach the save and the refund failed. Please report this log line.");
                            }
                            return Text.T("megatank.shop.refuse.fail",
                                "扩容没写进存档，钱已经退给你了。",
                                "The expansion did not reach the save; your money was refunded.");
                        }

                        // 等级已经写档：从这一刻起交易算成交，后面的音效/日志/文案失败都不退款。
                        paid = false;
                        SafePlayRegister();
                        SafeLog("svc-expand-log", "电话下单：扩容 Lv." + lv + "（-" + cost + "），余额 " + Funds());

                        string success;
                        try
                        {
                            success = Text.T("megatank.shop.bought.expand",
                                "成交。全部容器现在是 {0} L，余额 {1}。",
                                "Deal. Every container is now {0} L. Balance {1}.",
                                Ids.CapacityAt(lv) / 1000, Funds());
                        }
                        catch (Exception e)
                        {
                            // EXC: best-effort owner=核桃 expires=2027-06-01 — 扩容已写档，文案失败不能退回“已退款”分支，走兜底成交文案
                            Log.Once("svc-text-expand", "扩容成交文案失败（用兜底文案）：" + e.Message);
                            success = ExpandDealFallbackText();
                        }
                        return success;
                    }
                }
            }
            catch (Exception e)
            {
                // EXC: recovery owner=核桃 expires=2027-06-01 — 交易失败必须回滚已交付物品，并按原拆分退款
                Rollback(granted);
                bool refunded = !paid;   // 未扣费 = 没有退款失败；扣费后才看 Refund 的返回值
                if (paid)
                {
                    refunded = Refund(payment);
                    paid = false;
                }
                Fault.Mark(Fault.Protection);
                Log.Once("svc-buy", "下单异常（已回滚；退款" + (refunded ? "成功" : "未成功") + "）：" + e.Message);
                if (!refunded)
                {
                    return Text.T("megatank.shop.refuse.error.refund",
                        "这单出岔子了，没有成交；退款没成功，请把日志报给作者。",
                        "Something broke; the order did not complete and the refund failed. Please report this log line.");
                }
                return Text.T("megatank.shop.refuse.error",
                    "这单出岔子了，没有成交；若已扣费，钱已经退给你了。把这条日志报给作者。",
                    "Something broke; the order did not complete. Any charge was refunded. Please report this log line.");
            }
        }

        private static string CooldownText()
        {
            return Text.T("megatank.shop.refuse.cooldown",
                "这个今天已经买过了，明天再来。",
                "You already bought that today. Come back tomorrow.");
        }

        /// <summary>扣费：先人情后现金。返回 false 时 <paramref name="failure"/> 区分失败口径（见 <see cref="PayFailure"/>）。</summary>
        private static bool TryPay(int cost, out Payment payment, out PayFailure failure)
        {
            payment = default;
            failure = PayFailure.None;

            try
            {
                var ps = PlayerStore.Instance;
                if (ps == null)
                {
                    failure = PayFailure.NoCharge;
                    return false;
                }
                if (!PaymentMath.TrySplit(ps.wildFavor, ps.playerCash, cost, out payment))
                {
                    failure = PayFailure.NoCharge;
                    return false;
                }

                ps.wildFavor -= payment.Favor;
                ps.playerCash -= payment.Cash;

                try
                {
                    RunStats.OnWildUpgradeBought(payment.Cash);
                }
                catch (Exception e)
                {
                    // EXC: best-effort owner=核桃 expires=2027-06-01 — 统计失败不能回滚已完成的扣费
                    Log.Once("svc-stats", "购买记账失败（不影响交易）：" + e.Message);
                }
                return true;
            }
            catch (Exception e)
            {
                // EXC: recovery owner=核桃 expires=2027-06-01 — 扣费半途异常时按已记录的拆分退回
                if (payment.Total > 0)
                {
                    bool refunded = Refund(payment);
                    payment = default;
                    failure = refunded ? PayFailure.Refunded : PayFailure.RefundFailed;
                }
                else
                {
                    failure = PayFailure.NoCharge;
                }
                Log.Once("svc-pay", "扣费失败（" + (failure == PayFailure.RefundFailed ? "退款失败" : "已退回/未扣款") + "）：" + e.Message);
                return false;
            }
        }

        /// <summary>
        /// 退款：按 <see cref="Payment"/> 的原始拆分恢复，不能把人情扣掉的部分一律退成现金。
        /// 返回 true = 钱已按原拆分退成功；false = 退款失败（调用方不能告诉玩家“钱已经退了”）。
        /// 退款失败只记日志，不把异常抛回电话 UI，但必须置 <see cref="Fault.Protection"/>。
        /// </summary>
        private static bool Refund(Payment payment)
        {
            if (payment.Total <= 0) return true;

            try
            {
                var ps = PlayerStore.Instance;
                if (ps == null)
                {
                    Fault.Mark(Fault.Protection);
                    Log.Once("svc-refund-instance", "退款失败：PlayerStore 不可用，无法按原拆分退回");
                    return false;
                }
                ps.wildFavor += payment.Favor;
                ps.playerCash += payment.Cash;
                return true;
            }
            catch (Exception e)
            {
                // EXC: recovery owner=核桃 expires=2027-06-01 — 退款失败必须向调用方返回失败，不能谎称已退
                Fault.Mark(Fault.Protection);
                Log.Once("svc-refund", "退款失败（原拆分 人情 " + payment.Favor + " / 现金 " + payment.Cash + "）：" + e.Message);
                return false;
            }
        }

        private static void PlayRegister()
        {
            try
            {
                if (EmporiumAudioPlayer.Instance != null) EmporiumAudioPlayer.Instance.PlayRegister();
            }
            catch (Exception e)
            {
                // EXC: best-effort owner=核桃 expires=2027-06-01 — 音效失败不影响交易结果
                Log.Once("svc-sound", "播放收银音效失败：" + e.Message);
            }
        }

        // ── 成交后的副作用包装：冷却 / 音效 / 日志各自独立兜底，
        //    任何一项失败都不回滚已交付物品、不清冷却、不触发退款，异常不外抛到交易层。

        private static void SafeSetCd(string key, int days)
        {
            try
            {
                SetCd(key, days);
            }
            catch (Exception e)
            {
                // EXC: best-effort owner=核桃 expires=2027-06-01 — 成交后写冷却失败不回滚交易，下次进档可自愈
                Log.Once("svc-cd-after-sale-" + key, "成交后写冷却失败：" + e.Message);
            }
        }

        private static void SafePlayRegister()
        {
            try
            {
                PlayRegister();
            }
            catch (Exception e)
            {
                // EXC: best-effort owner=核桃 expires=2027-06-01 — 成交后音效失败不回滚交易
                Log.Once("svc-sound-after-sale", "成交后播放收银音效失败：" + e.Message);
            }
        }

        private static void SafeLog(string key, string msg)
        {
            try
            {
                Log.Info(msg);
            }
            catch (Exception e)
            {
                // EXC: best-effort owner=核桃 expires=2027-06-01 — 成交后日志失败不回滚交易
                Log.Once(key, "成交日志失败：" + e.Message);
            }
        }

        /// <summary>成交文案兜底：主文案构造失败时使用，绝不写成“没成交 / 已退款”。</summary>
        private static string PlainDealText()
        {
            try
            {
                return Text.T("megatank.shop.bought.plain",
                    "成交。余额 {0}。",
                    "Deal. Balance {0}.", Funds());
            }
            catch (Exception e)
            {
                // EXC: best-effort owner=核桃 expires=2027-06-01 — 兜底文案再失败也不能抛出到交易层
                Log.Once("svc-text-plain", "兜底成交文案失败：" + e.Message);
                return "Deal. Balance " + Funds() + ".";
            }
        }

        /// <summary>扩容成交文案兜底：扩容已写档生效，主文案失败时使用，不谎称退款。</summary>
        private static string ExpandDealFallbackText()
        {
            try
            {
                return Text.T("megatank.shop.bought.expand.fallback",
                    "成交。扩容已经生效，余额 {0}。",
                    "Deal. The expansion is now active. Balance {0}.", Funds());
            }
            catch (Exception e)
            {
                // EXC: best-effort owner=核桃 expires=2027-06-01 — 兜底文案再失败也不能抛出到交易层
                Log.Once("svc-text-expand-fb", "扩容兜底成交文案失败：" + e.Message);
                return "Deal. The expansion is now active. Balance " + Funds() + ".";
            }
        }

        /// <summary>
        /// 生成一件商品并放进后仓。成功返回已落位的 <see cref="GameItem"/>；
        /// 失败（spawn 失败 / 后仓不可用 / 落位失败 / 异常）返回 null，且不留无父幽灵物品。
        /// </summary>
        private static GameItem Grant(string itemId)
        {
            GameItem item = null;
            try
            {
                item = ModHelper.SpawnItem(itemId);
                if (item == null)
                {
                    Log.Once("grant-spawn-" + itemId, "生成 " + itemId + " 失败（本次交易将回滚）");
                    return null;
                }

                var back = EmporiumEntry.Instance?.backInvinvElement;
                if (back == null)
                {
                    Log.Once("grant-back-" + itemId, "后仓不可用，无法交付 " + itemId + "（本次交易将回滚）");
                    item.Destroy();
                    return null;
                }

                // ★ 不能用 GraphUtils.TryAcceptAllOrDestroy：它走 TryFindOneValidInventorySlot，
                //   第一轮就会把同 id 的新件并进后仓已有的堆（2×3 水箱叠成 ×2），
                //   既不保证"新件独立落位"，失败时 Destroy 也拆不回已并进去的数量。
                //   这里自己扫空格，用 TryInventorySlot 验证空位/形状/状态，再在 TryPlaceDistinct 内提交。
                //   HR-4 exception: ItemStacking 的 AutoStackOnPlace 会改道 TryAcceptOnce；
                //   详见 docs\standards\exceptions.md 的 HR4-EX-001。
                if (!TryPlaceDistinct(back, item))
                {
                    Log.Once("grant-place-" + itemId, "后仓没有可用落位，物品已销毁（本次交易将回滚）");
                    item.Destroy();
                    return null;
                }

                return item;
            }
            catch (Exception e)
            {
                // EXC: recovery owner=核桃 expires=2027-06-01 — 发货异常必须销毁本件，调用方再回滚整单
                if (item != null)
                {
                    try
                    {
                        item.Destroy();
                    }
                    catch (Exception de)
                    {
                        // EXC: best-effort owner=核桃 expires=2027-06-01 — 销毁失败也不能让异常穿回交易层
                        Log.Once("grant-destroy-" + itemId, "发货异常后销毁失败（可能残留无父物品）：" + de.Message);
                    }
                }
                Log.Once("grant-exception-" + itemId, "发货异常（本次交易将回滚）：" + e.Message);
                return null;
            }
        }

        /// <summary>
        /// 在后仓的空格里精确落一件，**禁止和已有同 id 物品并堆**。
        ///
        /// ★ 为什么不用 <c>TryAcceptAllOrDestroy</c> / <c>TryFindOneValidInventorySlot</c>：
        ///   它们先尝试 <c>MayStack</c>，会把新水箱并进后仓已有的水箱堆（实测变成 ×2）；
        ///   随后 <c>DestroyIfUnplaced</c> 只销毁新件，不会拆回已经加进旧堆的数量，等于白送。
        ///
        /// ★ 为什么也不用 <c>SlotMarker.TryAcceptOnce</c>：
        ///   ItemStacking 会给 <c>TryAcceptOnce</c> 挂 Prefix（AutoStackOnPlace，默认关但玩家可开）；
        ///   它会把"工厂/快移"路径的空位候选改写成同名堆。我们已经在空位上算好了
        ///   <c>TryInventorySlot</c> 的合法 marker，就用 <c>AcceptUnchecked</c> 直接提交；
        ///   ItemStacking 的 0.16.0 版本已明确移除 <c>AcceptUnchecked</c> 挂点，不会再被改道。
        ///   HR-4 exception: 见 docs\standards\exceptions.md 的 HR4-EX-001。
        /// </summary>
        private static bool TryPlaceDistinct(GameGridInventory back, GameItem item)
        {
            if (back == null || item == null) return false;
            GridShape inv = back.inventoryShape;
            if (inv == null) return false;

            GridShapeBuilder shape = new GridShapeBuilder(item.modifiedShape);
            for (int flipped = 0; flipped < 2; flipped++)
            {
                for (int orientation = 4; orientation >= 1; orientation--)
                {
                    for (int y = 0; y < inv.height; y++)
                    {
                        for (int x = 0; x < inv.width; x++)
                        {
                            shape.SetTransform(x, y, flipped != 0, orientation);
                            SlotMarker slot = back.TryInventorySlot(
                                item, item.unitCount, Vector2.negativeInfinity, shape, item.modifiedState);
                            if (slot == null || slot.numTransfer <= 0) continue;
                            // AcceptUnchecked 直接走 inventory.UncheckedAccept：
                            // 不经过 ItemStacking 的 TryAcceptOnce 合并闸门，也不改 targetItem。
                            if (slot.AcceptUnchecked() > 0) return true;
                        }
                    }
                }
            }
            return false;
        }

        /// <summary>整单交付失败：销毁已经落位的件，再按原拆分退款。</summary>
        private static string DeliveryFailed(List<GameItem> granted, Payment payment)
        {
            int rolledBack = granted.Count;
            Rollback(granted);
            bool refunded = Refund(payment);
            try
            {
                Log.Info("发货失败：已回滚 " + rolledBack + " 件，按原拆分退款"
                         + (refunded ? "成功" : "失败") + "（人情 "
                         + payment.Favor + " / 现金 " + payment.Cash + "）");
            }
            catch (Exception e)
            {
                // EXC: best-effort owner=核桃 expires=2027-06-01 — 发货失败后的日志失败不能改变退款结论
                Log.Once("svc-delivery-log", "发货失败日志写入失败：" + e.Message);
            }
            if (!refunded)
            {
                return Text.T("megatank.shop.refuse.delivery.refund",
                    "后仓放不下，这单没成交；退款也没成功，请把日志报给作者。",
                    "The back room could not take the order; the refund failed. Please report this log line.");
            }
            return Text.T("megatank.shop.refuse.delivery",
                "后仓放不下，这单没成交，钱已经退给你了。请把这条日志报给作者。",
                "The back room could not take the order; the payment was refunded. Please report this log line.");
        }

        /// <summary>销毁本次交易中已经落位的物品；每件独立 try，避免一件失败拖垮整单回滚。</summary>
        private static void Rollback(List<GameItem> granted)
        {
            for (int i = 0; i < granted.Count; i++)
            {
                GameItem item = granted[i];
                if (item == null) continue;
                try
                {
                    item.Destroy();
                }
                catch (Exception e)
                {
                    // EXC: best-effort owner=核桃 expires=2027-06-01 — 回滚失败已无法再保证资产一致性，只能留日志
                    Log.Once("grant-rollback", "回滚已交付物品失败（请检查后仓是否残留）：" + e.Message);
                }
            }
            granted.Clear();
        }
    }
}
