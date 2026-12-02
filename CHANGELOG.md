# 更新日志

## 0.17.4 — 2026-12-02

**电话下单支付 / 文案失败回滚语义修复。** 区分扣费失败口径（未扣款 / 扣过钱已退回 / 扣过钱但退款失败），退款失败不再误报“今天已经买过”或谎称已退；扩容与水箱/内胆成交后，音效、日志、成交文案失败都不再回滚物品、不清冷却、不触发退款，改用三语兜底成交文案。
**Phone-order payment / text-failure rollback fix.** Splits pay failure into no-charge / refunded / refund-failed; a refund failure no longer reports a cooldown or claims a refund happened. After a tank/cell/expand deal, sound, log and deal-text failures no longer roll back items, clear the cooldown or trigger a refund; a three-language fallback deal line is shown instead.

### 改动

- `TryPay` 回传失败口径：未扣款走余额不足文案；扣过钱已退回走异常已退款文案；退款失败走 `refuse.error.refund` 并置保护位。
- 水箱 / 内胆落仓后先落成交标志，再写冷却、播音效、记日志；冷却 / 音效 / 日志各自独立兜底，失败不回滚、不清冷却。
- 扩容写档后成交文案失败不再落入外层“已退款”分支；新增 `bought.plain` / `bought.expand.fallback` 三语兜底文案。

### 验证

- `dotnet build -c Release`：0 警告 0 错误；PureCheck 全绿；API 兼容 missing 0；版本同步 / 玩家文档 / 文本体检全过。
- 1.0.0.16 实机复验两场景 **PASS**：MT-001 正常购买（`_test-runs\20261202-125715-MT-001-buy-normal`）、MT-002 满仓退款（`_test-runs\20261202-130152-MT-002-buy-full-refund`）；加载门 0 Exception / 0 MissingMethod。
- 0.46D 对 0.17.4 **MT-001 已复跑 PASS**（2026-12-02 13:45，`_test-runs\20261202-134544-MT-001-buy-normal-046d`）；加载门 `Init v0.17.4` / `audit: game 0.46D` / `延迟补丁 5/5`；`restore.ps1` 四文件 4/4 还原；日志 1 条 `MachineHelper.LoadUpgrade` NRE 非本 mod 栈。本次未发布。

## 0.17.3 — 2026-12-02

**公版 0.46D 启动 / 帧兜底修复版本。** 为兼容公版 0.46D 增加进档兜底与每秒补跑机制：旧版读档在中途中断后，电话入口仍能补装；本次仅随 0.46D 兼容修复重发，无新增玩法。
**Public 0.46D boot / tick fallback release.** Adds a load fallback and a per-second re-check so the phone entry still installs if the old build's save load aborts early; this release carries no new gameplay.

### 改动

- 版本号随 0.46D 兼容修复重发为 0.17.3；代码与文档版本锚点已同步。
- 不改变 1.0.0.16 的正常路径。

### 验证

- 公版 0.46D 实机 MT-001 正常购买 **PASS**（`_test-runs\20261202-114324-MT-001-buy-normal-046d`）。
- 1.0.0.16 针对本次新构建尚未实机复跑；本条目不把 0.46D 的 PASS 作为双版本实机证据。

## 0.17.2 — 2026-12-01

**电话商城交易修复 / Phone-shop transaction fix.** 扣费后发货失败会整单回滚并退款；退款按人情/现金原拆分恢复。A failed delivery now rolls back the whole order and refunds in the original favour/cash split.

### 改动

- `Services.Buy` 改为整单交付：Tank 的主池 + 内胆要么都落进后仓，要么销毁已落位件并退款；Cell 走同一套回滚；全部成功后才写冷却。
- `Grant` 改用新增的 `TryPlaceDistinct`：只扫后仓空格，用 `TryInventorySlot` 找空位，再用 `AcceptUnchecked` 直接提交；不经过 `TryAcceptAllOrDestroy` 的并堆分支，也不经过 ItemStacking 的 `SlotMarker.TryAcceptOnce` 合并闸门。
- `TryPay` / `Refund` 走新增的纯逻辑 `PaymentMath.TrySplit`：人情优先、不足再扣现金，退款按原拆分恢复，不再把人情扣款一律退成现金。
- 补三语「后仓放不下」文案；`refuse.error` 改为「没有成交，若已扣费已退回」。
- `tests\PureCheck` 新增 7 组支付拆分用例，共 84 条断言。

### 验证

- `dotnet build -c Release -p:SkipDeploy=true`：0 警告 0 错误；1.0.0.16 复审时 API 兼容 435 members / 67 types，0.46D 修复后最终 462 members / 67 types，missing 0。
- `dotnet run --project tests\PureCheck`：84/84 通过。
- **1.0.0.16 实机通过（2026-12-02）**：正常购买后仓新增独立 tank/cell 各 `count=1`；后仓满时 UI 提示「后仓放不下，这单没成交，钱已经退给你了」，后仓条目数/现金不变，日志 `后仓没有可用落位，物品已销毁（本次交易将回滚）` + `发货失败：已回滚 0 件，按原拆分退款（人情 500 / 现金 0）`。
- **复审修复后复跑 MT-002（2026-12-02 10:23）PASS**：`_test-runs\20261202-102347-MT-002-buy-full-refund`；日志 `按原拆分退款成功（人情 500 / 现金 0）`；B 存档四文件哈希已还原一致。
- 1.0.0.16 复审时部署 DLL 77,824 B，SHA256 `64EA9DF1D8288ABB8DDD5DB282AC61562316FCCB6ADDBF2446693E29E4539F4E`。
- **公版 0.46D 实机通过（2026-12-02 11:43）**：`MT-001-buy-normal-046d` PASS（`_test-runs\20261202-114324-MT-001-buy-normal-046d`）；电话簿显示「核桃水商」，水箱/内胆/扩容入口可用，购买后后仓落位 2 件。
- 0.46D 根因：`LoadGame` 在 `DecodeSaveItem` 抛 NRE，未到 `FireOnGameLoadedLate`；新增 `Boot.EnsureLoaded` 0.46D 兜底 + FrameTicker 每秒补跑，`PhoneCard` 分支日志与主菜单早退保护。
- 修复后 DLL 79,872 B，SHA256 `A706188D49D92B0ABB6A0EBF7488C9542F13F5693270D8B140959B21667D5B14`（`bin\Release` 与部署副本一致）。

### 审查修复（2026-12-02）

- 工坊英文段版本头统一为 `v0.17.2`（此前残留 `v0.17.1`）。
- 退款失败不再对玩家显示“钱已经退给你了”；`Refund` 返回失败，UI 改为提示退款未成功，并置 `Fault.Protection`。
- 扩容等级写入存档后，应用容量/日志失败不再触发交易退款；`Capacity.Upgrade` 用 `out committed` 把“已写档”与“可回滚”分开。
- `_tmp/` 加入 `.gitignore`，避免审查/扫描中间文件进入提交。

## 0.17.1 — 2026-11-30

**公版 0.46D（11/9 公开分支，对应 1.0.0.7）兼容修复。**

### 改动

- `LiquidMove` 不再调用 `GameItem.ReadTagInt` —— 该方法是 1.0.0.15 才加入的，
  公版 0.46D 没有，水库/溢出搬水首次 JIT 会 `MissingMethodException`。
  改用 `GetTagReadonly(tag).GetInt()`（与 `Capacity` 同口径；液体 tag 已由
  `WaterHelper.InitLiquidContainerItem` 建好）。
- 公版日志确认关键接口存在且顺序一致：`ModHook.OnGenerateCustomerVeryLate`、
  `StoreClientManager.clientStack`、`StoreClient.clientBlackIdList`、
  `StoreClientList.CreateMerchant`、`IsClientRefusingItem` 的黑名单优先于
  `ALL_TYPE_EXCEPT_CONTRABAND`。
- 0.17.0 的“可出售 + merchant 拒收”行为不变。
- `manifest.xml` 的 `<GameVersions>` 扩为 **`0.46D-1.0`**；`release.profile.json`、
  两份 PlayerReadme、README、工坊描述同步写明兼容 0.46D–1.0。

### 验证

- `dotnet build -c Release`：0 警告 0 错误；版本同步、玩家文档、API 兼容门禁通过。
- 2026-11-30 **公版 0.46D 实机通过**（`Player.log` 的 `audit: game 0.46D`）：
  `[MegaTank] Init v0.17.1`、`同行收购拦截已就绪`、`属性对齐…（可出售）`、
  `水库…主池→子胆 10000 ml` 均正常；全程 **0 Exception / 0 MissingMethod / 0 Error**。
- 1.0.0.16 beta 实机：0.17.0 用户验收成功（0 Exception / 0 Error）。
- 已知非致命差异：1.0.0.7 源码没有 `ModReflect`，打开设置面板时分组名可能回退为
  “English / 中文”并排（`CfgLocale.ApplyTo` 有 catch），不影响玩法/存档。

## 0.17.0 — 2026-11-30

**可出售了：摘掉自定义主池/内胆的 `NOT_FOR_RESALE`；收租日杂货商 `merchant` 继续拒收。**

### 改动

- 主池/内胆不再永久不可售。旧档 state 里的 `NOT_FOR_RESALE` 由 `TankAttributes#Ensure`
  在进档/巡检时摘掉；`itemTypes` 里的可见类型也一并清掉。
