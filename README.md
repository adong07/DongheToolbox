# donghe · 东禾工具箱 · Windows x64

![Version](https://img.shields.io/badge/version-v1.7.0-088574?style=flat-square)
![Platform](https://img.shields.io/badge/platform-Windows%2010%2F11%20x64-2574d4?style=flat-square)
![Tests](https://img.shields.io/badge/tests-200%2F200%20passing-12b89a?style=flat-square)
![QQ](https://img.shields.io/badge/QQ%20%E4%BA%A4%E6%B5%81-201880645-5f55d6?style=flat-square)

> **一站式开源免费 Android 刷机与「AI 智能自救砖」工作台** —— 集成 **AI 智能自救砖**、**高通 9008 / 联发科 MTK 深度提取与字库备份**、**ADB Shell 流式提取**、**独立彩色 CMD**、**全品牌 OTA 镜像解包**与**多品牌官方 BL 解锁**。

公开版本名为 `donghe`，Windows 内部版本为 `1.7.0`。开箱即用，Release 压缩包已内附 Google 官方 Android 平台工具（ADB / Fastboot）、高通 9008 底层提取与字库备份工具（`edl-ng` 1.6.0 + 23 品牌 466 套高通机型/处理器引导资源包）、联发科 MTK 底层提取与字库备份工具（`Penumbra / Antumbra` 2.0.0 + 6 品牌 80 套联发科机型/处理器 DA 资源包）、全品牌 OTA 镜像解包工具（`payload-dumper-go` 2.1.0）以及独立彩色 CMD 命令行，解压即可离线使用，无需来回切换多个工具。

- **QQ 联系交流**：`201880645`
- **温馨提示**：不会使用工具箱？可在闲鱼搜索「东禾OoO」下单。首页可以复制昵称。请勿透露密码、验证码、恢复密钥或交出账号。工具箱不会代你联系或下单。

---

## 核心特色：AI 智能自救砖

手机卡开机动画、OTA 更新中断、刷错 `boot.img` / `init_boot.img` 进不了系统？无需提前在正常系统开启 USB 调试，打开 **「智能救砖」** 即可按步骤自救：

1. **免调试连接与自动识别**：直接识别 Fastboot、原厂 Recovery 与 Sideload 状态，自动匹配内置 1,329 条小米/红米/一加官方固件索引与 1,286 条线刷包记录。
2. **本地规则 + AI 大模型双引擎诊断**：支持离线本地规则诊断，也支持接入 **DeepSeek**、本机 **Ollama** 或任意 OpenAI 兼容接口进行故障分析与修复路线建议。
3. **严格安全防呆校验**：AI 仅负责诊断与建议，绝不直接下发命令；所有写入均由工具箱独立核实设备代号、地区分支、当前槽位与防回滚条件，并支持从官方线刷包流式仅提取 `boot` / `init_boot` 恢复，优先保住个人数据。
4. **底层端口监测与提取**：自动监测高通 9008 (`05C6:9008`)、联发科 BROM/PreLoader (`0E8D:0003`/`2000`)、紫光展锐 SPD (`1782:4D00`) 端口，并可在「深度提取」中直接按 LUN 分组读取 GPT 与一键字库备份。

## 界面预览

| 首页工作台（浅色） | AI 智能自救砖 |
| :---: | :---: |
| ![首页](docs/preview/home.png) | ![AI智能自救砖](docs/preview/rescue.png) |
| **高通 9008 深度提取 & 字库备份** | **CMD 命令台 & 独立彩色命令行** |
| ![高通9008](docs/preview/deep-qcom.png) | ![CMD命令台](docs/preview/desk.png) |
| **全品牌 OTA / payload.bin 镜像解包** | **多品牌官方 BL 解锁** |
| ![镜像解包](docs/preview/hub-payload.png) | ![解锁BL](docs/preview/unlock.png) |

---

## 新功能速查

| 想做什么 | 从哪里开始 | 使用条件 |
| --- | --- | --- |
| 高通 9008 提取与字库备份 | 深度提取 → QC / 高通 9008 | 内置 `edl-ng 1.6.0`，支持读信息、读取设备 GPT 分区表、加载 `rawprogram*.xml`、批量回读分区、一键字库备份并自动生成 XML、自定义扇区回读、单分区/XML 刷入与重启。 |
| 联发科 MTK 提取与字库备份 | 深度提取 → MTK / 联发科 | 内置 `Penumbra / Antumbra 2.0.0`，支持 V5/V6 联发科机型读存储信息、读取 PGPT 分区表、自定义 DA/Preloader、批量回读、一键跳过 `userdata/super` 字库备份、偏移回读、单分区/Scatter 刷入与重启。 |
| ADB Shell 分区提取与字库备份 | 深度提取 → ADB Shell 提取与字库备份 | 适用于已 Root 系统或 TWRP / OrangeFox Recovery。一键扫描 `/dev/block/.../by-name` 与精确分区大小，支持一键勾选启动镜像或基带/字库关键分区，通过 `adb exec-out` 直接流式提取到电脑（不占手机空间），自动生成 SHA-256 备份清单。 |
| 独立彩色 CMD 命令行 | 顶部栏终端图标 / CMD 命令台 → 打开独立 CMD 窗口 / 双击目录内 `独立CMD命令行.cmd` | 自动配置 `adb`、`fastboot`、`payload-dumper-go`、`edl-ng`、`antumbra` 环境变量，附常用 ADB / Fastboot 速查表及 `[命令]` 提示符，支持直接拖入镜像。 |
| 联想 / 摩托罗拉 / 国产设备解锁 | 解锁 BL → 选择品牌 | 支持小米（官方 Mi Unlock）、一加（90 款精准 SKU）、联想/拯救者/小新（官方 ZUI `sn.img`）、摩托罗拉（`get_unlock_data` + 官方解锁码）、Pixel 及已通过官方深度测试 / OEM 许可的国产机型标准 Fastboot 解锁。 |
| 全品牌 OTA / `payload.bin` 提取镜像 | 工具中心 → 镜像解包 / Root 助手跳转 | 内置 `payload-dumper-go 2.1.0`，支持小米、一加、联想、摩托罗拉、OPPO、真我、努比亚、Pixel 等任意 A/B 完整包提取 `boot.img` / `init_boot.img` 并一键载入 Root 助手。 |
| 查高通 / 联发科 BL 状态、切槽、9008 | 设备工具 / 解锁 BL / CMD 命令台 | 一键查询 `fastboot oem device-info`（高通）与 `fastboot oem lks`（联发科），支持确认后切换 A/B 槽位或重启至 9008 (EDL)。 |
| 输入安全指令 | CMD 命令台 → 指令手册 | 使用已收录的 ADB 或 Fastboot 指令，每次一条。 |
| 查驱动、安装驱动 | 工具中心 → 驱动安装 | 离线扫描小米、一加、联想、摩托罗拉、OPPO、真我、vivo、努比亚/中兴、魅族、荣耀、展锐等 USB 接口。安装需管理员确认。 |
| USB 投屏、键鼠或录制 | 工具中心 → 投屏录制 | 系统能启动且已授权 USB 调试。默认只显示画面。 |
| 获取 APK | 工具中心 → 应用下载 | 可先下载到电脑。安装到手机需系统授权，安装前可核对摘要。 |
| 选管理器、查环境 | Root 助手 | 查询内核、系统、锁状态、架构和可见的已知包名。不能据此断定 Root 是否生效。 |
| 分享机器信息 | 右上角盾牌 → 隐私展示卡 | 只展示精简信息。只遮挡工具箱画面，不改变手机环境，也不会处理其他窗口和已有日志。 |
| 查资料 | 工具中心 → 社区与教程 | 系统浏览器打开原项目、酷安、萤火虫和厂商公开入口。部分页面可能要求账号或访问密码。 |

## 手机无法开机时，从这里开始

只接一台手机，打开「智能救砖 → 设备救援」。不需要事先连接过本工具，也不要求在正常系统里先开 USB 调试。首次识别取决于设备当前模式能提供的信息。优先保护数据，无法接受数据丢失时请在写入前停止。

| 手机当前状态 | 可以做什么 | 何时停止 |
| --- | --- | --- |
| Fastboot | 读取产品代号、可用的 SKU、版本、锁状态和槽位。按原销售地区确认分支。可选原厂 OTA 路径或同版启动镜像修复。 | 不能用 Recovery ZIP 当作 Fastboot 包。若已锁定，不写启动镜像。 |
| Recovery | 按设备开放程度读取 USB 枚举和系统属性。原厂菜单有 Apply update from ADB 才能通过标准 Sideload 传包。 | 没有该菜单或仅支持厂商助手时，改用厂商渠道。 |
| Sideload | 直接使用设备报告的代号，或沿用本次会话同一序列号的识别记录。不会调用 shell。 | 如果首次连接只返回序列号，先退回 Fastboot 或可识别的 Recovery。手填型号不授权刷写。 |
| 仅有 9008 或 MTK | 进入「智能救砖 → 9008 / MTK」，查看端口及驱动状态，按已知规格选处理器、机型和版本，导出维修报告。 | 端口不能确定具体机型。工具不发底层写入指令，深度刷写请联系授权维修。 |

代号 alioth 可对应红米 K40、POCO F3 或 Mi 11X。仅有代号时显示多条候选，不默认选择国行。部分一加国行设备会报告内部代号，例如 OP5551L1 对应 PGP110，需要同时核实包内目标和版本分支。

自动识别不足时，必须独立核实原机完整系统版本，例如查看之前保存的系统更新截图。不要照抄工具中显示的候选包版本。Android 大版本、Bootloader 版本和防回滚值不能代替原系统完整版本。人工记录无法由电脑完全验证，填错可能导致变砖。

### 只剩 Fastboot 且已明确刷错启动镜像

1. 选择小米或红米对应分支，选择「Fastboot · 恢复同版启动镜像」。内置 1,286 条小米系稳定版 TGZ 记录，其中 215 条国行。同一机型的线刷包和 OTA 可能版本不同。仅提供历史快照，不能据此判断最新版本。
2. 可先核对前 64 KiB。下载仅使用小米 CDN 的 HTTPS 直链，需另外预留至少 1.5 GiB。检查大小、归档目录与版本，1,020 条记录核对完整 MD5，其余核对文件名中的 10 位摘要前缀。之后计算本地 SHA-256。摘要只用于传输检查，不能代替独立的厂商签名验证。归档无法核实时会停止。
3. 工具流式读取 TGZ，只提取 images/boot.img、images/init_boot.img 中存在且结构符合的文件。不会运行压缩包内脚本。只有实机明确已解锁且处于 Bootloader、槽位和分区容量可核实时，才可选择曾经修改过的分区，独立核对原版本后预检。
4. 确认页面会显示原机序列号、命令、文件和 SHA-256。确认风险并输入指定文字后，仅恢复当前槽位的一个启动镜像。不会自动清除数据、换槽、回锁或刷写整机。多分区损坏、原版本不明、基带异常等问题不适用此流程。

### 端口检测与隐私

端口页使用 Windows 即插即用查询，识别 05C6:9008、0E8D:0003、0E8D:2000 等接口。开启自动检测时约每 2.2 秒刷新，短暂出现的接口可能错过。只保留本次会话最近 16 条出现记录。报告不自动包含设备实例串号，分享前仍需检查手填内容。端口检测独立于 Android 平台工具，无需安装 ADB。下拉菜单选择只用于记录，不能证明刷写兼容性。

程序图标由委托人提供的图片制作。分享前请确认有权分发该图标。

## 第一次启动

1. 完整解压 donghe-Windows-x64.zip。保留同目录的 DLL 和说明文件，双击「donghe.exe」。程序未做代码签名，建议从可信来源获取，先比对发布者单独提供的 SHA-256。无需关闭安全防护或用管理员权限运行工具箱。
2. 建议使用 Windows 10 或 11 x64、.NET Framework 4.8 及 Microsoft Edge WebView2 运行时。缺少 WebView2 时从 https://developer.microsoft.com/microsoft-edge/webview2/ 安装。不要单独下载来源不明的 DLL。
3. 打开「工具箱设置」。工具会优先使用手动选择的目录、用户缓存、同目录 platform-tools、Android SDK 目录或 PATH 里的 platform-tools。只使用可信安装路径。缺少时可阅读并接受 Google 条款后下载 Windows 平台工具 37.0.3，或自行指定同时含 adb.exe、fastboot.exe 的官方目录。
4. 用可靠的数据线直连 USB。正常开机时打开开发者选项中的 USB 调试并在手机上核对授权。进入 Bootloader 后，Windows 可能还需要单独的厂商驱动。「连接指南」和「资源中心」提供官方入口。
5. 在「设备工具」核对机型、代号、序列号和当前状态。在「文件与备份」导出重要目录。照片、图片、文档和下载目录是文件副本，不能代替联系人、聊天记录、二次验证或应用私有数据的备份。

## CMD 命令台

1. 打开指令手册，点击示例只会填入输入框。可先用 adb devices -l 或 fastboot devices 查看连接。按 Enter 执行，上下键翻阅最近 50 条输入。输出区保留最近 32 条记录，每条只读查询最多显示约 32,000 字符。导出的内容可能有序列号、应用列表和个人日志，请先检查。
2. 先选「本次指令文件」。指令可用 @file 或选中文件的准确名称，带空格的文件名要加双引号。不要粘贴绝对路径。发送文件用 adb push @file，目标为手机 Download 目录。安装单个 APK 用 adb install @file。重启、发送和安装都会单独确认。
3. 手动 OTA 使用 adb sideload @file，需独立取得官方 SHA-256，并满足下文的手动 OTA 条件。启动镜像支持 fastboot flash boot @file 和 fastboot flash init_boot @file。先选择恢复原件或使用本机修补镜像。只对已明确解锁且可核实目标的设备开放，写入前核对当前槽位、完整命令、设备及文件摘要。
4. 命令台只解析支持的 Android 指令，不会运行 Windows 命令行、任意 shell、脚本、管道、批量操作或擦除分区。所有刷写都走预检和单次确认。取消后请重新预检。若输出报错，请先停止并检查手机状态。

## 驱动、投屏与应用下载

- 先在实际连接模式下点「扫描驱动」。错误码 28 提示缺少驱动。小米、Redmi 和 POCO 可选小米官方包的 Windows 10 WinUSB 驱动，程序只提取驱动文件。Google USB Driver r13 用于匹配的 Google 设备。一加、OPPO、vivo 等请按「更多品牌」中的厂商资料选驱动。
- 一键安装会核对下载内容、提示管理员确认，并调用系统 PnPUtil 添加驱动包。Windows 决定实际匹配和优先级。流程结束后重新连接手机，切到目标模式再次扫描。不要关闭驱动签名验证。两种驱动均不能代替授权维修所需的 9008 或 MTK 工具。
- 投屏使用 scrcpy 5.2。按需勾选控制、音频、录制，首次启动会下载核验并向手机发送临时服务。避免展示密码、验证码和通知。关闭投屏窗口后在 exports 查看 MKV。手机系统或厂商限制可能导致控制、音频或部分画面不可用。
- 应用下载包括 Magisk 31.1、KernelSU 3.3.2、KernelSU Next 3.4.2、APatch 11307、Shizuku 13.6.0 和 LibChecker 2.5.5.1。只在你确认后下载固定版本，未捆绑这些安装包。每次使用时按内置大小和 SHA-256 校验。校验不符时停止，请核实来源和缓存。摘要能识别文件变化，不能证明安全、兼容性或开发者身份。
- 社区链接仅供查阅。不要在陌生站点输入密码或运行未知脚本、模块、驱动。程序不自动导入第三方模块，不隐藏 Root，也不绕过完整性检测或厂商授权。

## 直接支持的操作

- 自动检测 ADB、未授权、离线、Recovery、Sideload、Fastboot 等状态。可在设置里关闭 5 秒轮询。多台设备可切换查看，执行解锁或刷写前只留一台 USB 真机。
- 在已授权的 ADB 连接中查看电池、屏幕、存储、第三方应用，打开应用详情，安装单个 APK，发送文件，截图，导出最近 500 行日志，或请求重启到设备支持的模式。
- 「镜像校验」支持 SHA-256 比对，可解析 Android 启动镜像头和部分 OTA 元数据。请从厂商发布页独立核对文件指纹。哈希相符不能证明文件适合你的手机。
- 「机型库」收录 41 个品牌的 750 条手机、折叠屏和平板记录。可按代号、型号编号或名称查询。相同代号可能有多个地区版本，A/B 标记来自社区资料。收录不代表支持解锁、Root、刷写或当前仍有系统维护。

## BL 解锁

解锁可能导致设备安全性下降、部分服务不可用。标准解锁会清除手机个人数据，先完成备份。

直接预检名单含 23 款 Pixel，包括 3a / 3a XL、4 / 4 XL、4a、4a 5G、5、5a、6 / 6 Pro / 6a、7 / 7 Pro / 7a、Fold、Tablet、8 / 8 Pro / 8a、9 / 9 Pro / 9 Pro XL / 9 Pro Fold / 9a。工具只在设备代号匹配、处于 Bootloader、明确锁定且 OEM 解锁许可为 1 时发送标准请求。最终确认在手机上完成。机型在名单内也可能因地区、运营商限制、旧固件或缺少变量而无法操作。

小米、Redmi 和 POCO 可以在工具箱请求进入 Fastboot，或按「下载并打开 Mi Unlock」。工具从小米官方 CDN 获取 Mi Unlock 7.6.727.43，核对内置 SHA-256 后解压并打开独立官方窗口。账号申请、手机绑定、等待与最后的确认仍由小米决定，工具箱不收集登录凭据。厂商可能下架或替换文件，校验不符时会停止。原版工具不随包分发，启动后会在本地 vendor 中保留独立运行目录，可能包含账号相关缓存，请勿分享。

一加按 90 个完整型号编号筛选请求路径，依据 LineageOS 设备数据。请先在正常系统用 USB 调试识别设备。选择实际型号编号后点击「一键发起解锁」，工具可请求重启，等待相同序列号，复查机型、Bootloader 和许可后显示清空数据确认。部分旧机型有独立的 OEM 请求，工具不会在失败后改用另一种命令。识别不到明确的 OEM 许可、SKU 对不上、运营商专版或需额外厂商许可时会停止。名单是可检查的候选项，未经真机逐个验证。仅在 Fastboot 中插入、从未通过 ADB 识别过的一加设备不能直接解锁。

联想、拯救者与小新设备支持官方 ZUI 解锁流程：一键复制设备 SN 前往 https://www.zui.com/iunlock 申请官方 `sn.img`，选择文件后工具会预检并顺序执行 `fastboot flash unlock` 与 `fastboot oem unlock-go`。摩托罗拉设备支持一键读取并自动拼接 `fastboot oem get_unlock_data`，前往官方页面取得 20 位解锁码后执行 `fastboot oem unlock`。OPPO / 真我（需先通过官方深度测试）、努比亚 / 红魔 / 中兴、魅族及其他国产设备可在 Fastboot 下查询高通/联发科锁状态，并在设备明确报告允许 OEM 解锁（`get_unlock_ability=1`）后执行标准 `fastboot flashing unlock`。

工具严格遵循厂商官方渠道与标准 Android 协议，不内置破解版商业工具（如潘多拉/奇美拉破解版），也不集成 LK / BROM 漏洞强解或绕过账号/运营商授权的脚本，以确保公开分享给他人使用时安全可靠、不触发杀毒软件拦截。

## Root 助手与原厂恢复

1. 准备匹配本机当前固件和槽位的原厂 boot.img 或 init_boot.img。先保留一份未修改的原件。仅支持能报告已解锁、当前槽位、分区容量和分槽状态的 A/B 设备。
2. 选择 Magisk、KernelSU、KernelSU Next、APatch 或 Magisk Alpha。Alpha 仅导入已核实来源和签名的本地 APK。安装管理器不会自动取得 Root。按相应官方文档核对内核、版本和修补方式。APatch 在本工具中只允许选择 boot。文件页可发送原件，Root 助手可按所选管理器查找 Download 中常见命名的修补镜像，也可手动选择文件。文件名不能证明来源，务必只用自己在这台手机上处理的结果。
3. 切到 Bootloader，选择对应分区并预检。工具会复核启动镜像结构，无法从镜像头证明其所属设备、固件版本或修补状态。写入只针对当前槽位。工具不会重新上锁、关闭验证、刷写所有分区或自动切槽。
4. 只有在明确因启动镜像修改引起故障，且原件、机型、版本和槽位都可靠时，才使用「恢复原厂」写入原件。写入完成后核对输出，自行重启并验证。若设备需要 vendor_boot、recovery 或专用格式，请停止并查阅设备文档。

## 智能救砖与 OTA

填写完整型号、系统版本、最后一次操作、屏幕提示以及可进入的模式。可直接用本地规则，或在设置中选择 DeepSeek、本机 Ollama 或兼容接口，填入自己的 API Key 并获取模型列表。兼容接口须支持 Chat Completions 的 JSON 输出。获取模型列表失败时可手填模型名。Ollama 需要先在本机准备好可用模型。

诊断仅可建议检查连接、完整 OTA、恢复原厂启动镜像或送修。模型不能执行命令或选择刷机文件。选定路线后仍需核对文件，预检通过后，勾选授权与备份确认，输入窗口提示的文字。确认在 3 分钟内单次有效。设备状态、槽位、文件或校验值发生变化，将停止执行。

### 国产机型的固件匹配

「固件中心」内置 2026 年 12 月整理的 1,329 条机型与地区版本记录。小米系列含 1,302 条稳定版 Recovery 记录，包括不同销售地区和历史版本。一加含 27 条国行记录，其中 Ace、Ace 竞速版和 Ace Pro 有普通下载直链，其余 24 条会提示通过厂商授权入口获取。索引整理自公开社区资料，固件文件只从列出的厂商 HTTPS 域名获取。没有实时更新保证。记录数不等于可直接安装的机型数量。

1. 把手机连接到电脑，在「智能救砖 → 设备救援」或「固件中心」按实机信息匹配。未连接时可搜索型号、代号、分支或完整版本。机型和地区有歧义时需手动核对。搜索结果只供选包。
2. 选好版本后，点击「下载并校验」。工具先请求包头，检查 HTTPS 来源、返回大小和前置元数据，再保存到本机并核对 ZIP、payload.bin 和包内 FILE_HASH。下载的 ZIP 计算 SHA-256 并在当前会话中绑定。包内摘要用于验证传输完整性，不能独立证明来源或取代厂商签名。不能核对产品、包头结构不兼容、不是完整 A/B 包、服务器拒绝或版本过旧时停止。
3. 选择「下载并引导恢复」。对于可确认产品分支、构建时间和安全补丁的系统或 Recovery，按设备实际信息拦截降级。缺少可核实的系统身份时，仅允许内置直链中与实机代号匹配、用户独立确认原版本、包内可核实同版的固件。部分内部版本号无法对应公开版号，会停止。
4. 确认下载后，工具可请求从系统或 Fastboot 进入原厂 Recovery。手动选择 Apply update from ADB，等待同一序列号进入 Sideload。未能自动进入时可手动进入并在救砖页继续。两分钟内未找到目标会停止等待。最终写入需另行确认，签名和安装结果以手机提示为准。
5. 没有标准 Sideload 但仍能进系统时，可经授权 ADB 选择「传到手机」，再在厂商系统更新器中手动选择 Download 目录下的 ZIP。传输不会自动刷写。无法进入系统或身份冲突时请走厂商官方恢复渠道。

### 手动 OTA

选择官方完整 A/B OTA ZIP，并从厂商页面复制 64 位 SHA-256。小米系及一加手动导入包需完整原机属性、分支及日期信息，不能用来跳过救砖页的同版限制。Sideload 不报告代号时只能沿用本次同一序列号的记录。Pixel 可在阅读官方条款后粘贴 Google OTA 直链下载。无需为官方 Pixel 完整 OTA 专门解锁。

程序会拒绝无法识别的格式、增量包、明确要求清空数据或降级的包。无法完全判断版本、防回滚、地区、签名或硬件兼容性。仅使用适用于本机的同版或更新固件。传输完成不代表安装成功，务必在手机端查看签名验证和安装结果。不要在操作中拔线、关机或强制退出程序。

无法进入可识别模式、硬件故障、进液、异常发热、无匹配固件时停止试刷并联系厂商。工具不包含 EDL 授权、拆机短接或硬件维修功能。

## 隐私和文件位置

工具箱不内置共享密钥。默认本地诊断。获取模型列表会访问所填接口。AI 分析在确认后把界面展示的型号、用户输入、设备模式、产品代号、构建版本和锁状态以及诊断提示词发往所选服务，可能计费。不会自动附送序列号、日志、文件或图片。不要在描述中填写密码、账号、IMEI 或其他隐私。模型可能出错，请独立核实。

密钥只用于当前会话。设置地址变化时密钥会清空。联网操作还包括用户请求的下载与在浏览器中打开的外部资料。操作记录在退出后清空，手动导出的日志、截图和备份由用户保管。

本地目录为 %LOCALAPPDATA%\DongheToolbox 。exports 保存备份、录制和导出内容，downloads 存放下载缓存，vendor 保存小米工具、投屏和驱动的独立解压目录，platform-tools 存放安装的 Android 工具，tools.txt 记录工具路径，webview 为界面运行时数据。每次投屏或安装驱动会单独解压，操作结束并退出相关程序后可自行清理不再使用的解压目录。卸载前先取走备份。分享请使用原始公开版压缩包，不要打包用户数据目录。

## 资料与声明

- Android 平台工具及驱动 https://developer.android.com/tools/releases/platform-tools  https://developer.android.com/studio/run/oem-usb
- Google USB Driver https://developer.android.com/studio/run/win-usb  Windows PnPUtil https://learn.microsoft.com/zh-cn/windows-hardware/drivers/devtest/pnputil-command-syntax
- 投屏 https://github.com/Genymobile/scrcpy  Shizuku https://github.com/RikkaApps/Shizuku  LibChecker https://github.com/LibChecker/LibChecker
- KernelSU https://kernelsu.org/zh_CN/guide/installation.html  KernelSU Next https://github.com/KernelSU-Next/KernelSU-Next  APatch https://apatch.dev/install
- Android 解锁规范 https://source.android.com/docs/core/architecture/bootloader/locking_unlocking
- Fastboot 变量 https://android.googlesource.com/platform/system/core/+/master/fastboot/README.md
- 原厂 Recovery 与 Sideload https://source.android.com/docs/core/ota/nonab/device_code
- 小米授权网点 https://www.mi.com/service/sitelist  一加服务 https://www.oneplus.com/cn/support
- vivo 固件升级 https://kefu.vivo.com.cn/robot/imgmsgData/7696431ece2444e9a729e17c6f86c9d6/index_1.html  OPPO 恢复模式 https://support.oppo.com/th/answer/?aid=neu111
- Windows 端口枚举 https://learn.microsoft.com/windows/win32/cimwin32prov/win32-pnpentity
- Pixel 按键及代号 https://source.android.com/docs/setup/reference/fastboot-keys
- Pixel 完整 OTA https://developers.google.com/android/ota  原厂固件及防回滚提示 https://developers.google.com/android/images
- OTA 元数据 https://source.android.com/docs/core/ota/tools
- Magisk 安装 https://topjohnwu.github.io/Magisk/install.html
- 小米解锁 https://www.miui.com/unlock/download.html  国际版规则 https://www.mi.com/global/support/faq/details/KA-07238/
- 小米固件索引来自 XiaomiFirmwareUpdater / miui-updates-tracker，作者 yshalsager https://github.com/XiaomiFirmwareUpdater/miui-updates-tracker 。
- 一加版本资料参考 chlink2025 / oplusrom https://github.com/chlink2025/oplusrom 。不包含下载授权参数。ColorOS 官方升级助手 https://www.coloros.com/upgrade/rom/
- 一加解锁路径参考 LineageOS Wiki 的机型字段与安装模板 https://github.com/LineageOS/lineage_wiki/blob/main/_includes/templates/recovery_install_fastboot_nexus.md 。派生名单 oneplus.json 和机型库按 CC BY-SA 3.0 共享。
- 社区项目参考 https://github.com/badabing2005/PixelFlasher
- DeepSeek 接口 https://api-docs.deepseek.com/  本机接口 https://docs.ollama.com/api/openai-compatibility
- 机型库改编自 LineageOS Wiki 贡献者的 Devices 页面 https://wiki.lineageos.org/devices/ ，保留品牌、名称、设备代号、型号编号与 A/B 标志，筛选手机和平板并重排。机型数据文件 catalog.json 继续按 CC BY-SA 3.0 共享 https://creativecommons.org/licenses/by-sa/3.0/ 。该数据亦内嵌于程序中。
- Three.js 0.160.1 的 MIT 许可见 THREE-LICENSE.txt。
- Microsoft WebView2 SDK 相关许可见同目录 LICENSE.txt 和 NOTICE.txt。Android 平台工具从 Google 官方仓库单独取得，不随分享包分发。工具箱与上述厂商及项目没有隶属或背书关系。

当前版本经过桌面预览、模拟设备、回环模型接口、平台工具启动、投屏程序版本查询和九份实际工具包核验。驱动安装只检查提取文件和待执行参数。本次未更改 Windows 驱动，未用真机安装 APK、投屏、录制、解锁或刷写，未实测完整固件安装、未运行小米解锁程序或使用付费云端密钥。请勿当作已通过全机型验证的正式维修软件。
