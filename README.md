# QuickReader

QuickReader 是一款面向 Windows 的只读 Markdown 阅读器。打开一篇笔记，左侧就会列出同目录的文档。展开多个文件夹后，可以在同一窗口切换阅读。

![QuickReader 展开多层文件夹并阅读中文示例](docs/tree.png)

## 从源码运行

在 Windows 上安装 [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)，然后在 PowerShell 中执行以下命令。首次构建需要从 NuGet 下载 Markdig。

```powershell
git clone https://github.com/Dustyman28/QuickReader.git
cd QuickReader
dotnet run --project Reader.csproj -- ".\示例.md"
```

如果通过 GitHub 的 **Code → Download ZIP** 下载源码，请先解压，在包含 `Reader.csproj` 的目录打开 PowerShell，执行最后一行即可。

## 生成桌面程序

在项目根目录执行以下命令，生成程序并启动。

```powershell
dotnet publish Reader.csproj -c Release -o .\publish
.\publish\QuickReader.exe
```

可以把整个 `publish` 文件夹复制到其他 Windows 电脑。请保留其中的 DLL 和配置文件，目标电脑需安装 **.NET 10 Desktop Runtime**。

## 阅读文档

- **打开一篇笔记**　把文件拖进窗口，或按 `Ctrl + O`。左侧文件树会高亮选中的文件。同目录即使有 README.md，也会打开你指定的文档。
- **浏览整个文件夹**　按 `Ctrl + Shift + O` 或拖入文件夹。首次打开优先阅读根目录的 README.md，其次是该层按名称排序的第一篇 Markdown 文档。若文档都在子目录中，展开目录后单击文件即可。
- **切换目录**　单击文件夹展开或折叠，当前正文保持不变。左上角的向上箭头可切换到上一级目录。文件发生变化后按 `F5` 刷新。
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

1. 将发布目录放在打算长期使用的位置，双击与 `QuickReader.exe` 同目录的 `添加右键菜单.cmd`。
2. 右键单击 Markdown 文件、文件夹或文件夹空白处，选择 **通过 QuickReader 打开**。如果菜单中没有显示，可查看“显示更多选项”。
3. 如需移除，双击 `移除右键菜单.cmd`。移动程序前先移除菜单，移动后在新位置重新添加。

脚本仅修改当前用户的 `HKEY_CURRENT_USER\Software\Classes`，保留原有的默认打开方式。

### 命令行打开

从仓库根目录运行，传入一个文件或文件夹路径。含空格的路径请加双引号。

```powershell
.\publish\QuickReader.exe ".\示例.md"
.\publish\QuickReader.exe "."
```

## 技术实现

界面使用 C# 和 WPF，Markdown 由 [Markdig](https://github.com/xoofx/markdig) 解析为 WPF 文档。子文件夹在首次展开时读取。第三方库许可见 [Markdig-LICENSE.txt](Markdig-LICENSE.txt)。