- **只拦同行**：订阅官方 `ModHook.OnGenerateCustomerVeryLate`，给 `merchant` 的
  `clientBlackIdList` 加入 `mega_water_tank` / `mega_water_cell`。
  `StoreClient#IsClientRefusingItem` 先查黑名单，再走 `ALL_TYPE_EXCEPT_CONTRABAND`，
  所以杂货商不会收这两个自定义容器；普通顾客/水商不受影响。
- **没有 Harmony 补丁、没有 UI 提示**：不碰 `IsClientBuyingThisItem`，
  不新增 tooltip/对话行；merchant 只会显示原版“不感兴趣”。
- **fail-closed**：只有 `MerchantGuard.Ready`（事件订阅成功）才摘 `NOT_FOR_RESALE`；
  订阅失败时物品继续不可售，避免把 merchant 全收漏洞放出去。
- 物品 tag 核对：核心水容器 tag（`LIQUID_CONTAINER_TAG`、基础价、容量、
  `CURRENT_PART_*`、`CHEMICAL_INTENT_TAG`、`CONTAINER_TEMP_TAG`）齐全；
  **不加** 原版 `WATER_TANK_TAG`（会启用原版废金属/金属锭升级，绕过本 mod 扩容价），
  也不加 `CONTAINER_TAG`（会重新限制嵌套/存储）。

### 兼容

- `clientBlackIdList` 是客户运行时字段，`clientStack` 不存盘；读档/重开无残留。
- 旧档无需转换：进档后 `TankAttributes.ApplyAll` 会统一校正可售状态。
- 版本号同步：manifest / `Ids.Version` / release.profile / 两份 PlayerReadme / README / 工坊描述。

### 验证

- 2026-11-30 `dotnet build -c Release`：**0 警告 0 错误**；版本同步、玩家文档、API 兼容门禁全通过。
- 2026-11-30 用户实机验收成功（游戏 1.0.0.16）：`Player.log` 中 `[MegaTank] 同行收购拦截已就绪`、
  `属性对齐：mega_water_tank（可出售）` / `mega_water_cell（可出售）`，电话下单/扩容/水库/溢出正常；
  全程 **0 Exception / 0 Error**。
- 待补：收租日 merchant 拒收空/满主池与内胆、普通顾客/水商不受影响、旧档可售状态、嵌套容器路径的逐项回归。

## 0.16.0 — 2026-11-25

**不再占用原版界面：商品从王尔德「人脉」窗口搬到电话对话里下单。**

### 背景

玩家反馈「mod 的王尔德升级 UI 抢了原版高科技升级界面」。查源码后确认根因是**共窗**，不是补丁：

- 0.15.x 用 `ModHelper.AddNetworkUpgrade(..., tab:"Water")` 把三件商品塞进原版 `WildNetworkUI`，
  而这个窗口同时承载原版「基础」与「高科技（`tab="Advanced"`）」两页；
- 页签是**全局静态命名空间**（`NetworkUpgrade.tab` + `tabLabels`），`SetNetworkTabLabel` 没有官方撤销口；
- 窗口是单例 id `wilds_network`，`WildNetworkUI.Open()` 里 `if (IsOpen) return RefreshAll()` 会早退——
  电话 UI 还压着时窗口就已 `Show()`，之后原版入口再打开只会刷新一个看不见的窗；
- `tab` 是 `[ES3NonSerializable]`、`subtitle` 却进存档，读档后口径不一致。

### 改动

- **下单改在电话对话内完成**：拨「核桃水商」，菜单三个选项（水箱 500 / 内胆 250 / 扩容 150），
  买完自动回菜单可续买；选项随余额/冷却/满级自动置灰。
- 删除 `AddNetworkUpgrade` / `SetNetworkTabLabel` / `OpenWildNetwork` 三处调用——不再注册升级、不加页签、
  不开原版窗口，对原版界面**零占用**（满足根 `AGENTS.md` 硬规则 25 的「Add* 必配 Remove*」）。
- 扣费口径照抄原版 `WildNetworkUI.OnUseClicked`：**先人情后现金**，并记账 `RunStats.OnWildUpgradeBought`。
- 冷却自持：水箱/内胆买完当天置 1，`ModHook.OnWakingUpLate`（起床）减到 0；扩容无冷却。
- 「结束通话」选项只在场景选项气泡 ≥ 4 时才挂（引擎对超出的选项会直接丢弃并报错）；
  气泡只有 3 个时用手机自带的挂断键，`Log.Info` 里有记录。
- 停用/退出时清理 0.15.x 遗留：`RemoveNetworkUpgrades` + `RegisterTabLabel("Water", null)`。

### 兼容

- 老档里 `PlayerStore.networkUpgrade` 可能还留着 `megatank.tank/cell/expand` 三条记录：
  没有对应定义就永远不会被画出来，属惰性数据，**不删存档**。
- 扩容等级在 ModData（`expand_level`），与本次改动无关，买过的档位一点不变。
- 新增本地化键 `megatank.shop.*`，删除已无读取点的 `megatank.svc.*`（中/英/俄三语同步）。

### 实机验证

- 2026-11-25 实机（游戏 1.0.0.16 / `VerboseLog=True`；本地 `Mods\megatank` 0.16.0，工坊 0.15.0 副本被
  `Duplicate mod ID 'megatank' … the local copy wins over the Workshop copy` 挡掉）：
  电话下单全流程通过 —— `电话下单：水箱（-500）` → `扩容 Lv.1~Lv.3（各 -150）` → `电话下单：内胆（-250）`，
  余额逐笔递减（1106530 → 1105830），`容器索引` 随发货递增，水库搬运正常；
  全程 `Player.log` **0 条 Exception / 0 条 Error、0 条 `[Dialogue]` 选项报错、0 条 `[NetworkUpgrade]` 警告**。
- 原版王尔德窗口只剩「基础 / 高科技」两页，无「储水」页（玩家确认）。

## 0.15.0 — 2026-11-24

**巨型水箱 0.15.0：4×6 / 24 个内胆槽、4 个过滤器槽、全局水库模式、机器预腾配置化。**

- **实机验证（2026-11-24，游戏 1.0.0.16）**：24 格 / 4 过滤槽 / 水库模式 / 机器预腾均通过；
  `延迟补丁 5/5`、无 `[MegaTank]` 异常；水库与 R2/R3 互斥、倒水溢出进内胆、过滤器自动切换均已验证。
- **本版总容量**：主池 2000 L + 24 × 2000 L = **50,000 L（50 吨）**。
- **旧档兼容**：主格 inventory 索引仍为 1，旧 4×4 内胆坐标不变；新增第 5/6 行与过滤槽索引 2–5。

### Phase 2（水库模式）

**水量自动化新增全局「水库模式」：主池维持目标水位，多余存子胆、不足从子胆回补。**

- **配置**：`水库模式` bool（默认关）+ `水库目标水位（%）` int（默认 **90**，范围 **0–100**，数字输入 + 手工钳制）。
  Tooltip 推荐 40–80；90 以上极端产量可能没有足够空间。
- **全局模式**：所有巨型水箱共用同一目标；不按单个水箱配置。
- **死区 ±5%**：目标上下 5% 内不搬水；每次最多搬 **25 L**。
- **双向精确搬水**：`LiquidMove.Move` 主池↔子胆，保留成分比例和温度。
- **与 R2/R3 互斥**：
  - 水库模式下 **R2（90% 回补）禁用**，否则主池会被拉回 100%；
  - **R3 机器预腾/回填/读档回填禁用**；
  - R1 溢出、`TransferOverflowPatch`、过滤器槽继续工作。
- **夜间**：`OnHandlingNightlyServicesLate` 对水库水箱调用 `PrepareForNight`，主池高于目标时先压到目标；
  生产后由水库 tick 在后续帧把超出部分搬回子胆。
- **读档**：不新增存档字段；读档后按 25 L/次逐步归一化，立刻睡觉由夜间兜底。
- **清理/诊断**：
  - `ReservoirRuntime.Clear()` 在启动、读档、新开局时清空 `Seeking` / 重试状态，避免跨存档残留；
  - 搬不动（无可用内胆/内胆满）后 5 秒重试，不再每 tick 重复分配；
  - 水库搬水日志聚合：25 L 批次不再逐条打印，每次调平运行汇总为一条（最长 5 秒刷新）；
  - 无内胆降为 `Log.Info`；内胆成堆才 Warning，并明确“水库/溢出会跳过”；
  - `mega_water_cell` 的通用堆叠警告从 Tick 循环移除，只在真正需要内胆时提示；
  - `0.12.0 属性迁移` 日志加 30 秒节流并输出具体变化字段（价格/类型/tag），用于定位是否每 5 秒重复；
  - 水库搬水日志带 `[identifier#uniqueId]`；`倒水溢出` 警告带源/目标 id，并注明“水留在源容器 / 临时瓶会被销毁”。
- **过滤范围保持不变**：只过滤进入主池的 AddWater/TransferLiquid；水库搬水不经过滤芯。
- **构建门禁**：0 警告 0 错误；`check-api-compat` 389 members / 58 types missing 0；PureCheck 58/58。

### Phase 1.1（过滤器槽 + 4×6 主格）

