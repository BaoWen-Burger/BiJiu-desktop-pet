# 鼻啾桌宠

没什么东西，这是一个桌宠，一个小象桌宠，他叫鼻啾！

![挥手的鼻啾](bijiu.png)

**Windows 10 / 11** · [下载免安装版](https://github.com/BaoWen-Burger/BiJiu-desktop-pet/releases/latest/download/BiJiu-Portable.zip) · [下载安装版](https://github.com/BaoWen-Burger/BiJiu-desktop-pet/releases/latest/download/BiJiu-Setup.exe)

选一个版本就好。免安装版解压后双击 `鼻啾桌宠.exe`，安装版按提示安装。鼻啾会在屏幕右下角和你打招呼，可以离线使用，不会开机自启。

点一下，他会回应你。按住拖动，就能给他换个位置。右键可以调大小、取消置顶，或选「安静陪伴」。

想让他暂时消失，右键选「藏到托盘」。双击托盘里的小象图标就能叫回来。想彻底关闭，右键小象或托盘图标，选 **「退出鼻啾」**。

程序未签名。遇到 Windows 安全提示时，请核对下载来源和 [发布页](https://github.com/BaoWen-Burger/BiJiu-desktop-pet/releases/latest)上的 SHA-256 校验值。

<details>
<summary>从源码构建</summary>

在 Windows 上打开 PowerShell，进入仓库根目录，运行 `./build.ps1`。脚本使用系统自带的 .NET Framework 4.x C# 编译器，输出到 `dist`。运行 `./build.ps1 -Test` 会短暂显示小象并测试交互。

制作安装包还需要 [Inno Setup 6](https://jrsoftware.org/isinfo.php) 和[简体中文语言文件](https://github.com/jrsoftware/issrc/blob/main/Files/Languages/ChineseSimplified.isl)。将下面的路径替换为本机对应文件的位置。

```powershell
./build.ps1 -ISCC '.\tools\ISCC.exe' -ChineseFile '.\tools\ChineseSimplified.isl'
```

</details>
