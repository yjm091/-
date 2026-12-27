# MiniDesk

Windows 10 / 11 x64 的轻量悬浮快捷面板。基于 C#、WPF 和 .NET 8，使用单进程多窗口架构。

面板和设置窗口采用黑白配色，点缀静态雪花。快捷工具图标保留原色。

## 运行

需要安装 .NET 8 Windows Desktop Runtime x64。可从 [.NET 8 下载页](https://dotnet.microsoft.com/en-us/download/dotnet/8.0) 获取。

- 直接运行 `artifacts/current/publish/MiniDesk.exe`，或运行 `artifacts/current/installer/MiniDesk-Setup.exe` 安装到当前用户目录。
- 首次启动显示空面板。点击加号添加程序、文件、文件夹或 HTTP/HTTPS 网页。
- 双击图标打开工具，拖动图标排序，拖动面板空白处移动面板。
- 右键图标可以打开、改名、更换图标或移除。右键面板空白处可以创建面板、设置或隐藏面板。
- 系统托盘菜单可以显示、设置和删除面板。双击托盘图标显示所有面板。退出也可从托盘菜单执行。
- 面板设置中可以恢复默认外观。删除面板和快捷入口不会删除原始文件。

## 数据

运行时数据位于 `%LocalAppData%\MiniDesk`。配置保存在 `Config\appsettings.json` 和 `Config\panels.json`，图标按目标与文件修改时间缓存至 `Cache\Icons`。

保存时保留上一版 `panels.json.bak`。主配置损坏时自动尝试备份，并保留损坏文件。需要手动恢复时先退出程序，再将备份复制为 `panels.json`。卸载程序保留配置。

`artifacts/data-template` 提供带网页入口和图标缓存的可选示例。首次运行默认创建空面板。使用示例前请先退出程序并备份已有配置，再将示例目录内容复制到上述数据目录。

## 构建

安装 .NET 8 SDK 后，在项目根目录执行 `./build.ps1`。使用 `./build.ps1 -Verify` 同时运行功能与空闲性能验证。验证会短暂显示测试面板。

默认发布框架依赖型单文件 EXE。主程序和安装程序均需要 .NET 8 Windows Desktop Runtime。若需要无需预装运行时的版本，可将发布命令中的 `--self-contained false` 改为 `--self-contained true`，体积会明显增大。

默认安装程序由项目内的 C# 安装器生成，提供当前用户安装、快捷方式及卸载。另附 `installer/MiniDesk.iss`。安装 Inno Setup 6 后可执行 `./build.ps1 -Inno` 生成 Inno Setup 安装包。

## 源码

- `src/MiniDesk` 包含面板窗口、托盘、配置、图标和启动服务。
- `installer` 包含安装器源码及 Inno Setup 脚本。
- `tests/MiniDesk.Verify` 包含自动化验证。
- `assets/MiniDesk.ico` 为程序图标，`assets/MiniDesk-source.png` 为原始透明图片。可使用 `tools/New-MiniDeskIcon.ps1` 重新生成 ICO。
- `artifacts/reports` 保存验证结果。