**水箱窗口右侧新增 2×2 过滤器槽（4 个滤芯），主格扩为 4×6 = 24 格，接入原版过滤机制。**

- **主格 4×4 → 4×6**：保持 4 列宽度，纵向补足窗口空白；24 个内胆 + 主池，
  满级总容量从 34,000 L 提到 **50,000 L**（每容器 2000 L）。
  网格尺寸不进存档，旧档 0–3 行的内胆坐标不变；新增第 5/6 行。
- **过滤器槽**：4 个独立 `GameSlotInventory`（对齐原版 `water_pitcher`），
  每个背景改为 `water_filter_adv`；高级/普通滤芯都能放，2×2 布局不变。
- **窗口结构**：主格 + 右侧 `MachineryStack` 过滤器列；根节点仍是 `MachineryStack`
  （不是 `GraphNodeStorage`），主格 inventory 索引保持 1，旧存档内胆继续有效。
- **存档证据**：`save_184.es3` 的 `backInvJSON` 中 `mega_water_tank`（uniqueId 853）有 1 个
  `mega_water_cell`，其 `childItemInventoryNode=[1]`；新结构主格仍为 1，过滤槽为新增的 2–5。
- **过滤槽接受规则**：只收 `WATER_FILTER`，排除 `uv_filter`（与 `water_pitcher` 一致）。
- **过滤生效**：水箱启用 `FILTER_CONTAINER_TAG`；`TankAttributes.Ensure` 在读档/巡检时补回该 tag。
- **多滤芯选择**：`FilterSelectPatch` 按左上→右上→左下→右下选择仍有耐久的滤芯，耗尽自动切换；
  无可用滤芯时返回 null（等同原版不过滤）。
- **倒水溢出回归修复**：`TransferOverflowPatch` 对 `WaterHelper.TransferLiquid` 做 Postfix，
  把目标为水箱时的源剩余水精确搬进内胆；延迟补丁共 5 个。
- **主格查找加固**：`TankRuntime.Cells/CellStats` 按 `mega_tank_cells` 标识找主格。
- **过滤范围**：只过滤进入主池的水（AddWater / TransferLiquid）；R2/R3/水库模式的
  `LiquidMove`、`AddLiquid` 不经过滤芯。
- **构建门禁（Phase 1.1 时点）**：0 警告 0 错误；`check-api-compat` 356 members / 58 types missing 0；PureCheck 55/55。

## 0.14.0 — 2026-11-24

**R3 机器预腾配置化：预留量可调、按当夜产量自动计算、默认夜间预腾 + 生产后回填；修复 2 秒父物品缓存延迟。**

- **新增配置分组「水量自动化」**：
  - `预留水量（升）`：0–50，默认 25；**0 = 关闭 R3**。湿气农场单台极限约 21.5 L/夜。
    使用数字输入框（不挂 min/max 滑块），输入越界时由 `OnChanged` 手动钳制到 0–50。
  - `按当夜产量自动预留`：默认开。按 `GetOutputVolume × 共享空气` 计算当夜预期产量，再加 0.5 L 安全余量；
    常态 850 ml 只腾约 1.35 L，不再长期空 25 L。
  - `全天保持预留`：默认关。关 = 只在夜间结算前预腾，生产后回填主池；开 = 全天维持预留（旧行为）。
- **单位修正**：配置值是「升」，换算到 part 必须 ×1,000,000（1 L = 1000 ml = 1,000,000 part）。
  0.14.0 测试初版误用 ×1000，导致内胆只进 25 ml；本版修正为 25 L。
- **白天一次性涡轮（已移除）**：曾尝试 patch `MachineTurboBoosterAdv.BoostMachine` 的 Prefix/Postfix。
  实机发现基础 `turbo_booster` 在 `ToolDirectory.CreateTurboBooster` 的 `onThisTargetItemFunc` 里直接调用
  机器的 `onCycleEnd*` delegate，**不经过 `BoostMachine`**，所以白天涡轮仍然空转。
  按需求删除该功能与相关描述，延迟补丁回到 3 个（R1 / 电话名 / 存盘摘名片）。
- **默认行为改为「夜间预腾 + 回填」**：
  - `OnHandlingNightlyServicesLate` 预腾；
  - 机器循环结束后 `OnGoingSleepLate` 把剩余安全余量精确搬回主池，白天显示 100%；
  - 不再让主池高容量时长期停在 98.75%。
- **修复父物品检查缓存**：旧版 2 秒门控会延迟机器槽水箱的搬水，日志出现 `850 → 850 → 1700` 的累积；
  现在只缓存「不是机器槽 / 机器没电」的否定结果，机器槽水箱立即搬水；正数目标缓存 5 秒。
- **精确搬水**：继续使用 `LiquidMove.Move`，保留成分比例与温度；预腾和回填都不使用会一次抽满空内胆的 `TransferLiquid`。
- **边界**：只对 `moisture_farm` 生效；无内胆、内胆成堆/已满、机器没电/损坏时自然退化；`预留水量=0` 完全关闭。
- **构建门禁**：0 警告 0 错误；`check-api-compat` 323 members / 52 types missing 0；玩家文档与版本同步通过。
- **实机验证**：待 2026-11-24 实机回归（常态 850 ml 白天 100%、极端 21.47 L 不丢、预留=0 关闭、全天模式）。

## 0.13.0 — 2026-11-24

**R3 机器预腾：修复巨型水箱装在水分收集器（湿气农场）槽里时的浪费水问题；扩容上限提升到 2000 L。**

- **问题根因**：湿气农场夜间先判 `GetFreeCapacity(槽内物品) != 0`，只认主池；主池满时整晚不跑，
  主池差一点时只收那一点，其余随临时水壶 `Destroy()` 一起消失。原版走的是
  `MachineMoistureFarm#Fill` → `WaterHelper#TransferLiquid`，不经过 `AddWater`，所以旧 R1 溢出补丁覆盖不到。
- **R3 机器预腾**：水箱装在湿气农场容器槽里、主池接近满时，把最多 **25 L** 精确搬进内胆再让机器生产。
  25 L 覆盖湿气农场单台理论极限 21.471 L/夜（`GetOutputVolume` 的 int 乘法上界），留 3.529 L 余量。
- **两段式**：容量 ≥312.5 L（25 L ≤8%）时每 0.25 s 连续巡检，主池稳定在 ≥92%，与 R2 的 90% 回补阈值留死区；
  低容量只在 `OnHandlingNightlyServicesLate`（HandlePower 之后、机器循环之前）一次性预腾，避免来回搬。
- **精确搬水**：新增 `LiquidMove.Move`，按 `TransferLiquid` 的成分比例和温度语义搬固定数量；
  不使用 `TransferLiquid`（会一次抽满空内胆），也不使用 `RemoveAndReturn + AddLiquid`（会丢水温）。
- **性能**：常态只在需要时查父物品（2 s 缓存）；背包/网格里的水箱用 `GameSlotInventory` 廉价过滤；
  子胆列表只在真正搬水时读取。
- **容量**：18 → 19 档，主池和内胆 100 L → **2000 L**，16 槽满配 **34.0 吨**。
  单容器仍低于原版 int 硬上限 2147.48 L；`ml × 1000 = 2.0e9` 在 int 内。
- **边界**：R3 只对 `moisture_farm` 生效；无内胆、内胆成堆/已满、机器没电/损坏时自然退化，并只报一次原因。
- **构建门禁**：0 警告 0 错误；`check-api-compat` 297 members / 51 types missing 0；玩家文档与版本同步通过。
- **实机验证**：待 2026-11-24 实机回归（湿气农场满池/极端产量、低容量夜间预腾、水培连续耗水、读档）。

## 0.12.0 — 2026-11-22

**物品属性对齐原版水容器（水箱 / 桶装水 / 瓶装水）。**

- **容器基础价 0 → 原版口径**：主池 350（原版 `water_tank`）、内胆 25（原版 `water_pitcher`）。
  空容器重新出现“估价”行；满水估价 = 基础价 + 40/升（`WaterFeatureHelper#GetWaterPrice` 原版公式）。
  只影响估价/展示，购买价仍是 500 / 250 / 150。
- **音效**：主池 `AudioHelper.InitSolidMetal`（原版水箱同款金属拖放音），内胆 `InitPlasticBottle`。
- **容器 tag 对齐原版**：主池去掉 `CONTAINER_TAG` + `STORABLE_PACKAGE_TAG`，改 `CONTAINER_TOOLTIP_TAG`。
  效果：和原版水箱一样能放进任何装得下的容器，不再被限制在 `STORAGE` 类容器；
  主池内容窗不变（仍只收内胆）。
- **`NOT_FOR_RESALE` 只留 tag**：顾客拒收行为不变，但 tooltip 不再多出一行 `[Not For Resale]` 类型标签。
- **tooltip 不再抢原版方法**：改走官方 `ModHook.OnCreateTooltipLate`，只追加「合计 / 内胆」两行；
  水量、水质、进度条和 `LAST_SCAN_RESULT_TAG` 扫描结果交还原版（或 ItemDetails 等接管同一条目的 mod）。
  修复两处旧行为：① 原先屏蔽了原版扫描结果行；② 未检测时也直接显示真实纯度。
