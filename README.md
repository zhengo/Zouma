![若合出品 · 走马 ZOUMA](brand/banner.png)

# 走马 ZOUMA · 智能零件库与快速装配

在 CATIA V5 与 SOLIDWORKS 之间切换，用同一个 Windows 小面板选型、预览、定位和阵列。适合需要反复放置标准件、维护常用外采件的机械设计师和设计团队。

**[查看已发布的正式版](https://github.com/zhengo/Zouma/releases)**　·　[发行记录与校验值](https://github.com/zhengo/Zouma/releases)　·　[CATIA V5 图文教程](manual/CATIA.md)　·　[SOLIDWORKS 图文教程](manual/SOLIDWORKS.md)

> **[下载 Windows 0.11 Fix 2 预发布版](https://github.com/zhengo/Zouma/releases/download/v0.11.0-preview.i18n.fix2/Zouma011BilingualFix2.zip)** · [发行记录与校验值](https://github.com/zhengo/Zouma/releases/tag/v0.11.0-preview.i18n.fix2)。建议在模型副本试用。0.10 仍是正式版。GitHub 的 “Code → Download ZIP” 提供源码，需要自己编译。允许个人及企业免费使用，禁止销售软件本身。详见 [许可](LICENSE)。

## Fix 2 · 一键添加 CATIA 宏

先退出旧版走马，打开一个 CATIA 会话，再启动解压后的 Zouma.exe。点「设置 → CAD 入口 → 一键添加宏」。看到「已添加到宏库」后，按 Alt+F8 可运行 Zouma011.CATScript。需要工具栏按钮时，首次在 CATIA 的「工具 → 自定义 → 命令 → 宏」中将它拖到工具栏。

在 B31 隔离会话验证了空库添加、已有库追加、重复点击和重启保留。仅显示「文件已就绪」时，按[CATIA 设置说明](manual/CATIA.md)核对目录。R18 和工具栏拖放尚未实测。0.11 各预览版共用个人库和偏好。

## 双语预览 / Bilingual preview

[切换语言 / Change language](manual/Language.md) · 设置 → 语言 / Language，选择后重启走马。Windows 显示语言为中文时默认简体中文，其他语言默认英文。

界面资源在 src/Strings.tsv，随程序嵌入。每行依次为资源键、简体中文和英文，列用制表符分割。格式化占位符在每种语言中应一一对应。新语种需在 Ui.cs 增加选项、显示名与显示语言映射。显示翻译只用于控件。CAD 名称、目录、属性与索引不依赖界面资源。

运行 ./build.ps1 -Tests 后可执行 ./tests/Language.ps1。该脚本在独立实例中走默认、/panel、/swpanel 入口，使用模拟 CAD 和临时配置。

## 小面板新增三个工具

| 批量识孔 | 换规格 | BOM 明细 |
|---|---|---|
| ![筛选孔径](docs/holes.png) | ![保留位置](docs/swap.png) | ![导出数量与重量](docs/bom.png) |
| 扫描平面或多选孔，按孔径筛选后放置 | 选顶层实例，保留原点和方向，核对约束 | 按顶层或展开子装配统计，导出 CSV |

详见[六孔法兰练习](manual/使用说明.md)。首次试用请在副本操作。

## 版本提醒与升级

在「设置 → 版本更新」点「检查更新」，或保留默认勾选的启动提醒。自动检查每 24 小时最多一次，仅向 GitHub 查询最新正式版，网络请求包含 IP 和客户端版本，不上传模型、图纸、库或账号。取消勾选后本版会记住选择，不再自动查询。手动检查不受限制。

有新版时小窗口顶部出现提示。点击可进入该版本的 GitHub 发行页，阅读变更后自行决定是否下载 ZIP。选择「稍后」或不下载都可以继续用原版。网络不可用时自动检查静默结束。不会自动安装、执行下载文件、修改 CAD 或覆盖本地数据。

将新版本完整解压到独立目录。需要迁移时，在旧版「库管理」导出 .v5lib，再用新版导入。保留旧程序、已生成的零件和校验记录，按平台教程重新绑定工具栏。各版偏好独立。0.9 及更早版本需手动获取升级包。

![版本更新设置](docs/updates.png)

## 第一次连接

1. 在 Windows 上安装 .NET Framework 4.8。将发行包完整解压到长期可写的位置。保留 `CAD` 子目录。
2. 打开对应 CAD，先在空文件夹里新建并保存一个测试装配。用 SOLIDWORKS 时，先确认默认零件模板可用。
3. 双击 `Zouma.exe`。选左上角的平台，点「连接文档」。看到上方显示目标模型标题后再继续。工具栏按钮是可选项。
4. 在「坐标插入」中选内六角圆柱头螺钉 M6 × 20，数量 1，X、Y、Z 均填 0。点「插入零件」，核对文档和路径，确认后检查装配树，手动保存。

| 你在用哪个平台 | 配置工具栏 | 装配内 | 零件内 |
|---|---|---|---|
| [CATIA V5](manual/CATIA.md) | 点「一键添加宏」，首次将 `Zouma011.CATScript` 拖到工具栏 | CATProduct 顶层实例 | CATPart 无链接显式体积，需 GSO |
| [SOLIDWORKS](manual/SOLIDWORKS.md) | 使用随包 SWP，方法 `Zouma091.main` | SLDASM 顶层实例 | SLDPRT 独立导入实体 |

两份教程都包含逐步操作、成功标志、按钮绑定和排错。解压后的 `manual` 文件夹也提供离线 HTML 教程。程序和宏未签名，请遵循单位安全策略。

## 实例 · 六孔法兰，只放第一颗

在法兰上选一个外围孔的内壁，点「读取孔轴」。再单选螺钉头贴合的端面，点「读取安装面」。检查朝向，确认插入。接着选择刚插入的实例作为原件，选法兰中心孔作为阵列轴，整圈总数填 **6**。只有首件时再补 **5** 件，等分角 **60°**。

| 按孔放置 | 圆周阵列 | 双向直线阵列 |
|---|---|---|
| ![快速装配](docs/quick.png) | ![整圈总数含原件](docs/array.png) | ![两个方向分别设置](docs/grid.png) |

整圈与直线阵列都可用于零件和装配。数量包含原件，合计最多 100 件。结果为独立定位的几何或实例，不自动建立配合或关联阵列。写入前检查已有位置，写入后自行核对干涉。

## 零件库与团队共享

![库管理与参数预览](docs/desk.png)

- **11 个内置系列、83 个基础规格**。圆柱头内六角螺钉及平弹垫组合、两类沉头螺钉、螺母、圆柱销、平键、深沟球轴承、轴封、夹紧环和工业铝型材。试搜 `M8x35`、`6204` 或 `40x40x750`。
- **材料与单重**。可调整材料、密度或厂家单重。估算结果用于选型，不能代替详细模型的质量分析。
- **项目文件**。默认在已保存的总成旁生成并复用零件，另在程序旁的「标准件库」按平台、类别、系列登记。请保留原文件和校验记录。
- **个人库**。在「库管理」新增、派生或附加原生零件。用 `.v5lib` 离线共享。导出包可能包含 Windows 作者名和附件，请先核对。当前没有公网账号同步。
- **AI 辅助**。需本机 Codex 和 ChatGPT 登录。可发送获准使用的 PNG 或 JPG 尺寸图，获取基础拉伸截面草稿。请预览、复核再入库。常规装配不需要 AI。

[完整使用说明](manual/使用说明.md)　·　[几何简化与标准来源](manual/CATIA参考.md)　·　[产品宣传页文件](docs/index.html)　·　[品牌素材](brand/README.md)

## 验证范围

在独立的 CATIA V5-6R2021 B31 与 SOLIDWORKS 2025 SP1.1 空会话上验证了旋转平移后的六孔法兰、插入、重复位置检查、单个实例替换、BOM 及零件内两处几何。界面截图来自模拟数据。未写入日常工作模型。复杂配合、嵌套子装配、旧版 R18 及全部外采模型仍需实测。标准件与宣传插图均用于示意，生产前请按实际标准及供应商资料复核。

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

运行 `app/Zouma.exe`。离线检查使用临时目录和模拟宿主。早期库包为本地可选测试数据，未随源码分发。打包脚本只在新目录创建发行包，不覆盖已有版本。SOLIDWORKS 宏源文件为 `src/Zouma011.swb`，同名 SWP 由 SOLIDWORKS 宏编辑器转换。更新时请在隔离目录重新转换并核对方法名。[版本说明](版本说明.md)

## 使用许可与反馈

本项目采用[走马软件许可协议 1.0](LICENSE)，源码公开。可以学习、修改、免费再分发、在企业中使用和接单设计。不得销售软件或修改版，也不得以收费下载、激活、捆绑或托管等方式变相销售。署名和品牌规则见许可全文。

欢迎在 [Issues](https://github.com/zhengo/Zouma/issues) 提交脱敏的复现步骤、版本及建议。请勿公开客户模型、图纸、账号或本机路径。

若合 RUOHE 出品　·　一推即合，万件随行。
