// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.

using System;

namespace MegaTank
{
    /// <summary>
    /// 一次扣费的拆分结果：人情优先、不足再扣现金（与原版 WildNetworkUI 口径一致）。
    /// 退款必须按这个拆分恢复，不能把人情扣掉的金额一律退成现金——否则玩家可以把
    /// 人情“洗”成现金，扩容写档失败时尤其明显。
    /// </summary>
    internal struct Payment
    {
        internal int Favor;
        internal int Cash;
        internal int Total { get { return Favor + Cash; } }
    }

    /// <summary>
    /// 纯逻辑的扣费拆分。放在这里是为了让 tests\PureCheck 能直接测，
    /// 不依赖 PlayerStore / 游戏程序集。
    /// </summary>
    internal static class PaymentMath
    {
        /// <summary>
        /// 计算本次扣费从人情/现金各出多少。
        /// 返回 false = 总余额不足，payment 为零值（调用方不得扣款）。
        /// </summary>
        internal static bool TrySplit(int favor, int cash, int cost, out Payment payment)
        {
            payment = default;

            if (cost < 0) cost = 0;
            if (favor < 0) favor = 0;
            if (cash < 0) cash = 0;

            // 用 long 相加，避免 favor + cash 在 int 上溢出后误判“余额不足”。
            if ((long)favor + cash < cost) return false;

            int favorSpent = Math.Min(favor, cost);
            int cashSpent = cost - favorSpent;
            payment = new Payment { Favor = favorSpent, Cash = cashSpent };
            return true;
        }
    }
}