- **老档迁移**：`onLoaded` + 进档/巡检把旧容器的 0 基础价、旧 `CONTAINER_TAG` 组合、
  可见的 `NOT_FOR_RESALE` 类型一次校正；旧存档不需要重开。
- 延迟补丁从 4 个降为 3 个（tooltip 不再需要 Harmony）。
- **实机验证（2026-11-22，游戏 1.0.0.16，旧档 slot 184 / Lv5→Lv6 / 6 个容器）**：
  `Init v0.12.0`、`延迟补丁 3/3`、`物品已注册（槽位 16）`、`容器索引 3→5→6`、
  `扩容至 Lv.6（700000 ml），已应用到 6 个容器`；与 ItemDetails 0.9.6 同装无冲突
  （`WaterContainerLine ok`）；`OnDisable` 干净（名片/服务/3 个补丁全部撤销）；
  `Player.log` 无 `[MegaTank]` 异常。旧档在磁盘上仍是迁移前状态（slot 184 未重新保存），
  下次读档会出现 `0.12.0 属性迁移：<id>（基础价 350/25）`（Verbose 门控）；存盘后可在
  `save_184.es3` 复核 tag。

## 0.11.6 — 2026-11-22

**内部性能：容器巡检不再每 0.25 秒扫全店。**

- 新增 `TankRegistry`：工厂创建/进档时登记水箱与内胆（弱引用，不跨读档持有对象），
  `TankRuntime.Tick` 只遍历本 mod 容器；全店 `GetAllItems()` 降为每 5 秒一次兜底。
- 容量兜底从每 tick 改为每个索引刷新周期一次；升级/进档仍由 `Capacity.ApplyAll` 立即应用。
- 同一 tick 的水位百分比只读一次，回补与贴图共用，减少重复 tag/液体读取。
- 不采用 `GameItem.onOneSecondItemFunc`：过夜化学模拟会对同一批物品循环 360 次调用它
  （见 `FrameTicker` 注释），回补/贴图会被放大。
- 玩家可见行为不变；若别的 mod 在运行时改容量 tag，最多 5 秒内自动校正。
- 实机验证（2026-11-22，游戏 1.0.0.7）：`Init v0.11.6`、`容器索引：3 个`、`Player.log` 无异常；
  回补 / 贴图 / 扩容均正常。

## 0.11.5 — 2026-11-22

**修复：旧公开分支（1.0.0.7 / 1.0.0.8）扩容服务只扣费、不生效。**

- **根因**：`Capacity.ApplyTo` 直接调用 `GameItem.ReadTagInt(string)`——这个方法是游戏
  **1.0.0.15 才加入**的。旧版没有它，Mono 在 JIT 编译 `ApplyTo` 时就抛
  `Method not found: int .GameItem.ReadTagInt(string)`，调用方只看到
  `Tick 异常` / `批量应用容量失败`、`已应用到 0 个容器`。
  扩容等级本身已写进存档，但"把新容量写回已存在的水箱/内胆"整条链失效：
  扩容前生成的老容器永远停在旧容量，扩容后新买的容器则因为工厂按当前等级创建而正常。
- **修复**：改用 `item.GetTagReadonly("LIQUID_CONTAINER_CAPACITY").GetInt()`——从旧版到
  1.0.0.16 全都有，原版 `WaterHelper` 自己就是这么读容量的，语义等价。
  已购等级不会丢：进档 `Capacity.ApplyAll()` 会把当前等级补到所有老容器上。
- **新增构建门禁** `scripts/check-api-compat.ps1`：用 Cecil 逐个核对 DLL 引用的
  `Assembly-CSharp` 类型/成员在「当前安装版本 + 1.0.0.16 基线」里都存在，
  防止再次误用新版独有 API（`-p:SkipApiCompat=true` 可临时跳过）。

## 0.11.4 — 2026-11-20

**底部浪带收尾**（实机反馈：最深那层太厚、三道浪边太齐）。

- **最深层高度减半**：`0.26 → 0.13`（占水柱高），底部那块最深的色块明显变薄；
- **三层浪各自独立**：每层单独相位 + 两段频率（`0.62@0.52/1.21`、`0.42@0.33/0.87`、`0.13@0.61/1.53`）
  ⇒ 凹凸不再平行，视觉上不会"一条条对齐"；
- **浪脊亮边改成断续**：按正弦筛选，低于阈值的列不画 ⇒ 像浪花点，而不是一条实线。

## 0.11.3 — 2026-11-20

**底部重画成「横向浪带」**（实机反馈：v0.11.2 的下半部分像一堆竖直蘑菇，不好看；
原版是横带 + 浪形色块）。

- 去掉所有竖向团块（椭圆云团），改成 **3 条横向浪带**：从罐底往上、`26% / 44% / 62%` 处各一条边界，
  越靠底叠得越暗（-18 / -20 / -22，逐带累加）；
- 每条边界是**低频大浪 + 高频碎浪**的正弦叠加（±1.9px / ±1.1px），读起来像水波而不是直线；
- 最上面那条浪脊加 1px 亮边（+26），当作浪花/水面反光；
- 依旧**锚在罐底**：灌水只露出更多，图案不随水位漂移（0.11.2 的结构保留）。

## 0.11.2 — 2026-11-20

**水层改成「一张固定图案 + 按水位裁剪」**（实机对比原版：原版水纹是固定的一张图，灌水只是从下往上露出，
而我们之前每档重画，导致云斑/暗层随水位漂移，每档纹理都不一样）。

- 先画**整罐高度**的固定图案：底部深色团 + 3 个扁"浪头" + 少量亮斑，全部**锚在罐底**；
- 11 档 mask = 同一张图**从底部裁到对应高度**，再补一条液面亮线；
- 高光层同理随裁剪走（液面小反光 + 玻璃左壁竖高光，不染色）；
- 云团边缘更"硬"（`k^0.45`、椭圆半径），更接近原版像素画的浪形深色。
- 生成器换成 `tools\gen_liquid_v10.py`（旧 v9 删除）；只改美术，代码零改动。

## 0.11.1 — 2026-11-20

**水体加「底部深色层」+ 云纹加强**（实机对比原版水瓶：原版水底有一层明显更深的纹理，我们没有；
另外云斑太小不明显）。

- **底部深色层**：水体下方 `24%` 高度按二次曲线加深（最深 −64/255），
  上沿用**平滑起伏**（两条正弦叠加 ±1.6px）而非逐像素噪点——模仿原版那层"深水/沉积"，
  不会出现一根根竖刺。
- **云纹加强**：5 团云雾斑，半径 2.6–3.8px、明暗 ±10~14（原来 ±6~9、半径 1.5~2.4，实机看几乎看不见）。
- 垂直渐变放缓（250 → 224），让"底部更暗"成为主要层次，而不是整体上暗下亮。
- 只改美术（44 张 PNG 重生成），代码与着色逻辑零改动。

## 0.11.0 — 2026-11-20

**水层重画 + 改成原版式两层渲染**（实机反馈：横状条纹不明显、不美观）。

- **根因**：v8 的水层是**一整张等距横条的灰度 mask**，染色后横条变成"彩色条形码"；
  而且只有一层 ⇒ 玻璃反光和液面亮点也被水色乘掉，整体发平。
  对照原版 `WaterHelper.InitLiquidContainerItem`：它是**两层**——
  `{spritePath}_{blue|dark|red}_{档位}`（带 color 被染色）+ `{spritePath}_hl_{档位}`（**不带 color**，原样叠加）。
- **改法**：
  - 美术：重画 11 档水体（`*_liquid_XXX.png`）——圆角、顶部液面、平缓垂直渐变、
    稀疏云雾斑（替代等距横条），1× 像素网格作画再 8 倍放大；
    新增 11 档高光（`*_hl_XXX.png`）——液面左上小反光 + 玻璃左壁竖向高光。
  - 代码：`TankLiquidLayer` 改为返回**两个** `ItemSpriteModifier`（水体带色 / 高光不染色）；
    `TankSprites` 新增 `HighlightKey` 并把高光一起做 ppu 校准。
  - 贴图数 24 → **46**（每件：基础图 1 + 水体 11 + 高光 11）。
- 生成器：`_tmp\art\gen_liquid_v9.py`（可重跑），预览合成 `_tmp\art\preview_v9.py`。
- 着色逻辑本身没动：颜色仍来自 `WaterHelper.GetLiquidContainerColor`，六组对照结论继续成立。

## 0.10.3 — 2026-11-20

**把「机器槽按物品尺寸扩大」内化为唯一行为，删掉配置与旧补丁**（实机确认 0.10.2 效果正确）。

- 删除 `src/Patches/MachineSlotPatch.cs`（0.6.1 起用于把槽位钉回 1×1 的补丁）及其安装代码：
  真根因（shape 被 `SetSpriteAndShapeFromMod` 污染成 16×24）在 0.8.3 已修，钉子只会让 2×3 的水箱
  在水培/净水槽里缩成一小团。现在完全走原版 `GameSlotInventory.Validate()`：
  **槽位按物品尺寸放大 + 居中**，与大小水容器一致。
- 删除配置项 `诊断 → 机器槽按物品尺寸扩大`（逃生阀）与三语词条 `megatank.cfg.slotexpand(.tip)`。
- 延迟补丁 **5 → 4 个**（R1 溢出 / 巨箱 tooltip / 电话名 / 存盘摘名片），加载期补丁 1 个（配置面板语言）。
- 符号清单移除 `GameSlotInventory#Validate`（不再需要），`check-symbols` 62/62。

