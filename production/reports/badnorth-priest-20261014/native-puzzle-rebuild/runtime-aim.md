# Priest 原生法杖朝向修复

实现：主代理，仅 `BadNorthBattleAnimator.ApplyAim` 一处牧师分支。实现通道多次遇到 model capacity 错误后，由主代理接手这一小型单文件修复；前源保存在 `runtime-aim-before.cs.txt`，审查者 `/root/review_integration` 未承担实现。

原近竖直 fallback 将 LookRotation 的 up 切换为 Vector3.back，导致新原生法杖的 Sprite 平面近乎侧向摄像机。Priest 改用平面内垂直于目标向量的 `(-local.y, local.x, 0)`，保留向治疗目标前伸的轴。其他 family 的原 fallback 表达式及其余文件内容保持。

独立实际 source 四元数与朝向数学检查完成 2880 例（0..359 度、四种 XY 镜像符号、均匀/非均匀缩放），法杖平面面积非零，最小 0.66，轴向与目标 dot≥0.9999999999999998；复现旧竖直情况面积为零。最终 native QA 还覆盖逐动作、近竖直与双朝向。

未启动 Unity 或编译。此报告只证明源码与三维投影合同，不代表实际摄像机和运行时渲染已验收；以独立 REVIEW.md 和用户实际预览反馈为准。
