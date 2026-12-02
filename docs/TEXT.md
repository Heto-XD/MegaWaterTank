# MegaWaterTank 文本契约

> **适用期限**：长期有效
> **最后核对**：2026-12-01
> **本仓体检**：`pwsh -File scripts\text-check.ps1`（`-Fix` 修 BOM/换行；`-Json` 机器可读）
> 通用规则：`.dsh\skills\text-management\SKILL.md`

## 1. 交付类文件

| 文件 | 版本位 | 随包部署 |
|---|---|---|
| `manifest.xml` | `<ModVersion>` **权威源** | ✓ |
| `PlayerReadme.md` | 头部「版本：x.y.z」 | ✓ |
| `PlayerReadme.en.md` | 头部「Version: x.y.z」 | ✓ |
| `CHANGELOG.md` | 顶部最新行 | ✓ |
| `README.md` | 头部 | ✗ |
| `release.profile.json` | 版本字段 | ✗ |
| `workshop\description.bbcode` | 描述首行（中英两段头） | ✗ |
| `src\Core\Ids.cs` | `Version` 代码常量 | ✗ |

**本仓 7 处版本位**：`manifest.xml` `<ModVersion>`（权威源）、`src\Core\Ids.cs` 代码常量 `Version`、`PlayerReadme.md` 头部、`PlayerReadme.en.md` 头部、`README.md` 头部、`release.profile.json` 版本字段、`workshop\description.bbcode` 首行（中英两段头）。
缺：BuildInfo.cs（本仓无此文件，不影响发布，但别误以为该改）。

改版本一律在**仓根**执行 `pwsh -File tools\Set-ModVersion.ps1 -Mod MegaWaterTank -Version x.y.z -Apply`，禁止手改。

## 2. docs 目录（3 个文件）

| 文件 | 用途 |
|---|---|
| `PLAN.md` | 跨窗口接手的计划头三行 |
| `TEXT.md` | 本仓文本契约 |
| `审计-异常与性能-20261201.md` | MegaWaterTank 静态审计与 P0 交易修复记录 |

新增 docs 仍按 `text-management` skill 的 `lifecycle.md` 判「该不该新建」。

## 3. 本仓特有规则

- 中文 `PlayerReadme` 禁止：类名 / `HarmonyPatch` / `0x` 地址 / 指向 docs 子目录的仓内相对路径（部署后必然断掉）。
- 交付类文档必须 UTF-8 带 BOM；新增文件先跑 `scripts\text-check.ps1`。

## 4. 存量问题（已在 `tools\text` 目录的基线文件内，不阻断）

本仓当前有 **5** 条已记录存量（BOM / 断链 / 换行等）。修好一条就从基线条里删掉，让它回到门禁。

> 基线命令：`pwsh -File tools\text\check-text.ps1 -WriteBaseline`（会重写整份基线，慎用）
