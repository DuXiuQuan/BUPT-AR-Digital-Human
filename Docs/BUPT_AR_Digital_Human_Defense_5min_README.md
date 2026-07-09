# BUPT AR Digital Human 5min Defense PPT

## 生成文件

- PPT 文件：`G:\bupt333\digitalman\docs\BUPT_AR_Digital_Human_Defense_5min.pptx`
- 生成脚本：`G:\bupt333\digitalman\docs\generate_bupt_ar_defense_5min.mjs`
- 预览输出目录：`G:\bupt333\digitalman\docs\pptx_qa_preview`

## 重新生成命令

在 PowerShell 中运行：

```powershell
& "C:\Users\Ju Zexi\.cache\codex-runtimes\codex-primary-runtime\dependencies\node\bin\node.exe" "G:\bupt333\digitalman\docs\generate_bupt_ar_defense_5min.mjs"
```

## 页面结构

总页数 10 页：

1. 封面
2. 项目概述
3. 项目背景与设计目标
4. 系统总体架构
5. AR 校徽识别与数字人生成
6. 数字人模型与动作控制
7. 文本问答与语音播报
8. 关键难点与解决方案
9. 实现效果与未来展望
10. 结束答谢

每页已添加 speaker notes，适合 5 分钟答辩。

## 需要后续替换的截图占位

- 第 1 页：项目效果截图，建议替换为手机扫描校徽后数字人出现的画面。
- 第 2 页：真机 AR 效果截图。
- 第 5 页：Unity Hierarchy / Inspector 截图，重点包含 ARTrackedImageManager、Reference Image Library、BUPTLogo、AvatarPrefab。
- 第 5 页：AR 真机截图，展示数字人跟随校徽位置。
- 第 6 页：Animator 状态机截图，展示 Idle / Wave / Talking。
- 第 7 页：问答 UI 截图，展示输入问题和数字人回复。
- 第 9 页：最终效果截图，可展示完整的 AR + 文本问答 + 语音播报效果。
- 第 10 页：可选替换为现场演示二维码、项目仓库截图或最终演示图。

## QA

已运行 PPT 越界检查：`Test passed. No overflow detected.`

## 说明

语音输入未作为已实现主功能写入正文，只在未来扩展中出现，避免答辩时夸大当前稳定功能。