> 行为变更：不再有"机器窗口被撑变形时关掉开关"的退路。若将来某台机器在 2×3 槽位下变形，
> 说明是那台机器的布局假设，应在对应场景单独处理，而不是全局钉小槽位。

## 0.10.2 — 2026-11-20

**机器槽位改回原版行为：按物品尺寸放大 + 居中**（实机反馈：水箱在水培机「水」槽里位置不对、比原版水壶小一圈）。

- **根因**：0.6.1 为压住"水培机窗口被撑成 691×414"，用 `MachineSlotPatch` 把槽位硬钉回 1×1。
  但那个窗口 bug 的真根因是 `ApplyBase` 把 shape 污染成 16×24（0.8.3 已改 `SetSprite` 修掉）。
  钉子留着以后，2×3 的水箱被塞进 1×1 槽 ⇒ 缩成一小团、位置也不居中；
  而原版对**任何尺寸**的水容器都是 `GameSlotInventory.Validate()` 按
  `modifiedShape × gridSize` 扩大槽位、窗口再读 `widthPixels` 自适应，小壶与大桶表现一致。
- **改法**：`MachineSlotPatch` 默认**完全不动**槽位，交还原版；新增配置
  `诊断 → 机器槽按物品尺寸扩大`（默认开）。关掉才恢复 0.6.1 的 1×1 钉子（逃生阀）。
- 三语新增两个配置词条；`ru.csv` 顺带去掉多余的 BOM。

> 若某台机器在 2×3 槽位下窗口真的被撑变形，把该开关关掉即可回到旧行为——不用重装。

## 0.10.1 — 2026-11-20

**修"重启后第一个新开局"功能缺一半**（实机反馈：新档电话簿名片显示
`Translation Error 'megatank.phone' in ClientName`，服务页也没有那三条）。

- **根因**：`ModHook.OnGameLoadedInit/Early/Normal/Late` **只在 `PlayerStore.LoadGame()`（读档）里触发**
  （`PlayerStore.cs`）；新建游戏走的是 `NewGameData` → `FireOnNewGameStarted`
  （`NewGameData.cs`），一条 `OnGameLoaded*` 都不发。
  而 `Boot.OnNewGameStarted` 当时只补了名片与容量 ⇒ 延迟补丁（tooltip / R1 / 电话名 / 机器槽 / 存盘摘名片）
  与服务注册全部没装：
  - 电话名补丁缺席 ⇒ 名片 locID 查不到本地化 ⇒ `Translation Error`（对话本身能开，因为 `DialogFuncs` 是名片直接写的）；
  - 服务三条只在 `Services.EnsureRegistered` 里注册 ⇒ 服务页空。
- **改法**：`Boot.OnNewGameStarted` 现在按顺序补：本地化闸 → **延迟补丁** → 名片 → 扩容口径/等级 → **服务注册**
  （全部幂等，且此后读档也不会重复注册）。位置在游戏内、本地化已就绪，不会触发 `Liquid..cctor` 坏句柄问题。
- 教训记入 `LESSONS.md` A10：**`OnGameLoadedLate` ≠ "进档后"**，新开局是另一条路。

## 0.10.0 — 2026-11-20

**容量口径重做**（用户要求）：**100 L 起步**、每档 +100 L、**18 档**满级 1900 L。

- `Ids.BaseCapacityMl` 900,000 → **100,000**；`Ids.MaxExpandLevel` 10 → **18**
  （满级容量仍是 1900 L，17 个容器满配仍是 32.3 吨）；每档 +100 L 不变。
- 新建的容器直接按当前等级给容量，主池与内胆同口径。
- **老存档自动迁移、容量一分不少**：新增 `cap_scheme` 口径标记（`ModData`，随存档）。
  首次进档发现是旧口径且等级 > 0 时，把等级 **+8**（旧公式 900+100×L ≡ 新公式 100+100×(L+8)），
  写回并标记 `cap_scheme=2`；日志会打 `扩容等级已迁移到新口径：Lv.10 → Lv.18（容量保持 1900000 ml）`。
  新档（等级 0，无标记）只补标记、不加档，永远从 100 L 开始。
- 扩容服务单价与外框不变（150/次），满级总投入变为 150 × 18 = 2,700 元；文案里的数字全部由代码算，
  服务页仍显示「当前 X L → 下一档 Y L（上限 1900 L）」。
- 文档同步：manifest 描述、两份 PlayerReadme（起步 100 L / 可买 18 次）、`docs` 与 `STATUS`。
- **顺带加固**：`TankTooltip` 的 Prefix 改为 `Priority.First`。Item Details（工坊 `3828868413`）在同一个
  `WaterHelper.CreateWaterContainerTooltip` 上也挂了 Prefix（`WaterContainerLine.Skip`，对所有可分析液体容器
  `return false`），同优先级下谁先跑由装载顺序决定 ⇒ 本 mod 的 tooltip 可能被接管。现在主池/内胆固定走本 mod 格式，
  其它容器一律 `return true` 放行给 Item Details。

> 迁移只做一次（`cap_scheme` 已写就不再碰）；万一迁移失败会打 `扩容口径迁移失败（按现有等级继续）`
> 并照常进档——此时老档容量会比原来小，重新买几档即可补上。

## 0.9.6 — 2026-11-20

**电话名片不再进存档**（实机：停用后电话簿仍有 `Translation Error 'megatank.phone'`）。

- **为什么 0.9.4/0.9.5 的清理都没用**：退出时序是
  `mod enabled=False → The mod loader object was destroyed`，到 `OnDisable` 时
  `PlayerStore.instance` 已被清空（`HasInstance` 为假），而 `RemoveNetworkUpgrades` 只动静态表
  所以还能成功——电话条目在存档字典里，**根本没有可以安全改它的时机**。
- **改法**：新增第 5 个延迟补丁 `SaveStripPatch`，挂 `PlayerStore.SaveGame`：
  - `Prefix`：把名片从 `PhoneClientDict` 暂时摘下（记下号码）；
  - `Finalizer`（不是 Postfix，为的是原方法抛异常也能还原）：放回去 + 重建拨号对话。
  - **不跳过原方法、不改任何存档字段**；嵌套调用用深度计数，只有最外层才摘/放。
  - ⇒ 存档里从此**永远没有** `megatank.phone`；玩家停用 mod 后没有幽灵联系人。
- 现有存档会在**下一次存盘**后自愈（旧条目被摘下，存进去的是干净的），不需要手工改档。
- 其余清理保留：`OnDisable` 仍会撤服务注册与名片（同进程强制停用的情况）。

> 副作用：少了一次"存盘瞬间"的字典条目读写，其它无变化；若 `SaveGame` 目标在将来版本被改名，
> 补丁会降级（日志 `找不到 PlayerStore.SaveGame`），此时电话名片会退回"随存档持久化"的旧行为。

## 0.9.5 — 2026-11-20

**修 0.9.4 的停用清理整段没执行**（实机反馈：停用后电话簿仍有一条
`Translation Error 'megatank.phone' in ClientName`，点开是原版「出 bug」对话）。

- **根因**：0.9.4 用 `EmporiumEntry.Instance == null` 当"能不能碰存档"的闸门，
  但**退出游戏时场景先拆**，`EmporiumEntry` 已经为 null ⇒ 清理直接 `return`。
  也就是说 0.9.4 的清理从来没跑过（日志里从来没有那两行）。
- **改法**：闸门换成 **`PlayerStore.HasInstance`**（官方提供的纯判空属性，不会像
  `Instance` 的 getter 那样现场 `new`），退出阶段依然为真 ⇒ 清理能落地。
- **追加：清残留**。`Install()` 现在会顺手删掉"同一标记但号码不同"的旧条目
  （历史换号/异常退出留下的），日志 `清除电话名片残留 N 条`。
- 语义不变：卡片只是**本局临时**资产，进档写入、**正常退出**删除；
  购买记录、水量、扩容等级都不在卡片里，删了不丢东西。

> 对现存存档：装回本版本 → 进档 → **正常退出游戏**（不要 Alt+F4），
> 日志出现 `电话名片已移除，号码 21474836` 即已清干净；之后停用 mod 就不会再有幽灵条目。

## 0.9.4 — 2026-11-20

**停用/卸载时不再留残影**（P4-04 静态审查发现：注册了服务却从不撤销）。

- **服务三条（含扩容）现在会随停用一起摘掉**：`OnDisable` 新增 `Services.Unregister()`
  → `ModHelper.RemoveNetworkUpgrades("megatank")`。此前只注册不撤销，同进程内停用 mod 后
  服务页仍能看到三条、点下去还会执行本 mod 的发放逻辑（等于"关了还在跑"）。
  按 game-kb `UPG-023/UPG-025`：该接口只摘静态定义与解锁动作，**存档里的购买记录与扩容等级不动**，
  重开 mod 一切照旧。`_done` 同时复位，避免重新启用时早退。
- **电话名片会随停用一起撤掉**：`PhoneCard.Uninstall()` 摘 `PhoneClientList.DialogFuncs` 里的拨号对话
  并删掉电话簿中标记为 `megatank.phone` 的那条。此前停用后这条还在，名字会退化成键名/翻译错误，
  点进去因为没有对话函数只能落到 `PhoneDialogList.BugDialog()`。
