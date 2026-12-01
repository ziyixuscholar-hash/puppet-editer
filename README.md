# Pixel Puppet Editor · 像素木偶编辑器

适合固定视角游戏的3D化像素任务工具

从 Blender 导入角色的刚性部件，为每个部件预生成 **5 组俯仰角 × 20 个水平方向，共 100 张像素剪影**。转动镜头时，部件会切换剪影，并沿环状 PNG 贴图移动取样位置。可以逐个角度补画或擦除像素，也可以拖动贴图选框、编辑骨骼关键帧。

## 制作第一个木偶

1. 在 Blender 中将需要独立转动的部件做成独立物体，将物体原点放在关节处，设置父子关系，然后导出未启用 Draco 压缩的 GLB 或 glTF。此版本按每米 25 个像素拍摄。
2. 打开编辑器，点击「导入 Blender」。在预览区用鼠标左键拖动旋转，右键拖动平移，滚轮缩放。
3. 选中一个部件，在「图像」面板导入 PNG，设置条带中心和选框位置。使用「手改某个角度的剪影」修整该方向的轮廓。
4. 保存为 `.puppet` 继续编辑，或导出当前姿势的 20 方向检查图。

## 从源码运行

在 64 位 Windows 上安装 JDK 17 和 Maven 3.9，从仓库根目录执行以下命令。

```powershell
mvn package
java -cp "target/classes;target/lib/*" com.Hecate.puppet.newmode.NewModePuppetEditorApp
```

Maven 会编译 Java 源码并运行像素系统的单元测试。需要单独验证 Windows 文件窗口时，可在有图形桌面的环境中运行下面的检查。它会打开编辑器、取消一次选择，再从同一按钮导入测试方块。

```powershell
java -cp "target/test-classes;target/classes;target/lib/*" com.Hecate.puppet.editor.ImportForegroundSmoke src/test/resources/BlenderCube.glb
```

## 打包单文件 EXE

完成 `mvn package` 后，安装 Python 3.9 或更高版本，以及包含 Roslyn C# 编译器和 .NET Framework 4.8 的 Visual Studio 构建工具。将 `JAVA_HOME` 指向 64 位 JDK 17，然后运行：

```powershell
python packaging/windows/build.py
```

生成文件为 `target/Puppet.exe`，包含 Java 运行环境。也可以通过 `--csc` 指定 Roslyn 的 `csc.exe` 路径。

本版本源自 [game1.1 的 27a46e9 提交](https://github.com/AshyAd257/game1.1/commit/27a46e98407f70587e8f051e297640f6d95e7c24)，包含 Blender 导入窗口置顶修复。随附的 Z Labs Bitmap 字体由 Astro_2539 创作，许可文件位于 [OFL.txt](src/main/resources/Interface/Fonts/OFL.txt)。
