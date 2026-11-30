# TabletFriend 中文可视化版

![logo](icons/logo.png)

> 基于 [Martenfur/TabletFriend](https://github.com/Martenfur/TabletFriend) 修改的中文版本，新增**可视化布局编辑器**：不需要手写 YAML，添加按钮、拖动排序、修改属性，保存即生效。

## 这个版本做了什么

- **完整中文界面**：托盘菜单、布局/主题/停靠菜单、错误提示、首次启动和更新对话框均为中文。
- **可视化按键编辑**：点击“添加按钮”，在画布上拖动卡片调整顺序，右侧修改文字、快捷键、图标、尺寸等属性。
- **快捷键录制**：按下真实按键即可生成 `ctrl+shift+z` 这类动作，不需要查按键名称。
- **撤销/重做**：添加、删除、移动和属性修改都支持撤销。
- **安全保存**：自动生成原版 YAML，覆盖前创建 `.bak` 备份，工具栏自动热重载。
- **旧配置兼容**：保留原项目的按钮、动作、主题、停靠、按应用切换布局等全部能力；YAML 键名和动作指令保持原样。
- **内置布局中文化**：默认、画图、Krita、Photoshop、Leonardo、ArtRage 等内置按钮显示中文，文件名和动作不变。

## 快速开始

1. 下载 `TabletFriend-VisualEditor-win-x64.zip`，**解压整个压缩包**。
2. 在 Windows 10/11 x64 上运行 `TabletFriend.exe`，无需安装 .NET。
3. 启动后工具栏会直接显示；右下角托盘里是彩色笑脸图标。Windows 11 若看不到，请点任务栏的 `^` 展开隐藏图标。
4. 右键托盘图标 → **设置** → **可视化布局编辑器…**。

> `files` 文件夹和 `logo.ico` 必须与 `TabletFriend.exe` 放在同一目录，不能只把 exe 单独拖出来运行。

### 启动时看不到界面？

- Windows 11 默认会把新托盘图标收进“隐藏的图标”，点任务栏右下角的 `^` 就能找到。
- 双击包内的 `启动诊断.bat`，它会等 8 秒后打开启动日志，并告诉你进程是否还在运行。
- 日志位置：`%TEMP%\TabletFriend-startup.log`，以及 exe 同目录的 `startup.log`。
- 日志里出现 `Module initializer`、`MainWindow ctor end`、`Toolbar shown` 说明已经正常启动。

## 可视化编辑器怎么用

1. **选择或新建布局**：顶部下拉框列出 `files/layouts` 里的布局，也可以“新建”“打开”“另存为”。
2. **添加按键**：点击“＋ 添加按钮”；需要间隔时点击“＋ 添加空白占位”。
3. **拖动排序**：在中间预览画布按住卡片拖动，松开后插入目标位置；支持鼠标和触摸，也可用“上移/下移”。
4. **编辑属性**：选中卡片，在右侧修改文字、图标、动作、宽高、样式、显示条件、字体，点击“应用按钮属性”。
5. **调整整体布局**：修改“每行最大格数”“单元像素大小”“按钮间距”“透明度”等，点击“应用布局设置”。
6. **保存**：点击“保存”或按 `Ctrl+S`。工具栏会自动刷新；新建的布局可在托盘 **布局** 菜单中启用。

### 快捷键与动作

- 普通快捷键：动作类型选择“快捷键 / 按键组合”，点击“录制快捷键”，按下实际按键。
- 其他动作：切换按键、重复按键、按住/释放、输入文本、执行命令、切换布局、等待、停靠、取消停靠、隐藏工具栏。
- 动作序列：每行一个动作，例如：

  ```text
  type hello
  wait 100
  enter
  ```

- 保存前会校验按键和动作格式，无效输入会提示修改，不会写入布局。
- 图标可填 Material Design Icons 名称（如 `content_copy`、`undo`），也可填相对于程序目录的 PNG 路径。

### 关于拖动排序

原版 TabletFriend 不保存绝对 X/Y 坐标，而是按按钮顺序从左到右自动排版，超过“每行最大格数”后换行。本编辑器保留这套规则：

- 拖动卡片改变的是**排列顺序**。
- 用“每行最大格数”控制换行。
- 用不同宽高的按钮和“空白占位”创造间隔或形状。
- 生成的布局与原版排版器完全兼容，不引入新配置字段。

## 配置兼容与备份

- 支持并保留原项目全部按钮字段：`action`、`actions`、`text`、`icon`、`icon_stretch`、`size`、`style`、`visibility`、`font`、`font_size`、`font_weight`、`spacer`。
- 保存会重写 YAML 排版，原文件注释不会保留，但覆盖前的 `.bak` 备份仍保留原内容。
- 原项目数据模型之外的第三方扩展字段不会被编辑器保留；如布局含扩展字段，请先备份。
- 关闭编辑器或退出程序时，如有未保存修改会先提示。

## 从源码构建

需要 .NET 7 SDK；Windows 上也可使用 Visual Studio 2022 的 WPF 工作负载。

```powershell
dotnet build TabletFriend/TabletFriend.sln -c Release
dotnet test TabletFriend/TabletFriend.Tests/TabletFriend.Tests.csproj -c Release
```

发布 Windows x64 便携版：

```powershell
dotnet publish TabletFriend/TabletFriend/TabletFriend.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

## 项目结构

- `TabletFriend/TabletFriend/Editor/`：可视化编辑器界面、拖动排序、属性编辑、快捷键录制与 YAML 读写。
- `TabletFriend/TabletFriend/Localization.cs`：内置布局/主题/按钮中文映射。
- `TabletFriend/TabletFriend/files/layouts/`：原有布局配置。
- `TabletFriend/TabletFriend.Tests/`：自动化测试。

## 验证情况

- Windows/WPF Release 目标编译通过。
- 11 项自动化测试通过：自带全部布局读写往返、顺序、备份、空布局、排版规则和中文资源覆盖。
- Windows GitHub Actions 冒烟测试通过：程序启动后保持运行，日志完整记录到 `Toolbar shown`。
- 鼠标、触摸和托盘交互请在 Windows 上最终确认。

## 原项目与许可

- 原项目：[Martenfur/TabletFriend](https://github.com/Martenfur/TabletFriend)
- 许可证：MIT License，详见 [LICENSE](LICENSE)
- 本修改版保留了原项目版权声明，并遵循 MIT 许可发布。
