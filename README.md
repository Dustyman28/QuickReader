# QuickReader

QuickReader 是一款由 **AI（OpenAI Codex）生成的轻量级 Markdown 只读阅读器**，适用于 Windows。你可以浏览和搜索本地文档，阅读器不会修改原文件。

打开一篇笔记，左侧文件树会列出同目录的 Markdown 文档。单击文件夹即可展开或折叠，切换文章时会保留已展开的分支。QuickReader 使用原生 WPF 控件排版，按需读取子目录，无需启动内嵌浏览器。

## 直接下载（Windows x64）

**[下载 QuickReader.exe](https://github.com/Dustyman28/QuickReader/releases/latest/download/QuickReader.exe)** · [查看发布记录](https://github.com/Dustyman28/QuickReader/releases)

下载后双击运行，拖入 Markdown 文件或文件夹即可阅读。单文件版自带 .NET，无需安装 SDK、运行时或解压源码。首次启动会把部分运行组件释放到本机临时目录。

需要右键打开时，将 EXE 放在固定位置，点击窗口右上角 **••• → 添加资源管理器右键菜单**。同一菜单也可以移除该功能。

![QuickReader 展开多层文件夹并阅读中文示例](docs/tree.png)

## [v1.0.2 更新](https://github.com/Dustyman28/QuickReader/releases/tag/v1.0.2)

- **正文平滑滚动**　连续拨动滚轮时，正文平滑加速和减速。反向滚动会立即取消上一方向的剩余位移。保留 1× 到 4× 四档速度及已保存的设置。
- **切换文档回到顶部**　即使上一篇还在滚动，新打开的文档也从第一行开始显示。

**从旧版单文件程序升级**　关闭 QuickReader，下载新版 `QuickReader.exe` 并替换原位置的同名文件。保留原路径和文件名时，无需重新添加右键菜单。

## 阅读文档

- **打开一篇笔记**　把文件拖进窗口，或按 `Ctrl + O`。左侧文件树会高亮选中的文件。同目录即使有 README.md，也会打开你指定的文档。
- **浏览整个文件夹**　按 `Ctrl + Shift + O` 或拖入文件夹。首次打开优先阅读根目录的 README.md，其次是该层按名称排序的第一篇 Markdown 文档。若文档都在子目录中，展开目录后单击文件即可。
- **切换目录**　单击文件夹展开或折叠，当前正文保持不变。左上角的向上箭头可切换到上一级目录。文件发生变化后按 `F5` 刷新。
- **调节滚轮速度**　单击右上角 **••• → 正文滚轮速度**，选择 1×、2×、3× 或 4×。默认 2×，选择 1× 使用原来的滚动距离。设置会保存在当前用户下，仅影响正文。
- **定位章节**　按 `Ctrl + T` 打开文档目录，单击标题跳转。按 `Ctrl + B` 返回文件树。工具栏右侧可调节字号、切换深浅色。

文件树显示 `.md`、`.markdown`、`.mdown` 和 `.mkd` 文件。阅读器支持表格、任务列表、引用、代码块和相对路径的本地图片。远程图片不会自动下载。

### 快捷键

| 操作 | 按键 |
| --- | --- |
| 打开文件 | Ctrl + O |
| 打开文件夹 | Ctrl + Shift + O |
| 显示或隐藏文件树 | Ctrl + B |
| 切换文档目录 | Ctrl + T |
| 查找当前文档中的文字 | Ctrl + F |
| 增大、减小字号 | Ctrl + 加号、Ctrl + 减号 |
| 恢复默认字号 | Ctrl + 0 |
| 刷新文件树和当前 Markdown 文档 | F5 |

### 资源管理器右键菜单（可选）

单文件版和目录版均可在右上角 **•••** 中添加或移除菜单。右键单击 Markdown 文件、文件夹或文件夹空白处，选择 **通过 QuickReader 打开**。如果菜单中没有显示，可查看“显示更多选项”。

菜单仅对当前用户生效，保留原有的默认打开方式。移动程序后，在新位置重新添加菜单。删除程序前，请先移除菜单。目录版还可使用随附的 `添加右键菜单.cmd` 和 `移除右键菜单.cmd`。

### 命令行打开

在 QuickReader.exe 所在目录打开 PowerShell，传入文件或文件夹路径。含空格的路径请加双引号。

```powershell
.\QuickReader.exe "D:\我的笔记\示例.md"
.\QuickReader.exe "D:\我的笔记"
```

## 从源码运行（开发者可选）

在 Windows 上安装 [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)，然后在 PowerShell 中执行以下命令。首次构建需要从 NuGet 下载 Markdig。

```powershell
git clone https://github.com/Dustyman28/QuickReader.git
cd QuickReader
dotnet run --project Reader.csproj -- ".\示例.md"
```

如果通过 GitHub 的 **Code → Download ZIP** 下载源码，请先解压，在包含 `Reader.csproj` 的目录打开 PowerShell，执行最后一行即可。

## 构建单文件版

在源码根目录中运行以下命令。生成的 `publish/portable/QuickReader.exe` 可独立运行。

```powershell
dotnet publish Reader.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o ./publish/portable
```

## 构建依赖本机运行时的目录版

在项目根目录执行以下命令，生成程序并启动。

```powershell
dotnet publish Reader.csproj -c Release -o .\publish
.\publish\QuickReader.exe
```

可以把整个 `publish` 文件夹复制到其他 Windows 电脑。请保留其中的 DLL 和配置文件，目标电脑需安装 **.NET 10 Desktop Runtime**。

## 技术实现

界面使用 C# 和 WPF，Markdown 由 [Markdig](https://github.com/xoofx/markdig) 解析为 WPF 文档。子文件夹在首次展开时读取。

## 开源协议

QuickReader 采用 [MIT 开源协议](LICENSE)，版权所有 © 2026 Dustyman28。

第三方依赖保留各自的许可。Markdown 解析库 Markdig 采用 [BSD 2-Clause 协议](Markdig-LICENSE.txt)。