- **静态缓存复位**：停用时 `Capacity.Invalidate()`（扩容等级缓存）+ 两张电话表的静态标记，
  保证重新启用不会读到上一轮的脏值。
- 文档：`STATUS.md` 补"启停对称"清单与自动化不可覆盖项（物品定义无法注销，见下）。

**已知不可撤销项（官方 API 限制，非遗漏）**：`ModHook.OnModItemDirectoryInit` 注册的物品定义
（`mega_water_tank` / `mega_water_cell`）没有官方注销入口。停用后**重启游戏**即可彻底消失；
同进程停用时旧物品上的委托（`onLoaded` / `getItemSpriteModifierForItemFunc`）仍在，
但正常玩法里停用必然伴随重启（面板开关只置 `RestartRequired`），不会遇到。
停用后读档时，存档里的水箱会按原版兜底变成占位物品（`Could not find GameItem identifier '...'`），
可正常丢进垃圾桶，不会崩档。

## 0.9.3 — 2026-11-20

**扩容服务文案随等级变化**（实机截图反馈：描述仍写"可重复购买"，与下方"已扩容至上限"自相矛盾）。

- 未满级：「把水箱和内胆的容量永久提升 100 L。**当前 1000 L → 下一档 1100 L**（上限 1900 L）……可重复购买。」
- 已满级：「**已到上限 1900 L，全部容器都已满容量，无法继续扩建。**」
- 三语同步（zh / en / ru）。描述是 `Func<string>`，在面板打开时求值，所以升档后立刻显示新数字。
- 同时回填实机验证结果（0.9.2 已验）：冷却消失、可连买 Lv.2→Lv.10、满级置灰。

## 0.9.2 — 2026-11-20

**修 0.9.1 没真正去掉冷却**（实机反馈：面板仍显示「冷却（1天）」，买一次还得等一天）。

- **根因**：`SyncExpandState` 改的是 `NetworkUpgrade.GetDefinition(id)` 返回的**静态模板**，
  而 UI（`WildNetworkUI.ShowInfo` / `RefreshSlot`）读的是
  `PlayerStore.Instance.networkUpgrade[id]` 这个**运行时副本**。
  运行时副本由 `CopyForRuntime()` 在首次注册时一次性拷出、之后随存档走，
  `RegisterModUpgrade` 只在 key 不存在时才 Add ⇒ **已存在的副本永远不跟模板更新**。
  所以老存档里 `cooldownDuration=1` 一直留着，改模板完全无效。
- **修法**：新增 `Services.Runtime()` 取运行时副本，`SyncExpandState` / `GrantExpand`
  全部改成操作它；同时把模板也同步一份（新存档首次注册要从模板拷贝）。
  另外无条件清零 `cooldownCurrent`——只清 `cooldownDuration` 不够，
  面板的「冷却（N天）」判定是 `cooldownDuration != 0 && cooldownCurrent != 0`。
- 教训记入 `docs/LESSONS.md` A8 附二：**官方"模板 / 运行时副本"双层结构，改状态必须改运行时那份**。

## 0.9.1 — 2026-11-20

**扩容服务取消每日冷却**（用户实机反馈后拍板：本 mod 不需要"按天"这种限制）。

- `ExpandCooldownDays` 1 → **0**：当天可以连续买到满级，不用等 10 天。
- **随之而来的坑已处理**：`cooldownDays = 0` 时官方的 `Unlock()` 不会把 `state` 从 2 打回 1
  （`NetworkUpgrade.cs` 的条件是 `cooldownDuration != 0`），
  于是买一次后 `IsUnlocked()` 恒为 true ⇒ 按钮直接置灰、再也买不了。
  现在 `GrantExpand` 在购买成功后手动把 `state` 复位成 1（未满级时），
  满级仍交给 `SyncExpandState` 保持 2。详见 `docs/LESSONS.md` A8。
- 服务图标 `mega_expand_icon` 修正：瓶盖与瓶身**未居中对齐**（瓶身中心 3.5、盖子中心 4.5，右偏 1px）。
  重画为盖子 6px 宽居中、瓶颈改用瓶身同色（深色 UI 上不再像断开的一道缝）、
  箭头改成宽三角头 + 直到底的细杆（原来的底托横杠会被看成"哑铃/T"）。

## 0.9.0 — 2026-11-20

**容量改为"起步 + 扩建"**：水箱与内胆不再一上手就是 1.9 吨，而是 **0.9 吨起步**，
通过电话新服务**逐档扩容**，满级 1.9 吨。

### 新增：扩容服务

- 电话「核桃水商」服务页第三条：**扩容水箱 / Expand Capacity**，单价 **150**，冷却 1 天，可重复购买。
- 每次购买**全局 +100 L**：主池和全部 16 个内胆**同时**变大（不是单个容器）。
- 上限 **10 档**（900 → 1900 L），满级后按钮**自动置灰**并显示「已扩容至上限 1900 L」。
- **购买后立即生效**：当场遍历 `EmporiumEntry.GetAllItems()` 把新容量写到所有容器，
  不用等重新进货或读档。
- 新服务图标 `mega_expand_icon`：瓶子 + 上升箭头，与既有两枚图标同像素风同色卡。

### 数值与定价依据

- 起步 900 L、每档 +100 L、上限 1900 L；满配仍是 17 × 1900 L = **32.3 吨**（与旧版一致）。
- 单价 150 元的锚点：原版 `WaterTankHelper` 扩容是"废金属 10 元 = +2 L"（约 5 元/L 材料价）；
  本服务 150 元让 17 个容器各 +100 L（1,700 L 有效容量）⇒ **约 0.09 元/L**，
  比整机（500 元 / 3.8 吨 ≈ 0.13 元/L）略便宜，符合批量升级定位。满级总投入 1,500 元。

### 存档语义

等级存在 `ModHelper.SetModDataInt`（底层 `PlayerStore.Instance.ModData()`），**随存档保存**：
同一存档内所有容器共享一个等级；不同存档各算各的；新档从 0 档（900 L）开始。
读档时 `Boot` 会先清缓存再让老容器对齐当前档位。

### 实现要点

- 新增 `src/Core/Capacity.cs`：等级读写、`ApplyTo`/`ApplyAll`、满级判定。
  `ApplyTo` 先比对现值再写，值相同时零开销（0.25 s 巡检里不会白跑 `Validate`）。
- **满级置灰零补丁**：官方 `WildNetworkUI.cs` 已有
  `value.isRepeatable && IsUnlocked()` 分支——把 `isRepeatable` 置 true 即可让购买按钮消失、
  改显示 `alreadyBought` 文案。`Services.SyncExpandState()` 负责切换。
- **兜底退款**：万一满级仍被点到购买（竞态/其它 mod 干扰），`GrantExpand` 退等额现金并记日志，
  不让玩家白花钱。
- 容量只改 `LIQUID_CONTAINER_CAPACITY` 这一个 tag，**不碰 shape/sprite**——
  避免重蹈 0.8.3 的 `ValidateShapeState` 污染（LESSONS A7）。

## 0.8.3 — 2026-11-20

**修「存读档后水培系统窗口被撑大」**（截图反馈：水槽变成一根细长竖条、整个机器窗口拉高）。

- **根因**：`TankSprites.ApplyBase`（读档重贴图）用 `SetSpriteAndShapeFromMod` 设置基础图，
  而这个官方 API 会**按 sprite 的像素尺寸 ÷ gridSize 反推形状**——我们的基础图是 256×384 px，
  于是一次就把 shape 从 2×3 污染成 **16×24**，并立刻 `ValidateShapeState()` 广播出去。
  紧接着的 `SetShape(2×3)` 只修正物品自身，**上层缓存不回滚**：
  `MachineryIntake` / `MachineryPanel` 的 `requestedWidth/Height` 已被写成 264×392，
  窗口从此回不去。手动放入不走这条路径，所以**只有存读档后才坏**。
- **修法**：改用 `SetSprite`（只写 `spriteAtlasPath` / `spritePath` / `spriteChanged` 三个字段，
  **完全不碰 shape**），形状继续由 `SetShape` 单独给出。`ResolveSpriteByName` 靠
  `useSpriteFromMod + spriteAtlasPath + spritePath` 取图，三者齐备即可。
- **验证方式**：新增临时诊断补丁挂 `GameSlotInventory/Intake/Panel.Validate`，
  实测抓到 `读档后 shape=16x24 → Intake 缓存 264×392 → Row 691×414` 的完整链路，
  修完后用户实机确认**新档与旧存档均正常**。诊断补丁已在发版前删除。
- `MachineSlotPatch` 保留（职责缩小为"2×3 物品放进 1×1 槽时槽不长到 2×3"），
  注释同步厘清它与本次修复的分工。

## 0.8.2 — 2026-11-20

**配置面板的语言适配**（截图反馈：中文界面里分组是 `DIAGNOSTICS` 大写英文、开关是 `Verbose log`）。

- **分组名按语言显示**：官方 `ConfigEntry.Section` 是 string、在加载期就定死，没法用延迟 lambda。
  现在 Init 期给「Diagnostics / 诊断」并排字面量（任何字体至少能渲染英文那半，绝不隐形），
  面板打开前由新增补丁把它改写成当前语言的单语（zh「诊断」/ en "Diagnostics" / ru「Диагностика」）。
