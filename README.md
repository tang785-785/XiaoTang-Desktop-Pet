<div align="center">

# 🐶 小唐桌宠 · XiaoTang Desktop Pet

**让桌面多一点陪伴。**

打字时，它也在敲键盘；鼠标移动时，它偷偷看向你。<br>
学习、写代码、赶作业，都有一只小狗默默陪着你。

[![下载 Windows 版](https://img.shields.io/badge/下载-Windows%20免安装版-2ea44f)](https://github.com/tang785-785/XiaoTang-Desktop-Pet/releases/latest)
![当前版本](https://img.shields.io/badge/版本-v1.2.7-5865F2)
![运行方式](https://img.shields.io/badge/运行方式-本地离线-64748B)
[![Windows CI](https://github.com/tang785-785/XiaoTang-Desktop-Pet/actions/workflows/windows-ci.yml/badge.svg)](https://github.com/tang785-785/XiaoTang-Desktop-Pet/actions/workflows/windows-ci.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)

<img src="./docs/assets/demo.gif" alt="小唐桌宠实际键鼠联动演示" width="448">

**[下载最新版](https://github.com/tang785-785/XiaoTang-Desktop-Pet/releases/latest) · [更新记录](https://github.com/tang785-785/XiaoTang-Desktop-Pet/releases) · [反馈与建议](https://github.com/tang785-785/XiaoTang-Desktop-Pet/issues)**

</div>

## ✨ 小唐有什么特别？

- **键鼠联动**：68 键紧凑键盘与简笔鼠标，眼睛、脑袋和爪子自然微动。
- **点击颜色可定制**：鼠标左右键大面积亮起，独立选择任意 RGB 颜色并自动保存。
- **懂得安静**：空闲时会打盹，不打扰你的学习和工作节奏。
- **轻盈的桌面陪伴**：透明小窗，可设置大小、半透明及鼠标穿透。
- **保护隐私**：本地运行，无需联网或登录，不保存输入内容；支持隐藏具体键位和暂停联动。
- **免安装**：解压即可使用，方便分享给朋友。

## 📥 三步开始

1. 打开 [最新版下载页](https://github.com/tang785-785/XiaoTang-Desktop-Pet/releases/latest)。
2. 在 Assets 中下载 Windows 版 ZIP（当前版本：[v1.2.7](https://github.com/tang785-785/XiaoTang-Desktop-Pet/releases/download/v1.2.7/XiaoTangDesktopPet-Windows-v1.2.7.zip)）。
3. 解压到可写的文件夹，双击 XiaoTangDesktopPet.exe。

适用于 Windows 10/11，依赖系统 .NET Framework 4.x。若桌宠被收起，可从任务栏右下角的托盘（可能在隐藏图标内）找到它。

| 操作 | 方法 |
| --- | --- |
| 调整尺寸和透明度 | 右键托盘图标 → 大小 / 半透明 |
| 避免遮挡操作 | 右键托盘图标 → 鼠标穿透 |
| 不显示具体键位 | Ctrl + Alt + F10 |
| 修改左右键点击颜色 | 右键托盘图标 → 鼠标点击颜色 |
| 暂停动画联动 | 右键托盘图标 → 暂停键鼠联动 |
| 收起或退出 | 右键托盘图标 → 收起到托盘 / 退出 |

## 🆕 v1.2.7 · 68 键与彩色反馈

紧凑 68 键键盘保留方向键；鼠标改为白色圆润单线造型，左键和右键分别大面积亮起（默认红色、蓝色，可自行设置），桌沿、鼠标垫和键盘仍采用统一透视。原有键鼠联动及隐私设置保持不变。

## 🎨 皮肤计划

**第一款皮肤：简笔小狗 · 已上线。**

小唐的故事才刚刚开始。后续会陆续推出更多原创桌宠皮肤，敬请期待！

你希望下一只桌宠是什么样子？欢迎在 [Issues](https://github.com/tang785-785/XiaoTang-Desktop-Pet/issues) 留下你的皮肤创意。新皮肤以正式发布为准，暂不承诺上线日期。

## 🛠️ 源码与构建

本仓库直接维护 C# / WinForms 源码；不需要下载源码压缩包才能阅读或开发。使用 Windows 10/11 和系统自带的 .NET Framework 4.x C# 编译器：

```bat
git clone https://github.com/tang785-785/XiaoTang-Desktop-Pet.git
cd XiaoTang-Desktop-Pet
src\build.cmd
test\run-tests.cmd
```

编译后在仓库根目录生成 `XiaoTangDesktopPet.exe`。测试脚本运行行为、渲染及配置测试；GitHub Actions 自动构建并运行无需交互桌面的模型测试（test/run-tests.cmd --model），实际桌面交互仍在 Windows 本地验证。本地设置文件、可执行文件和发行压缩包不会进入 Git。

### 项目结构

| 路径 | 用途 |
| --- | --- |
| `src/` | Windows 桌宠、输入联动、动画、绘制与构建脚本 |
| `test/` | 自动化测试、演示帧生成 |
| `docs/assets/` | 演示动图 |
| [CHANGELOG.md](CHANGELOG.md) | 更新记录及历史源码提交 |
| [CONTRIBUTING.md](CONTRIBUTING.md) | 参与项目的指南 |
| [LICENSE](LICENSE) | MIT 开源许可证 |

### 版本管理

- `main` 保存当前可读源码，历史版本由 Git 的提交记录保存。
- [Releases](https://github.com/tang785-785/XiaoTang-Desktop-Pet/releases) 提供可直接使用的 Windows ZIP，并保留旧版下载。已发布的 v1.2.5–v1.2.7 标签及附件保持原样，不重写历史。
- 历史发布包中的真实源码已逐版补录，详见 [CHANGELOG.md](CHANGELOG.md)。后续版本直接提交源码、创建版本标签，再发布构建产物。

## 🤝 参与贡献

欢迎报告问题、提出原创皮肤建议，或提交 Pull Request。提交前请阅读 [贡献指南](CONTRIBUTING.md) 并运行测试。

本项目采用 [MIT 许可证](LICENSE)。

## ⭐ 喜欢就给小唐点个 Star 吧！

每一个 Star、每一条反馈都是继续完善小唐的动力。也欢迎把它分享给一起学习、工作、写代码的朋友。

**愿小唐成为你桌面上那个安静又可爱的伙伴。**
