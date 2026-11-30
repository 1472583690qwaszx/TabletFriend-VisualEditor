# TabletFriend 可视化布局编辑器使用说明

这是在 [Martenfur/TabletFriend](https://github.com/Martenfur/TabletFriend) 基础上修改的版本，保留原有工具栏、快捷键、主题、停靠和 YAML 配置功能，新增中文可视化布局编辑器。

## 直接运行便携版

1. 解压 `TabletFriend-VisualEditor-win-x64.zip`。
2. 在 Windows 10/11 x64 上运行其中的 `TabletFriend.exe`，无需另外安装 .NET。
3. 程序启动后没有普通主窗口，请在系统托盘找到 TabletFriend 图标。
4. 右键托盘图标，选择 **设置 → 可视化布局编辑器…**。

> 便携版为自包含单文件程序，首次启动可能需要几秒。`files` 文件夹必须与程序放在一起。

## 自定义按键

1. **选择布局**：顶部下拉框会列出 `files/layouts` 中的布局；也可以点击“新建”“打开”或“另存为”。
2. **添加元素**：点击“添加按钮”或“添加空白占位”。新元素会插入当前选中项之后。
3. **调整顺序**：在中间预览画布上拖动卡片，松开后插入目标位置。支持鼠标和触摸事件，也可用“上移/下移”。
4. **拖动改大小**：选中卡片后，按住右下角的小方块拖动，按整格调整宽高；按住 `Shift` 可按比例缩放。不用再在右侧填宽高数字。
5. **修改按钮**：选中卡片，在右侧设置显示文字、图标、动作、样式、显示条件、字体等，然后点击“应用按钮属性”。切换选中项或直接保存时也会自动应用当前表单。
6. **调整整体布局**：平时不用改。需要精确控制时展开“高级布局参数”，修改每行格数、单元像素大小、间距、透明度和关联进程，再点击“应用布局设置”。
7. **保存**：点击“保存”或按 `Ctrl+S`。程序自动生成原格式 YAML，工具栏会自动重新加载。新建布局保存后，可从托盘 **布局** 菜单启用。

## 快捷键与动作

- 普通快捷键：选择“快捷键 / 按键组合”，点击“录制快捷键”，再按下实际按键，例如 `Ctrl+Shift+Z`。
- 其他动作：可选择切换按键、重复按键、按住/释放、输入文本、执行命令、切换布局、等待、停靠、取消停靠或隐藏工具栏。
- 动作序列：选择“动作序列”，每行填写一个动作，例如：

  ```text
  type hello
  wait 100
  enter
  ```

- 保存前会校验动作和按键格式；无效输入会提示修改，不会直接写入布局。
- 图标可填写 Material Design Icons 名称（如 `content_copy`、`undo`），也可填写相对于程序目录的 PNG 路径。

## 拖动排序与占位说明

原版 TabletFriend 不保存绝对 X/Y 坐标，而是按按钮顺序从左到右自动排版，超出“每行最大格数”后换行。本编辑器保留该规则：

- 拖动卡片改变的是**排列顺序**。
- 使用“每行最大格数”控制换行。
- 使用不同宽高的按钮和“空白占位”创造间隔或特定形状。
- 这样生成的布局仍与原版排版器兼容，不需要引入新的配置字段。

## 保存、备份与兼容性

- 保存使用临时文件替换目标文件；覆盖已有布局前生成 `布局名.yaml.bak`，保留最近一次覆盖前的版本。
- 所有原项目支持的按钮字段均可编辑并保留，包括 `action`、`actions`、`text`、`icon`、`icon_stretch`、`size`、`style`、`visibility`、`font`、`font_size`、`font_weight` 和 `spacer`。
- 保存会重写 YAML 排版，原文件中的注释不会保留，但备份文件仍保留原内容。
- 非原项目数据模型中的自定义未知 YAML 字段不会被编辑器保留；如布局包含第三方扩展字段，请先使用 `.bak` 或额外副本备份。
- 删除、移动、添加和属性修改支持撤销/重做。关闭编辑器或退出程序时，未保存修改会弹出提示。

## 从源码构建

需要 .NET 7 SDK；在 Windows 上也可使用 Visual Studio 2022 的 WPF 工作负载。

```powershell
dotnet build TabletFriend/TabletFriend.sln -c Release
dotnet test TabletFriend/TabletFriend.Tests/TabletFriend.Tests.csproj -c Release
```

发布 Windows x64 便携版：

```powershell
dotnet publish TabletFriend/TabletFriend/TabletFriend.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

主要新增代码位于：

- `TabletFriend/TabletFriend/Editor/LayoutEditorWindow.xaml`：编辑器界面。
- `TabletFriend/TabletFriend/Editor/LayoutEditorWindow.xaml.cs`：添加、拖动、属性编辑、快捷键录制、撤销/重做与保存流程。
- `TabletFriend/TabletFriend/Editor/LayoutYaml.cs`：原格式 YAML 读写、校验和安全保存。
- `TabletFriend/TabletFriend/Localization.cs`：内置布局、主题和按钮的中文显示映射。
- `TabletFriend/TabletFriend.Tests`：YAML 兼容、顺序、备份、排版和中文资源测试。

## 验证情况

- Windows/WPF Release 目标编译通过。
- 11 项自动化测试通过，覆盖项目自带全部布局的读写往返、按钮属性与顺序、文件备份、空布局、排版规则以及内置按钮中文资源覆盖。
- 当前构建环境为 Linux，无法在这里实际运行 Windows GUI；鼠标、触摸和托盘交互请在 Windows 上最终确认。

原项目采用 MIT License，原许可证随源码和便携版提供。