- **开关标签也说中文**：主菜单打开面板时 `OnGameLoadedLate` 还没跑，本地化闸没开 ⇒
  标签一直按英文兜底。现在打开面板前补开闸，中文玩家看到的是「详细日志」+ 中文说明。
- **切语言立刻生效**：分组名每次打开面板都按当前语言重算，主菜单里实时切语言不用重启。
- **安装时机（首版踩坑已修）**：补丁必须挂在 `OnEnable`（加载期），不能等 `OnGameLoadedLate`——
  主菜单的 Modding 面板**进档前就能打开**，那时补丁还没装，前缀不执行，
  实机表现为「门禁全绿 + 日志写 5/5 就绪，但面板仍是并排英文」。详见 `docs\LESSONS.md` A6。
- **实现纪律**：走官方 `ModReflect.Set`（字面成员名，不触发 reflection-external 扫描）；
  `Section` 只是运行时属性，**不进 `ModConfigs/megatank.json`**，不污染玩家配置；
  目标方法缺失/签名变更只降级成并排原样，面板照常开。补丁数 4 → 5（仍全部延迟挂载，
  无 `[HarmonyPatch]` 特性补丁）。
- **三语补齐**：zh / en / ru 三份 CSV 各新增 `megatank.cfg.sec.diagnostics`。
- ✅ **实机验证通过**（用户，2026-11-20）：中文「诊断 / 详细日志」、英文「Diagnostics / Verbose log」、
  俄文「Диагностика / Подробные логи」均正确。

### 工程

- 补齐 `scripts\check-version-sync.ps1` 并在 `MegaTank.csproj` 启用 `CheckVersionSync` 门禁
  （此前该门禁被注释、脚本也缺，版本同步靠人工核对；现在与其它 6 个 mod 一致，构建期自动拦）。
- `STATUS.md` 修正陈旧项：部署版本 0.5.1 → 0.8.2；未验证清单按实际进展重排。

## 0.8.1 — 2026-11-20

**修 0.8.0 配置面板看不到设置项**：`DebugConfig.Init()` 原本挂在进档后（`Boot`），
但官方主菜单 Modding 面板用 `ModConfig.Find(modId)`（`ModUIManager.cs`）判断
"有没有设置项"——只有 `GetConfig()` 创建过实例才为 true。主菜单还没进档 ⇒ 齿轮置灰 /
点开提示 `has no configuration entries`。
改为在 **`IMod.Init(manifest)` 加载期**定义配置（与 PowerManager / SentinelTracker 一致），
`Boot` 两处重复调用删除。安全性不变：section 字面量、label/tooltip 延迟 lambda、
`Text.T` 的 Ready 闸保证加载期不读 locale。

## 0.8.0 — 2026-11-20

### 新增：日志开关配置

主菜单 **Modding → 模组设置 → Diagnostics → Verbose log**（默认关，三语）。
- 关闭时 `Log.Info`（初始化、补丁安装、物品注册、贴图校准等）全部静默，日常游玩不刷日志；
- 开启后输出这些诊断信息，排障用；
- **警告与异常始终记录**，不受开关影响（排障开关不能把故障静默掉）。
- 配置走官方 `ModHelper.GetConfig`（持久化到 `ModConfigs/megatank.json`），
  `OnChanged` 即时生效，不用重启。
- 启动期纪律：section 用字面量 `"Diagnostics"`，label/tooltip 用 lambda 包 `Text.T`（Ready 闸），
  **Init 只在进档后**——避免启动阶段读 locale 打坏本地化并连累其它 mod（R-17）。

### 文档收尾
- 新建 `MegaWaterTank\docs\LESSONS.md`：把 0.2.0→0.7.0 全部踩坑按
  「加载/扫描器 / 贴图命中 / 物品存档 / 交互数值」整理成现象→根因→正确做法，
  根 `AGENTS.md` 路由表与本仓 README 已加索引。
- `docs\analysis\排工-巨型水箱mod.md` 从"0.2.0 骨架未部署"同步到 0.8.0 现状：
  补丁 4 个、16 槽、B1~B4 已过、R-01~R-17 全处置、剩余项收敛到 §1.3。
- 用户实机确认：**三语切语言正常**、**垃圾桶可清理销毁水箱与内胆**（维持只告知不拦截）。

## 0.7.0 — 2026-11-20

巨型水箱现在能像内胆一样放进储藏区等原本容器。

- **补 `STORABLE_PACKAGE_TAG`**：主池带 `CONTAINER_TAG`（要装内胆），而原版任何带该 tag 的物品
  要塞进别的容器都必须 `IsNestingAllowed`——即 `STORABLE_PACKAGE_TAG` 或 `NESTABLE_DEVICE_TAG`。
  此前主池两者都没有 ⇒ 所有容器拒收它。照抄原版"营养果种子包"：设 tag + 在 `onLoaded` 里
  重设（tag 不入存档，读档会丢）。内胆本就不受嵌套限制，无需此 tag。
- **补 `HOUSEHOLD_GOOD` 日用品类型**：主池与内胆都加，和原版日用品语义一致。`SetGameItemType`
  是叠加，不覆盖 `NOT_FOR_RESALE`；且 `CONTAINER_TAG` 物品本就被顾客购买列表排除，
  水箱仍永不可售。
- 传承性：老存档读档时 `onLoaded` 会自动补回 STORABLE_PACKAGE_TAG，无需开新档。

## 0.6.3 — 2026-11-20

重画服务页两枚图标（`mega_tank_icon` / `mega_cell_icon`）：从圆润卡通白瓶改为与物品本体
一致的像素风——灰青瓶身 + 米黄盖 + 近黑描边 + 水位线，去掉突兀的大白块。只换 2 张 PNG，
无代码/行为变化。

## 0.6.2 — 2026-11-20

**修 0.6.1 加载被拒**：`MachineSlotPatch.ResizeChild` 里用了 `node.GetType()` 取运行时类型调
`AccessTools.Property`，被官方扫描器 v4 判为 `reflection-external`（computed type），而 manifest
未声明该能力 ⇒ 加载器直接拒绝整个 mod（`trust=Changed` + `Undeclared`）。改为 `as TreeNodeRender`
直接转换 + 访问 public `rectTransform` 属性，消除全部 computed-type 反射；manifest 无需声明高危能力。
全仓反射复查：其余 `AccessTools` 调用均为 `typeof(字面类型)` + 字面成员，扫描器放行。

## 0.6.1 — 2026-11-20

0.6.0 实机反馈的四个问题修复：

- **鼠标命中**：原版 `GameItemElement` 用 `alphaHitTestMinimumThreshold=1e-5` 做点击判定，
  透明像素（alpha=0）不接收点击——圆角/留白处就点不中（"只有右上角几个像素能点"）。
  基础图把透明像素 alpha 提到 1/255（视觉完全不可见，但超过命中阈值），整格都能选中；
  水层保持全透明以免抢命中。
- **水质层次**：水层加入原版式细密正弦水波明暗（采样自原版 `normal_blue_50` 的横向交替），
  染色后是半透明水波而非实心色块；生成脚本 `gen_items_v8.py`。
- **读档撑大水培窗口**：原版 `GameSlotInventory.Validate()` 按放入物品的 shape 扩张单格槽，
  主池 2×3 撑大了水培机 1×1 水槽 ⇒ 整个机器窗口变形。新增延迟补丁把含本 mod 物品的单格槽
  尺寸钉回 1×1（只作用于 MEGA_TANK/CELL tag），符号清单 +1（60/60）。
- **电话持久化简化**：去掉 0.25s 巡检——`PhoneClientDict` 本身随存档持久化，
  `OnGameLoadedLate` + `OnNewGameStarted` 两个入口各装一次（幂等）已足够，省掉每帧查字典。

## 0.6.0 — 2026-11-20

按实机截图反馈重做贴图与电话，五个问题一次收掉：

### 贴图（问题 1/2/3）
- **水质贴图贴合瓶身**：基础图玻璃区改中性浅灰染色基底，水层改成「玻璃区内轮廓的完整
  灰度 mask」，任意水位都逐像素贴合、不再露出大片空瓶身；满水位四角不再有灰块。
- **瓶身底色参考原版色卡**：从游戏 `itematlas` 的 `water_jug` / `large_water_bottle_full`
  采样真实色号——灰青 `#409080` 瓶身、深青 `#207060`、米黄盖 `#d0d0b0`、
  近黑描边 `#202030`、浅青高光 `#80b0b0`；生成脚本 `gen_items_v7.py` 带出处注释。
- **内胆居中**：瓶身左右对称（x=1..14），玻璃区/水层同宽，右边不再露空。

### 交互（问题 4）
- **全格可点**：命中走 `alphaHitTestMinimumThreshold`（只有不透明像素接收点击）。
  原基础图右上角格心 alpha=0（盖子上移导致）⇒ 该格点不中。v7 让玻璃区覆盖
  主池 2×3 六个格心、内胆 1×1 格心，全部 alpha=255；格子命中与占格一致。

