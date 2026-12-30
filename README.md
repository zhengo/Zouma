![若合出品 · 走马 ZOUMA](brand/banner.png)

# 走马 ZOUMA · 智能零件库与快速装配

在法兰上放好第一颗螺钉，选中心孔作轴，就能沿圆周排齐其余几颗。走马把选型、预览、定位和阵列放在一个 Windows 面板里，在 CATIA V5 与 SOLIDWORKS 之间切换时也能沿用同一套操作。适合反复放置标准件、维护常用外采件的设计师和团队。

**[下载走马 0.10 免安装版](https://github.com/zhengo/Zouma/releases/download/v0.10.0/Zouma010.zip)**　·　[发行记录与校验值](https://github.com/zhengo/Zouma/releases/tag/v0.10.0)　·　[CATIA V5 图文教程](manual/CATIA.md)　·　[SOLIDWORKS 图文教程](manual/SOLIDWORKS.md)

> **准备直接使用？** 请下载 Releases 中的 `Zouma010.zip`。GitHub 的 “Code → Download ZIP” 提供源码，需要自己编译。允许个人及企业免费使用，禁止销售软件本身。详见 [许可](LICENSE)。

**[下载 0.11 Fix 3 预发布版](https://github.com/zhengo/Zouma/releases/download/v0.11.0-preview.i18n.fix3/Zouma011BilingualFix3.zip)**　·　[更新说明与校验值](https://github.com/zhengo/Zouma/releases/tag/v0.11.0-preview.i18n.fix3)　·　[预览版源码](https://github.com/zhengo/Zouma/tree/v0.11.0-preview.i18n.fix3)

**当前正式版 0.10** 支持按孔放置、坐标插入、圆周和直线阵列，新增 GitHub 更新提醒。另可查看 [0.11 功能预览](#011-功能预览)，了解批量识孔、保留位置换规格和 BOM 导出。

## 0.10 版本提醒与升级

在「设置 → 版本更新」点「检查更新」，或保留默认勾选的启动提醒。自动检查每 24 小时最多一次，仅向 GitHub 查询最新正式版，网络请求包含 IP 和客户端版本，不上传模型、图纸、库或账号。取消勾选后本版会记住选择，不再自动查询。手动检查不受限制。

有新版时小窗口顶部出现提示。点击可进入该版本的 GitHub 发行页，阅读变更后自行决定是否下载 ZIP。选择「稍后」或不下载都可以继续用原版。网络不可用时自动检查静默结束。不会自动安装、执行下载文件、修改 CAD 或覆盖本地数据。

将新版本完整解压到独立目录。需要迁移时，在旧版「库管理」导出 .v5lib，再用新版导入。保留旧程序、已生成的零件和校验记录，按平台教程重新绑定工具栏。各版偏好独立。0.9 用户需要手动下载本次更新。

![版本更新设置](docs/updates.png)

## 第一次连接

1. 在 Windows 上安装 .NET Framework 4.8。将发行包完整解压到长期可写的位置。保留 `CAD` 子目录。
2. 打开对应 CAD，先在空文件夹里新建并保存一个测试装配。用 SOLIDWORKS 时，先确认默认零件模板可用。
3. 双击 `Zouma.exe`。选左上角的平台，点「连接文档」。看到上方显示目标模型标题后再继续。工具栏按钮是可选项。
4. 在「坐标插入」中选内六角圆柱头螺钉 M6 × 20，数量 1，X、Y、Z 均填 0。点「插入零件」，核对文档和路径，确认后检查装配树，手动保存。

| 你在用哪个平台 | 配置工具栏 | 装配内 | 零件内 |
|---|---|---|---|
| [CATIA V5](manual/CATIA.md) | 将 `Zouma010.CATScript` 写入目录宏库，再拖到工具栏 | CATProduct 顶层实例 | CATPart 无链接显式体积，需 GSO |
| [SOLIDWORKS](manual/SOLIDWORKS.md) | 使用随包 SWP，方法 `Zouma091.main` | SLDASM 顶层实例 | SLDPRT 独立导入实体 |

两份教程都包含逐步操作、成功标志、按钮绑定和排错。解压后的 `manual` 文件夹也提供离线 HTML 教程。程序和宏未签名，请遵循单位安全策略。

## 0.10 实例 · 六孔法兰，先放一颗再阵列

在法兰上选一个外围孔的内壁，点「读取孔轴」。再单选螺钉头贴合的端面，点「读取安装面」。检查朝向，确认插入。接着选择刚插入的实例作为原件，选法兰中心孔作为阵列轴，整圈总数填 **6**。只有首件时再补 **5** 件，等分角 **60°**。

| 按孔放置 | 圆周阵列 | 双向直线阵列 |
|---|---|---|
| ![快速装配](docs/quick.png) | ![整圈总数含原件](docs/array.png) | ![两个方向分别设置](docs/grid.png) |

整圈与直线阵列都可用于零件和装配。数量包含原件，合计最多 100 件。结果为独立定位的几何或实例，不自动建立配合或关联阵列。写入前检查已有位置，写入后自行核对干涉。

## 0.11 功能预览

**0.11 Fix 3 已开放试用。** 下载上方预发布 ZIP，完整解压到固定位置。退出旧版走马，再运行新目录中的 Zouma.exe。0.11 各预览版共用个人库和偏好。建议先在模型副本试用。启动更新提醒仍只检查正式版。

- **零件与总成分开显示**。两种 CAD 的零件文档保留按孔放置、坐标插入、批量识孔、圆周和直线阵列。连接总成后再显示换规格与 BOM。
- **CATIA 先点命令再选几何**。点「选孔轴」或「选安装面」，再到 CATIA 点相应几何。勾选「读取已有选择」可沿用原流程。坐标页增加「选取点」。
- **CATPart 原生参数阵列**。圆周及单向、双向直线阵列与原件保存在同一几何集。B31 独立试件保存重开后，整圈 6 改 4 自动变成 90°，直线间距可改。部分位置已占用时只补同组独立副本。真实鼠标后选、多选确认与 Esc 取消仍待复核。
- **CATIA 一键添加宏**。打开一个 CATIA 会话，点「设置 → CAD 入口 → 一键添加宏」。看到「已添加到宏库」后可按 Alt+F8 运行。首次放置工具栏按钮时，在「工具 → 自定义 → 命令 → 宏」里拖出 Zouma011.CATScript。已在 B31 隔离会话验证空库注册、已有库追加、重复点击和重启保留。未实测 R18 和手动拖放。
- **简体中文与 English**。在「设置 → 语言 / Language」切换，退出并重开走马。默认跟随 Windows 显示语言。
- **SOLIDWORKS** 继续使用随包的 Zouma011.swp。Fix 3 的 SOLIDWORKS 面板通过模拟测试，实机装配尚未复测。

[Fix 3 的 CATIA 图文步骤](https://github.com/zhengo/Zouma/blob/v0.11.0-preview.i18n.fix3/manual/CATIA.md) · [SOLIDWORKS 图文步骤](https://github.com/zhengo/Zouma/blob/v0.11.0-preview.i18n.fix3/manual/SOLIDWORKS.md) · [语言 / Language](https://github.com/zhengo/Zouma/blob/v0.11.0-preview.i18n.fix3/manual/Language.md)

### 0.11 基础预览版的装配实测

在 CATIA V5-6R2021 B31 和 SOLIDWORKS 2025 SP1.1 上，我们用同一个六孔法兰案例验证了三个操作。

| 小面板工具 | 怎么用 | 法兰实测结果 |
|---|---|---|
| 批量识孔 | 选安装面扫描，按孔径筛选，也可手动多选孔壁 | 选中 6 个 Ø6.6 mm 安装孔，一次放入 6 颗 M6×20 螺钉 |
| 换规格 | 在装配树选一个顶层零件实例，读取原件后选择新规格 | 将其中 1 颗换成 M6×30，保留原点和方向，其余 5 颗保持不变 |
| BOM 明细 | 选择仅统计顶层或展开子装配，核对数量与重量，导出 CSV | 法兰 1 件、M6×20 螺钉 5 件、M6×30 螺钉 1 件 |

CATIA 扫描可能把外圆和凸台列为候选，插入前请核对孔径与坐标。换规格后仍需检查配合和约束。BOM 会将未知单重留空，重量合计只统计已知项。复杂配合、嵌套装配和 CATIA R18 仍待验证。

## 零件库与团队共享

![库管理与参数预览](docs/desk.png)

- **11 个内置系列、83 个基础规格**。圆柱头内六角螺钉及平弹垫组合、两类沉头螺钉、螺母、圆柱销、平键、深沟球轴承、轴封、夹紧环和工业铝型材。试搜 `M8x35`、`6204` 或 `40x40x750`。
- **材料与单重**。可调整材料、密度或厂家单重。估算结果用于选型，不能代替详细模型的质量分析。
- **项目文件**。默认在已保存的总成旁生成并复用零件，另在程序旁的「标准件库」按平台、类别、系列登记。请保留原文件和校验记录。
- **个人库**。在「库管理」新增、派生或附加原生零件。用 `.v5lib` 离线共享。导出包可能包含 Windows 作者名和附件，请先核对。当前没有公网账号同步。
- **AI 辅助**。需本机 Codex 和 ChatGPT 登录。可发送获准使用的 PNG 或 JPG 尺寸图，获取基础拉伸截面草稿。请预览、复核再入库。常规装配不需要 AI。

[完整使用说明](manual/使用说明.md)　·　[几何简化与标准来源](manual/CATIA参考.md)　·　[产品宣传页文件](docs/index.html)　·　[品牌素材](brand/README.md)

## 0.10 验证范围

本版通过离线界面、模拟写入、规格、阵列、旧库导入和宏文件测试。本版复用 0.9 的宏内容。0.9 在 SOLIDWORKS 2025 SP1.1 独立空会话中运行 SWP，验证了模块名及启动参数。未在用户工作模型上试写。本版尚未完成两平台端到端的实机插入回归，CATIA R18 兼容性待实测。标准件与宣传插图均用于示意，生产前请按实际标准及供应商资料复核。

## 本地构建

Windows、PowerShell 7、.NET SDK（含 Roslyn）和 .NET Framework 4.8 Developer Pack。构建不要求 CAA 或 CAD 开发包。

```powershell
./build.ps1
./build.ps1 -Tests
Push-Location tests
try {
    $job = Start-Process .\Suite.exe -ArgumentList '--check' -PassThru -Wait
    Get-Content checks.log
    if ($job.ExitCode) { throw 'Checks failed' }
} finally { Pop-Location }
./pack.ps1
```

运行 `app/Zouma.exe`。离线检查使用临时目录和模拟宿主。早期库包为本地可选测试数据，未随源码分发。打包脚本只在新目录创建发行包，不覆盖已有版本。SOLIDWORKS 宏源文件为 `src/Zouma010.swb`，同名 SWP 由 SOLIDWORKS 宏编辑器转换。更新时请在隔离目录重新转换并核对方法名。[版本说明](版本说明.md)

## 使用许可与反馈

本项目采用[走马软件许可协议 1.0](LICENSE)，源码公开。可以学习、修改、免费再分发、在企业中使用和接单设计。不得销售软件或修改版，也不得以收费下载、激活、捆绑或托管等方式变相销售。署名和品牌规则见许可全文。

欢迎在 [Issues](https://github.com/zhengo/Zouma/issues) 提交脱敏的复现步骤、版本及建议。请勿公开客户模型、图纸、账号或本机路径。

若合 RUOHE 出品　·　一推即合，万件随行。

<details>
<summary>项目分享图</summary>

![走马项目分享图](docs/project-cover.png)

</details>
