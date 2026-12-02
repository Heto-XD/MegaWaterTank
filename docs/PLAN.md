# MegaWaterTank 计划

> 需求修订：无新增玩法需求；2026-12-02 增加「代码与 AI 编码规范」试点（Stage A–D）；0.17.4 为复审 P1 修复版本（支付失败三态 / 扩容与成交文案兜底 / 成交标志前置），无新玩法
> 状态：0.17.4 **APPROVED**（Doubao 独立审查会话，2026-12-02 13:32；签收覆盖 0.17.4 代码 / 1.0.0.16）——构建 0 警告 0 错误、PureCheck 84/84、API 462 members / 67 types missing 0；1.0.0.16 两场景 PASS（MT-001 `20261202-125715-MT-001-buy-normal` / MT-002 `20261202-130152-MT-002-buy-full-refund`）；0.46D 对 0.17.4 **MT-001 已复跑 PASS**（`20261202-134544-MT-001-buy-normal-046d`）；审查包 `_review-packets\20261202-130812-MegaWaterTank` **APPROVED**；**发布门禁解除**（未覆盖：0.46D MT-002 `move_item`、`MachineHelper.LoadUpgrade` NRE 非本 mod、`wildFavor` 退款端到端）；1.0.0.16 侧 `SaveFile.es3` 还原口径 3/4、0.46D 侧 4/4；旧包 `20261202-120553` APPROVED 绑定旧 DLL 哈希，对新哈希 `57E1…CCA252` 已失效；存量异常 77 Error 未清
> 下一步：发布前补 0.46D MT-001 复跑（并更正 `SaveFile.es3` 还原口径）；0.46D `MachineHelper.LoadUpgrade` NRE 单独排查；MT-002 在 0.46D 需补 `move_item` 或改 fixture 路径；交接见 `docs\交接-20261202.md`

## 里程碑

| 阶段 | 目标 | 状态 |
|---|---|---|
| 0.17.x | 巨型水箱主体功能 | 已发布 |
| 双版本 | 公版 0.46D 实机验收 | **0.46D 对 0.17.4 MT-001 已复跑 PASS**（`20261202-134544`）；历史 PASS 属 0.17.3 旧快照；0.46D MT-002 路径（`move_item`）未覆盖 |

## 0.17.2 实机结论（2026-12-02，1.0.0.16）

- 正常购买：后仓新增独立 `mega_water_tank #666548` 与 `mega_water_cell #666549`，各 `count=1`，条目数 3→5；UI「成交」。
- 后仓塞满后再次购买：UI「后仓放不下，这单没成交，钱已经退给你了」；后仓条目数不变、tank 仍 `count=1`、现金不变；日志 `后仓没有可用落位，物品已销毁（本次交易将回滚）` + `发货失败：已回滚 0 件，按原拆分退款（人情 500 / 现金 0）`。
- 根因：`SlotMarker.TryAcceptOnce` 会经过 ItemStacking 的 Prefix（AutoStackOnPlace），把空位候选改写成同名堆；改用 `AcceptUnchecked` 直接提交后修复。
- 0.46D（2026-12-02）：首轮 `Init v0.17.2` / 物品注册 / 贴图校准 46/46 PASS；电话簿无 `megatank.phone`，拨号 21474836 显示“无响应”，MT-001 FAIL（`_test-runs\20261202-105425-MT-001-buy-normal-046d`）。修复后 11:43 复验 **PASS**（`_test-runs\20261202-114324-MT-001-buy-normal-046d`）：电话簿「核桃水商」、水箱/内胆/扩容入口可用、购买后后仓落位 2 件；根因与修复见 `docs\0.46D-验收-20261202.md` 第 7 节。
- 存档：2026-12-02 后续 MT-002 测试已用 `_test-runs\20261202-092320-MT-002-buy-full-refund\backup` 精确还原 `save_201` / `save_128` / `SaveFile` / `saves_index`，四文件 SHA256 与备份一致；此前 P0 阶段 `save_128` 只能从自动备份还原的限制已解除。

## 2026-12-02 规范试点（Stage A–D）

- Stage B：`MT-001-buy-normal` / `MT-002-buy-full-refund` 均由 `tools\run-scenario.ps1` 实机 PASS；MT-002 复审修复后于 10:23 复跑 PASS（`_test-runs\20261202-102347-MT-002-buy-full-refund`）。
- Stage C：原审查包 `_review-packets\20261202-093232-MegaWaterTank` 为 `CHANGES_REQUESTED`；修复后复审包 `_review-packets\20261202-102722-MegaWaterTank` 为 `APPROVED`（已失效，基于 77,824 B）；0.17.3 新包 `_review-packets\20261202-120553-MegaWaterTank` 为 **APPROVED**（Doubao 独立审查会话，2026-12-02 12:26）。
- 复审修复：bbcode 英文版本头统一 0.17.2；`Refund` 返回 bool 并置 `Fault.Protection`；`Capacity.Upgrade(out committed)` 分离“已写档”与“可回滚”；补三语退款失败文案；`_tmp/` 加入 `.gitignore`。
- Stage D：`docs\standards\ai-coding.md` / `csharp-unity.md` 已建；`check-code-style -Mod MegaWaterTank` 0 Error / 0 Warn；`check-rule-index` 6 文件完整。
- 构建：0 警告 0 错误；PureCheck 84/84；API 462 members / 67 types；1.0.0.16 审查时 DLL 77,824 B / SHA256 `64EA9DF1D8288ABB8DDD5DB282AC61562316FCCB6ADDBF2446693E29E4539F4E`；0.46D 修复后最终 DLL 79,872 B / SHA256 `A706188D49D92B0ABB6A0EBF7488C9542F13F5693270D8B140959B21667D5B14`。
- 未完成：MegaTank 存量 77 Error 清理；0.46D 的 `MachineHelper.LoadUpgrade` NRE 排查与 MT-002 `move_item` 适配；P1 见复审包 `REVIEW-RESULT.md`。
- 发布提醒：1.0.0.16 审查包 `20261202-102722` 基于 77,824 B DLL；0.46D 修复后最终包为 79,872 B / `A706188D…D5B14`，发布前需按新哈希重新签收（0.46D 兜底已按 `Application.version` 门控，不改变 1.0.0.16 正常路径）。
