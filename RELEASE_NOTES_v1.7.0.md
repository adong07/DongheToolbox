# donghe · 东禾工具箱 v1.7.0 正式版

> 开箱即用的 Windows x64 Android 全能刷机、**AI 智能自救砖**、高通 9008 / 联发科 MTK 深度提取与字库备份工具箱。

## 核心亮点

### 1. AI 智能自救砖（离线规则 + AI 模型双引擎）
- **免调试连接救援**：无法开机也能直接识别 Fastboot、原厂 Recovery 与 Sideload 状态，无需提前开启系统 USB 调试。
- **双引擎故障诊断**：支持无需联网的本地规则诊断，也支持接入 **DeepSeek**、本机 **Ollama** 或任意 OpenAI 兼容接口进行故障分析与修复路径规划。
- **严谨同版校验防二次变砖**：内置 1,329 条小米 / 红米 / 一加官方固件索引与 1,286 条线刷包记录；刷写前强制核对设备代号、地区分支、槽位、构建时间与防回滚条件，支持流式仅提取 `boot.img` / `init_boot.img` 恢复。

### 2. 高通 9008 / 联发科 MTK 深度提取与字库备份
- **高通 9008 (QC)**：内置开源 `edl-ng 1.6.0` 与 23 品牌 **466 套**高通机型/处理器引导资源包，支持 `[通用]-[AUTO]` 自动识别 UFS / eMMC、按 LUN 分组读取 GPT 分区表、加载 `rawprogram*.xml`、批量回读提取、**一键字库备份并自动生成 XML**、自定义扇区回读及确认写入。
- **联发科 (MTK)**：内置开源 `Penumbra / Antumbra 2.0.0` 与 6 品牌 **80 套** MTK DA/Preloader 资源包，支持 V5/V6 联发科机型读取 PGPT 分区表、批量回读、一键跳过 `userdata,super` 字库备份、偏移地址回读及 Scatter 线刷。
- **ADB Shell 流式分区提取与字库备份**：支持已 Root 系统（Magisk / KernelSU / APatch）及 TWRP / OrangeFox Recovery，通过 `adb exec-out` 直接流式提取到电脑硬盘（**零占用手机空间**），一键勾选启动镜像或基带/字库关键分区并自动生成 SHA-256 清单。

### 3. 独立彩色 CMD + 全品牌 BL 解锁 + OTA 镜像解包
- **独立彩色 CMD 命令行**：一键弹出原生黑底彩色窗口，附常用 ADB / Fastboot 指令速查表与 `[命令]` 提示符，自动配置 `adb`、`fastboot`、`edl-ng`、`antumbra`、`payload-dumper-go` 环境变量。
- **多品牌官方 BL 解锁**：支持小米（官方 Mi Unlock）、一加（90 款 SKU 精准校验）、联想 / 拯救者 / 小新（官方 ZUI `sn.img` 两步解锁）、摩托罗拉（`get_unlock_data` + 官方解锁码）、Pixel 及已通过官方深度测试 / OEM 许可的国产机型标准 Fastboot 解锁。
- **全品牌 OTA / `payload.bin` 镜像解包**：内置 `payload-dumper-go 2.1.0`，一键从任意品牌完整卡刷包提取 `boot.img` / `init_boot.img` 并直接载入 Root 助手。
- **开箱即用**：压缩包已内附 Google 官方 `platform-tools 37.0.3`、双芯片资源包、解包器与底层工具，解压双击 `donghe.exe` 即可离线使用。

## 下载与校验
- `donghe-Windows-x64.zip` — Windows 10/11 x64 开箱即用正式版（约 128.8 MB）
- `donghe-源码.zip` — 完整 C# + WebView2 源码包（约 3.3 MB）
- `SHA256.txt` — 官方文件校验值

## 交流与联系
- QQ 交流联系：`201880645`
- 不会使用工具箱可在闲鱼搜索 **东禾OoO**（请勿透露密码或验证码）
