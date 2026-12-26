# donghe · 东禾工具箱源码

Windows x64，使用 PowerShell 7 和系统 .NET Framework 4.8 的 C# 编译器。桌面宿主为 WinForms，界面由 WebView2 在内存中加载。无本地 HTTP 服务或 Node 运行时依赖。

在源码目录运行以下命令。

    ./build.ps1
    ./build.ps1 -Test
    ./build.ps1 -Preview

普通构建生成 dist/donghe13。首次构建会从 NuGet 下载 1.0.4402.50 版 Microsoft.Web.WebView2，核对 SHA-256 后解压。预览构建生成 dist/donghe13Preview，在该目录运行 donghe.exe 会在工作目录保存窗口截图和页面检查报告，然后自动退出。预览构建不调用真实手机，使用固定的 Fastboot、Recovery 及 Sideload 测试数据。views.txt 的 guided 一行应为 acquire>device>scan>prepare>execute，表示模拟流程先确认下载，再等待手机模式切换、预检、核对风险和短语，最后仅调用一次模拟写入。console 一行应为 console>prepare>cancel>console>prepare>execute，验证取消、重新预检、单次模拟执行和面板间的独立性。公开包不启用此功能。

测试通过假的 IBridge 对象模拟设备，回环 HTTP 服务模拟模型接口。默认无需手机或 API Key。如需额外验证平台工具安装与版本命令，请先从 Google 官方取得平台工具 37.0.3 Windows ZIP 并保存在 deps/platform-tools.zip。已固定的 SHA-256 为 89d108360a3bf2924d3bea837239edaccc22fd6ff5befd3787c4348a9fe4f09d 。测试在 dist/Tests 内保留独立样本目录。

程序图标和头像已编译为 ui/donghe.ico 与 ui/avatarIcon.png。源码包不附带原始高清头像。若自行更换，请把有权使用的正方形 PNG 放到 ui/avatar.png，执行 ./icon.ps1 再构建。界面插图见 ui/workshop.png，生成记录见 ART.md。

可选联网测试在 ./build.ps1 -Test 通过后执行 ./dist/Tests/tests.exe --online，验证六个 OTA 直链的前 8 KiB 与五个 TGZ 直链的前 64 KiB。./dist/Tests/tests.exe --ports 只查询 Windows 即插即用信息，输出匹配接口数量。真实手机无需接入。测试目录中若存在 deps/miunlock.zip 并且 DONGHE_VERIFY_MI 环境变量为 1，会核对并解压指定版本，但不会启动它。自动化测试的数量随 deps 下可选的实测包头和工具样本而变化。

index-data.ps1 仅供维护者在已审查源数据后重建静态索引。deps/devices.html 取自 LineageOS Wiki devices 页面，deps/latest.yml 取自 XiaomiFirmwareUpdater / miui-updates-tracker 中的 data/latest.yml，deps/oneplus 使用 chlink2025 / oplusrom 中 models 下对应一加型号的 latest-update.txt 并以型号命名。刷新索引后要重新核查机型、域名、授权条件和测试断言，不要将第三方指令或授权参数作为脚本嵌入。执行 index-fastboot.ps1 会从同一 latest.yml 选取带有产品、版本和文件名摘要的稳定版 TGZ，按 SKU 与地区连接到已有 OTA 分支。普通构建使用 ui 中的静态索引，不需要这些上游样本。刷新一加版本时应先核对 OTA 元数据里的 pre-device 与 version_name，再更新 Rescue.Product 映射及测试。

## 新增工具测试

ui/bundles.json 固定 6 个 APK、1 个投屏压缩包和 2 个驱动来源的原始版本、HTTPS URL、字节数和 SHA-256。核实原项目发布页及签名后再更新版本。部分值来自实测文件指纹，不能当作独立的开发者签名。修改投屏、驱动版本时须重新检查目录结构、依赖、启动参数、CAT 签名及授权条款。不得将测试样本或安装缓存加入分发包。

把已取得的样本按 URL 原始文件名放入 deps，小米驱动使用 miunlock.zip。运行 ./build.ps1 -Test 时，对存在的样本追加实物检查。投屏检查只运行已核验的 scrcpy.exe --version，驱动检查只构造安装参数，不调用 PnPUtil。源码包不附带样本。无样本时也能运行基础模拟测试，测试数会减少。

可选联网命令 ./dist/Tests/tests.exe --hub-online 从两个来源测试下载和校验。使用 --hub-all 则会下载所有 9 个文件到独立测试目录，请先阅读对应项目和厂商的许可条款。均不会触发安装。默认构建不运行这些命令。

## 文件说明

- src/Main.cs 控制本地窗口、内嵌界面与消息边界。
- src/Android.cs 封装工具路径查找、设备枚举和只读信息识别。
- src/Flashing.cs 负责启动镜像、OTA 元数据、预检和单次确认写入。
- src/Domestic.cs 实现厂商路径与一加型号检查。src/Firmware.cs 负责官方包元数据核对、下载和载荷验证。
- src/Rescue.cs 处理实机匹配、同版规则和 Windows 端口信息。src/Factory.cs 处理已收录的小米系线刷包，只解出指定的启动镜像。
- src/Network.cs 包含提示词、模型接口及 Google 下载校验。
- src/Workbench.cs 提供应用、备份、截图、文件和资源入口。
- src/ConsoleDesk.cs 解析受支持的 ADB、Fastboot 指令及只读环境查询。src/ToolHub.cs 处理固定下载、选择性解压、Windows USB 检测、PnPUtil 参数和投屏进程。
- ui/app.js、domestic.js、rescue.js、desk.js、index.html、style.css、helper.js、workshop.png 是界面代码和公开插图。
- ui/catalog.json 为改编的 LineageOS Wiki 机型资料，按 CC BY-SA 3.0 共享。出处与变更见 README.md。
- tests/Tests.cs、tests/RescueTests.cs、tests/DeskTests.cs 和 tests/Preview.cs 分别为自动化检查与桌面预览入口。

发版时只压缩 dist/donghe13 目录。不得将测试版、设备样本、密钥、私有图库或用户缓存放入分享包。发版前建议按品牌、版本、模式逐一在有备份且有授权的测试机上复核。
