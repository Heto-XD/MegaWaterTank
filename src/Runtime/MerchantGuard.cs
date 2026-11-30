// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.

using System;

namespace MegaTank
{
    /// <summary>
    /// 同行收购拦截（0.17.0）：只针对收租日出现的杂货商 `merchant`。
    ///
    /// 为什么走官方事件而不是 Harmony：
    ///   · `StoreClientManager#GenerateClient` 末尾触发 `ModHook.OnGenerateCustomerVeryLate`，
    ///     此时当日客户已全部进 `clientStack`；`merchant` 由 `CheckRentDay` 在同一方法内加入。
    ///   · 给它的 `clientBlackIdList` 加本 mod 两个物品 id，`StoreClient#IsClientRefusingItem`
    ///     会在 `ALL_TYPE_EXCEPT_CONTRABAND` 之前命中黑名单 —— 不受原版“杂货商什么都收”影响。
    ///   · `clientBlackIdList` 是客户运行时字段，`clientStack` 不进存档；客户每次生成重建，
    ///     零存档残留，也不碰共享的 `IsClientBuyingThisItem` 补丁。
    ///
    /// fail-closed：`Ready` 只在订阅成功后为 true；`TankAttributes#Ensure` 只有看到 Ready
    /// 才摘掉 `NOT_FOR_RESALE`。订阅失败时物品继续保持不可售，避免 merchant 全收漏洞复活。
    /// </summary>
    internal static class MerchantGuard
    {
        /// <summary>`StoreClientList#CreateMerchant` 的稳定 identifier。</summary>
        private const string MerchantId = "merchant";

        internal static bool Ready { get; private set; }

        internal static void Install()
        {
            try
            {
                // 幂等：OnEnable/OnNewGameStarted 可能重复走到这里。
                ModHook.OnGenerateCustomerVeryLate -= OnCustomersGenerated;
                ModHook.OnGenerateCustomerVeryLate += OnCustomersGenerated;
                Ready = true;
                Log.Info("同行收购拦截已就绪：merchant 拒收 " + Ids.Tank + " / " + Ids.Cell);
            }
            catch (Exception e)
            {
                Ready = false;
                Fault.Mark(Fault.Protection);
                Log.Once("merchant-guard-install",
                    "同行收购拦截订阅失败（本 mod 容器继续不可出售）：" + e.Message);
            }
        }

        internal static void Uninstall()
        {
            try
            {
                ModHook.OnGenerateCustomerVeryLate -= OnCustomersGenerated;
            }
            catch (Exception e)
            {
                Log.Once("merchant-guard-uninstall", "退订同行收购拦截失败：" + e.Message);
            }
            finally
            {
                Ready = false;
            }
        }

        /// <summary>客户生成完成：只给 merchant 注入黑名单，不碰其它客户。</summary>
        private static void OnCustomersGenerated(StoreClientManager manager)
        {
            try
            {
                var stack = manager != null ? manager.clientStack : null;
                if (stack == null) return;

                for (int i = 0; i < stack.Count; i++)
                {
                    StoreClient client = stack[i];
                    if (client == null) continue;
                    if (!string.Equals(client.identifier, MerchantId, StringComparison.Ordinal)) continue;

                    AddId(client, Ids.Tank);
                    AddId(client, Ids.Cell);
                }
            }
            catch (Exception e)
            {
                Fault.Mark(Fault.Protection);
                Log.Once("merchant-guard-generate",
                    "给 merchant 注入收购黑名单失败（本次跳过）：" + e.Message);
            }
        }

        private static void AddId(StoreClient client, string identifier)
        {
            if (client == null || string.IsNullOrEmpty(identifier)) return;

            var blacklist = client.clientBlackIdList;
            if (blacklist == null) return;
            if (!blacklist.Contains(identifier)) blacklist.Add(identifier);
        }
    }
}
