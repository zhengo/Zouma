# 走马 ZOUMA 0.11 · CATIA V5 参考

本页保留历版几何简化、标准来源与插入边界。当前入口和保存设置见 [使用说明](使用说明.md)。无需 CAA，CATIA B31 有历史验证记录。R18 及其他版本需在目标机复核。

## 插入规则

- **CATProduct** 在根节点插入共享文件的实例。数量 1–100，首件坐标相对根绝对坐标，沿 +X 等间距排布。生成的零件及校验文件应保留在稳定位置。原引用不自动迁移。给同事交付工程时同时打包 CATIA 引用文件，单独导出库包不包含项目装配。
- **CATPart** 参数件在目标文档内临时构建完整实体，定位后生成无链接的显式体积 HybridShapeVolumeExplicit。在「走马标准件」下按安装对象和规格分组，多个位置各一个体积。临时实体会被移除，随后核对数量、类型、体积、表面积与重心。只有外采 CATPart 附件需要通过剪贴板一次性传入主实体。操作会清空选择。需要创成式外形设计体积功能及相应 GSO 许可。不支持时应检查许可，程序不会转成普通 Body。当外采文件包含多个实体时，仅提取主实体。
- **单独生成** 仅在输出目录生成或复用 CATPart。已有同名文件校验不一致时会停止。请另存个人修改版，避免手动覆盖共享零件。操作失败时会尝试撤回本次新增内容，请检查树再保存。
- **命名** 文件主名采用标准或系列代号、规格、R 和 10 位内容摘要，只含英文字母和数字。示例 GB70P1M6X20R49D383DF4A.CATPart。新建参数件的 PartNumber 保留中文、尺寸和参考标准。外部模型使用规范文件名副本，保留文件内部原始零件号。标准信息用于识别，未提供完整的材料、性能等级、配合公差及表面处理代号。

## 团队库与 AI

点击「存入我的库」保存选型。点「新增」或「查看条目 / 派生新版本」编辑中文参数表。每层由一段沿 +Z 的轮廓拉伸组成，x、y 为中心，z 为独立起点。可加圆、矩形、正六角、圆头长条和中心孔。保持分层合理接触，避免自交。点击校验并预览，再保存新版本。校验只检查数据与范围，是否能生成实体还取决于内核。

附加独立 CATPart 时，用外形尺寸作为预览，真实插入使用附件。仅选无外部依赖的可信文件，单件不超过 64 MiB。图纸、供应商型号、简化依据可写在来源字段。附件不支持反向参数化。

导出为 .v5lib，包含我的库全部条目、来源、Windows 作者名和库内原始附件。导入前会统计新增与重复，同代号不同几何以版本区分。包内最多 2000 条、清单 4 MiB、附件合计 256 MiB。Windows 账户用于本机隔离，作者字段可编辑，不提供身份认证或审批。公网同步及团队权限待开发。

「AI 建模」通过本机官方 Codex App Server 连接 ChatGPT。找不到时可指定官方 codex.exe。需要已登录的 ChatGPT 账号、网络与额度。发送前检查问题、参数与附图的分享权限。窗口内连续对话，关闭或停止会断开会话。不要上传保密图纸。已请求只读会话，客户端不执行返回的代码。工具隔离与真实在线生成尚未完整验证。没有 Codex 时可复制提问，将外部返回的 JSON 对象粘贴到「表单 / JSON」，校验预览后保存。AI 只接受基础截面数据，复杂采购件优先附加厂家模型。

## 尺寸与功能边界

- 内六角圆柱头 M2、M2.5、M3、M4、M5、M6、M8、M10 按 [GB/T 70.1-2008](https://openstd.samr.gov.cn/bzgk/std/newGbInfo?hcno=AA481BA038B2F9CE68879E6B087F4F73) 系列。平弹垫组合为同一零件，平垫及压平弹垫为参考环。原点在头下，螺杆指向 −Z。
- 内六角沉头参考 [GB/T 70.3-2023 尺寸表](https://www.globalfastener.com/standards/detail.php?sid=MjQ4NDY%3D)。梅花沉头参考 [GB/T 2673.1-2025](https://openstd.samr.gov.cn/bzgk/std/newGbInfo?hcno=9EA5472E7902A3BA4E13AB704BDC606F) 与[尺寸手册](https://www.kidrd.com/fastener-handbook/)。总长含头，原点在头顶。驱动槽、过渡、螺纹为简化表达。
- [六角螺母](https://openstd.samr.gov.cn/bzgk/std/newGbInfo?hcno=BDDE5AF77AC2FBC2D194289F10C69A4B)、[圆柱销](https://openstd.samr.gov.cn/bzgk/std/newGbInfo?hcno=A232516C9A38BDB5380B71213BD276C5)、[普通平键](https://openstd.samr.gov.cn/bzgk/std/newGbInfo?hcno=AF989792A444C725A4F3FFB90F183772)、[深沟球轴承](https://openstd.samr.gov.cn/bzgk/std/newGbInfo?hcno=E58A2862B90502BB3A7EF18F835504BD) 选取常用系列。轴承以外径、孔径和宽度表示。
- 轴封、轴用卡箍、铝型材按参考外形布置，缺少密封唇、锁紧件、精确槽型及内部筋板。允许输入非优选长度。不能据此认定符合标准或可直接采购、加工。
- CATIA 接口依据见 [HybridShapeFactory](https://catiadesign.org/_doc/V5Automation/generated/interfaces/GSMInterfaces/interface_HybridShapeFactory_27734.htm) 和 [工具栏宏](https://catiadesign.org/_doc/V5Automation/online/CAAScdInfUseCases/CAAInfAddingMacroInToolbar.htm)。对话接口见 [Codex App Server](https://developers.openai.com/codex/app-server/)。


小规格参考 [GB/T 70.1 尺寸表](https://m.wqjgj.cn/product/luoding/neiliujiao/2479.html) 和[垫圈尺寸表](https://www.kidrd.com/fastener-handbook/)。M2、M2.5 头径分别为 3.8、4.5 mm，内六角对边分别为 1.5、2 mm。螺纹、倒角和弹垫开口按选型用途简化，具体以采购图纸为准。