### 电话（问题 5）
- **新档也有水商**：原名片只挂 `OnGameLoadedLate`，新开局走 `OnNewGameStarted` 不触发。
  现补订阅新开局 hook（此时 `PhoneClientDict` 已初始化），并在 0.25 s 巡检里加
  `PhoneCard.EnsureInstalled()` 自愈兜底——读档/新档/字典被清都能自动补回。
- **改名**：「上限水商 / Capacity Water Co.」→「**核桃水商 / Hetao Water Co.**」，
  中英俄三语 + 代码内联兜底 + 玩家文档同步；号码 21474836 不变，老存档名片原地改名。

## 0.5.1 — 2026-11-20

**修"水箱在游戏里显示得极大"**——两项叠加的根因：

- **背景 sprite 的 ppu 没真正生效**：校准后的 sprite 只写进了本 mod 自己的缓存，
  但官方 `ResolveSpriteByName` 从 `mod.Sprites` 取背景 sprite（仍是加载器默认的 ppu=100），
  水层却用校准后的 ppu=800 ⇒ 两层尺寸错配。现把校准版**写回 `mod.Sprites[key]`**，
  背景与水层用同一份 ppu（主池 256px / 800 = 32px = 2 格 × 16）。
- **旧存档的 `spritePath` 还是已删除的 `_4x` 键**（0.4.1 及之前）：`mega_water_tank_4x` /
  `mega_water_cell_4x` 查不到 → 回退 dummy sprite，尺寸完全不受控。现给这两个旧键
  注册别名指向新基础图；巡检若再发现旧键，0.25 s 内强制重贴（不依赖读档回调顺序）。

没有改容量、槽位、行为或存档结构——**老存档直接可用，水箱会正常显示为 2×3 格**。

## 0.5.0 — 2026-11-20

水质着色（方案 A）+ 内胆胶囊化。

### 新增

- **按内容物实时变色**：主池/内胆像原版水瓶一样，装净水显示淡蓝、地沟水偏绿、锈水偏棕、
  掺化学品偏紫——颜色用原版 `GetLiquidContainerColor` 的平均色算法，逐字节一致，
  任何 mod 的液体都会被算进来（0 个新增补丁）
- 内胆改为**胶囊形**（去掉瓶颈/瓶口），突出水的质感

### 技术

- 贴图拆层：空瓶基础图（框 + 玻璃）1 张 + 灰度水层 11 张/物品，运行时用 `ItemSpriteModifier.color` 染色
- 水层是灰度（带竖向明暗 + 左高光），染色后保留层次
- 刷新：巡检只在水位档或平均色变化时调 `item.Validate()`，其余时间零开销
- 删掉旧的"按水位烘焙整图"（22 张整图 → 2 基础 + 22 水层）

## 0.4.1 — 2026-11-20

贴图改成贴合原版的像素风（实机对比后重做）。

### 改动

- 全部素材改为**按 1× 像素网格作画再放大 8 倍**：游戏里 1 格 = 16px，缩回去正好是干净的 1px 像素，
  不再出现"高清图缩小后边框发虚"
- 描边改为 **1px 近黑**（#14161E），四角圆角按原版罐子比例
- 水色改用原版色卡采样值：水面 #70DAF2 → 水底 #41AED0 的竖向渐变；
  玻璃 #80ACBE / #87B1C2；不再用高饱和青
- 体型比例留出 2px 透明边，和原版物品在同一画面里不再显得"撑满格子"
- 内胆改为窄瓶颈的小玻璃瓶（16×16），主池改成宽口扁盖的玻璃罐

## 0.4.0 — 2026-11-20

P3 美术 + 槽位扩容。

### 新增

- 主池槽位 **2×4（8）→ 4×4（16）**，满配容量 32.3 吨
- 11 档水位贴图（0%–100%），主池 256×384、内胆 128×128（8 倍像素密度）
- 服务页两条服务各自的自定义图标（之前是游戏默认笑脸）

### 改动

- 贴图风格改版：细金属框 + 大玻璃视窗，水色取自参考样本（#29BEE6），
  竖向渐变 + 水面亮线 + 高光胶囊 + 气泡；内胆改为胶囊瓶，弱化边框、突出水

### 兼容

- 旧档：主池内容窗从 2×4 变 4×4，已放进去的内胆会保留（多出的空位可用）
## 0.3.1 — 2026-11-20

首次实机验证后的小修（容器/电话/服务全部通过，日志 0 异常）。

### 修复

- tooltip 水位行在 1,900,000 ml 量级会换行，把单位 `ml` 挤到下一行；改为「数值 / 数值 ml」，单位只出现一次
- 主池 tooltip 现在显示**合计**一行：`合计 水量 / 容量 ml`（主池 + 所有内胆），
  不用逐个点开内胆就能看到总储水上限

### 已知

- 服务页两条服务仍显示游戏默认图标（P3 出专门的小图）

## 0.3.0 — 2026-11-20

电话订购与服务解锁（P2），并把 P1 骨架按"故障可见"重做了一遍。

### 新增

- 电话「上限水商」：开局就在快速拨号里，显示名带 `#21474836#`（int 上限梗），点一下即可下单
- 王尔德服务「储水」分组两项：
  - 巨型水箱 500：送一个主池 + 一个内胆（合计 3.8 吨）
  - 追加内胆 250：送一个内胆（1.9 吨）
  - 两项都可重复购买，买完当天冷却、次日恢复
- 简中 / 英 / 俄 三语：物品名、描述、tooltip、电话对话、服务标题与说明

### 改进

- 补丁装完自检：逐个核对"目标存在 + 我方真的挂上"，失败只降级对应功能
- 水位/溢出/回补出错时置故障位并只报一次，不再静默吞掉
- 回补与溢出加重入闸，避免"补丁触发补丁"的同步递归
- 内胆遍历改为只走一层内容窗（不下钻、无递归、无环）
- 新增纯逻辑自检（`dotnet run --project tests\PureCheck`，32 条边界）
- 构建期核对依赖的游戏符号（56 项），热修改名会直接构建失败

### 修复

- 溢出反算增加"有余量却一滴没进"的保护，避免把被拦截的灌水当成溢出而凭空造水

### 兼容性

- 对应游戏版本：Probably Stolen 1.0（Mono）
- 与 ItemStacking：成堆的内胆/主池会被跳过（成堆容器禁止装液，属对方既定规则）

## 0.1.0 — 2026-11-20

技术验证版（P0）。本版只做一件事：确认「高分辨率贴图 + 自定义像素密度 + 手写占格」这条路能走通，
为后续的巨型储水装置打地基。除了外观，什么都不做。

### 新增

- 物品「巨型水箱」：占 2 格宽 × 3 格高，使用 4 倍像素密度贴图（128×192）
- 物品「内胆」：占 1 格 × 1 格，使用 4 倍像素密度贴图（64×64）
- 进店后自动发放到后仓，每个存档只发一次（已有则跳过）

### 技术要点

- 贴图放在 `Textures/Items/` 下由游戏自动扫描加载，走的是官方模组贴图通道
- 像素密度按「图片素宽 ÷ (格数 × 16) × 100」换算，使高分贴图正好落在格子框内
- 占格形状为手写指定，不依赖图片透明度推导，避免高分辨率图被误判成更多格子

### 已知限制

- 物品暂不可交互：不能灌水、不能放进水培机或净水机
- 美术为占位版本，细节将在正式版重画
- 尚未接入电话订购与服务解锁

### 验证方式

进店后查看后仓，确认两件物品的外观清晰度与占格是否符合 2×3 与 1×1。

## 0.2.0 — 2026-11-20

容器骨架（P1）：主池能真正装水，8 个内胆槽可以扩容，溢出与回补两条规则跑通。

### 新增

- 主池「巨型水箱」：容量 1,900,000 ml（1.9 吨），占 2×3 格，内置 8 个内胆槽
- 「水箱内胆」：容量同为 1.9 吨，占 1×1 格，可插入主池扩容，也可单独当水瓶使用
- 溢出规则：主池装满后继续灌水，多余的水会自动流进空内胆
- 回补规则：主池低于 90% 时，自动从内胆抽水补满（约每 0.25 秒检查一次）
- 水位剪影：11 档水位显示（0% 到 100%），档位图未就绪时回退到单张图
- 悬停提示：显示精确到毫升的水量、水质档位与内胆数量

### 技术要点

- 装水、水质、净化、水培全部走原版容器逻辑，没有改写任何水质计算
- 主池与内胆标记为「不可转售」，任何商人都不会收购
- 两个运行期补丁延后到游戏载入完成后安装，避开本地化初始化窗口

### 修复

- 读档后图标变问号：存档只保存贴图路径、不保存「使用模组贴图」标记，现补读档回调重新挂载并按当时水位重贴图
- 内胆成堆时灌水被静默拒绝并丢水：现在跳过成堆内胆，并在溢出未灌完时说明原因（无内胆 / 内胆成堆 / 内胆已满）
- 主池本身被堆叠时跳过回补与换图，避免在一堆上改写「整件绝对量」的水位

### 兼容性

- 对应游戏版本：Probably Stolen 1.0（Mono）
- 与 ItemStacking、ContainerManager 无交集（本 mod 不碰堆叠与网格）

### 已知限制

- 电话订购与服务解锁在 0.3.0
- 内胆销毁主池时会一并消失，请勿把装满水的主池丢进垃圾桶
