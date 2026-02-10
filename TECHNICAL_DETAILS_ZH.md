# 技术细节总结（Portals）

## 目录
- [1. 模块概览](#1-模块概览)
- [2. Core 模块](#2-core-模块)
- [3. Demo 模块](#3-demo-模块)
- [4. Shaders（切片与显示）](#4-shaders切片与显示)
- [5. API 接口说明](#5-api-接口说明)
- [6. 关键技术决策与权衡](#6-关键技术决策与权衡)
- [7. 技术难点与已知问题](#7-技术难点与已知问题)

## 1. 模块概览
- **项目类型**：Unity 场景示例（Portal 渲染与穿越逻辑），无服务端、无网络层 API。
- **目录划分**：
  - Core：Portal 核心逻辑与相机/可见性工具（[Portal.cs](file:///d:/unity/Portals/Assets/Scripts/Core/Portal.cs)、[CameraUtility.cs](file:///d:/unity/Portals/Assets/Scripts/Core/CameraUtility.cs)、[MainCamera.cs](file:///d:/unity/Portals/Assets/Scripts/Core/MainCamera.cs)、[PortalTraveller.cs](file:///d:/unity/Portals/Assets/Scripts/Core/PortalTraveller.cs)）。
  - Demo：示例控制器、示例生成器与云测试脚本（[FPSController.cs](file:///d:/unity/Portals/Assets/Scripts/Demo/FPSController.cs)、[CloudTest.cs](file:///d:/unity/Portals/Assets/Scripts/Demo/CloudTest.cs) 等）。
  - Shaders：Portal 屏幕显示与 Traveller 切片相关 shader（[Portal.shader](file:///d:/unity/Portals/Assets/Scripts/Core/Shaders/Portal.shader)、[Slice.shader](file:///d:/unity/Portals/Assets/Scripts/Core/Shaders/Slice.shader)）。

## 2. Core 模块

### 2.1 Portal（渲染与传送）
- **职责**：维护与 `linkedPortal` 的配对关系，跟踪 `PortalTraveller`，在跨越 Portal 平面时执行 `Teleport`，并使用 `portalCam` 渲染 Portal 视图（[Portal.cs](file:///d:/unity/Portals/Assets/Scripts/Core/Portal.cs#L23-L189)）。
- **渲染三阶段调度**：
  - `PrePortalRender()`：渲染前为所有 traveller 更新切片参数（[Portal.cs:L120-L130](file:///d:/unity/Portals/Assets/Scripts/Core/Portal.cs#L120-L130)）。
  - `Render()`：递归渲染 Portal 视图并写入 `RenderTexture`（[Portal.cs:L141-L189](file:///d:/unity/Portals/Assets/Scripts/Core/Portal.cs#L141-L189)）。
  - `PostPortalRender()`：渲染后恢复切片参数并处理 screen 厚度防裁剪（[Portal.cs:L254-L265](file:///d:/unity/Portals/Assets/Scripts/Core/Portal.cs#L254-L265)）。
- **递归渲染算法**：
  - 以 `recursionLimit` 作为上限，逐层计算 `localToWorldMatrix` 并缓存每层的渲染位置/旋转（[Portal.cs:L150-L170](file:///d:/unity/Portals/Assets/Scripts/Core/Portal.cs#L150-L170)）。
  - 通过可见性裁剪提前终止递归：当 `linkedPortal` 通过当前 Portal 不可见时退出（依赖 `CameraUtility.BoundsOverlap`，见 [Portal.cs:L156-L170](file:///d:/unity/Portals/Assets/Scripts/Core/Portal.cs#L156-L170) 与 [CameraUtility.cs:L51-L81](file:///d:/unity/Portals/Assets/Scripts/Core/CameraUtility.cs#L51-L81)）。
- **Traveller 跨越检测与传送**：
  - 用 `previousOffsetFromPortal` 与当前 `offsetFromPortal` 的符号变化判断是否跨越 Portal 平面（[Portal.cs:L98-L116](file:///d:/unity/Portals/Assets/Scripts/Core/Portal.cs#L98-L116)）。
  - 跨越后调用 `PortalTraveller.Teleport(...)` 并将 traveller 从 `trackedTravellers` 移除，同时主动通知 `linkedPortal` 继续跟踪（避免依赖 FixedUpdate/Trigger 时序，见 [Portal.cs:L101-L110](file:///d:/unity/Portals/Assets/Scripts/Core/Portal.cs#L101-L110)）。
- **算法复杂度**：
  - `HandleTravellers()`：O(T)，T 为当前 `trackedTravellers` 数量（[Portal.cs:L91-L118](file:///d:/unity/Portals/Assets/Scripts/Core/Portal.cs#L91-L118)）。
  - `Render()`：最坏 O(R) 次相机渲染，R=`recursionLimit`（[Portal.cs:L141-L189](file:///d:/unity/Portals/Assets/Scripts/Core/Portal.cs#L141-L189)）。

### 2.2 近裁剪与切片策略
- **Oblique near clip plane**：通过 `playerCam.CalculateObliqueMatrix` 将 `portalCam` 的 near clip plane 对齐 Portal 平面，以降低“看穿”时的裁剪错误（[Portal.cs:L357-L385](file:///d:/unity/Portals/Assets/Scripts/Core/Portal.cs#L357-L385)）。
  - **权衡**：会降低 depth buffer 精度，可能影响 screenspace AO 等屏幕空间效果（[Portal.cs:L360-L381](file:///d:/unity/Portals/Assets/Scripts/Core/Portal.cs#L360-L381)）。
  - **保护阈值**：当相机过近时（`nearClipLimit`）回退到 `playerCam.projectionMatrix`，减少近距离伪影（[Portal.cs:L375-L384](file:///d:/unity/Portals/Assets/Scripts/Core/Portal.cs#L375-L384)）。
- **切片参数写入**：为 traveller 与 clone 写入 `sliceCentre/sliceNormal/sliceOffsetDst`，由 shader 执行裁剪（[Portal.cs:L310-L355](file:///d:/unity/Portals/Assets/Scripts/Core/Portal.cs#L310-L355)）。
- **渲染期裁剪修正（经验性 hack）**：`HandleClipping()` 通过 `hideDst/showDst` 与 `screenThickness` 动态调整切片偏移，减少残片/接缝（[Portal.cs:L191-L252](file:///d:/unity/Portals/Assets/Scripts/Core/Portal.cs#L191-L252)）。

### 2.3 CameraUtility（可见性与屏幕矩形）
- **Renderer 可见性测试**：`VisibleFromCamera(renderer, camera)` 通过 frustum planes + AABB 测试（[CameraUtility.cs:L36-L49](file:///d:/unity/Portals/Assets/Scripts/Core/CameraUtility.cs#L36-L49)）。
- **投影矩形重叠**：`BoundsOverlap(nearObject, farObject, camera)` 计算两个 bounds 的 viewport MinMax3D 并判断重叠（[CameraUtility.cs:L51-L81](file:///d:/unity/Portals/Assets/Scripts/Core/CameraUtility.cs#L51-L81)）。
- **角点投影**：`GetScreenRectFromBounds(...)` 投影 bounds 8 个角点（常数 8），并对相机后方点做 clamp 纠正（[CameraUtility.cs:L83-L124](file:///d:/unity/Portals/Assets/Scripts/Core/CameraUtility.cs#L83-L124)）。
- **复杂度**：上述计算均为 O(1)（常数角点数量 8）。

### 2.4 MainCamera（渲染时序）
- **渲染驱动点**：在 `OnPreCull()`（主相机剔除前）依序调用所有 Portal 的三阶段渲染，保证 Portal 画面在主相机渲染前完成（[MainCamera.cs:L38-L59](file:///d:/unity/Portals/Assets/Scripts/Core/MainCamera.cs#L38-L59)）。

### 2.5 PortalTraveller（可穿越对象基类）
- **核心抽象**：提供 `Teleport(...)` 可重写点，以及 `graphicsClone` 的创建/激活/隐藏，并缓存材质数组用于切片参数写入（[PortalTraveller.cs:L46-L115](file:///d:/unity/Portals/Assets/Scripts/Core/PortalTraveller.cs#L46-L115)）。
- **性能注意**：`GetMaterials()` 访问 `renderer.materials` 会触发材质实例化（Unity 行为），大量对象时可能增加内存与 GC 压力（[PortalTraveller.cs:L117-L135](file:///d:/unity/Portals/Assets/Scripts/Core/PortalTraveller.cs#L117-L135)）。

## 3. Demo 模块

### 3.1 FPSController（CharacterController 第一人称）
- **移动/重力/跳跃**：手动累计 `verticalVelocity` 并通过 `controller.Move` 应用；支持 coyote time（0.15s）提升手感（[FPSController.cs:L100-L141](file:///d:/unity/Portals/Assets/Scripts/Demo/FPSController.cs#L100-L141)）。
- **视角平滑**：`SmoothDampAngle` 平滑 yaw/pitch（[FPSController.cs:L153-L160](file:///d:/unity/Portals/Assets/Scripts/Demo/FPSController.cs#L153-L160)）。
- **传送时速度变换**：`Teleport` 中将 `velocity` 从 `fromPortal` 坐标系转换到 `toPortal` 坐标系，并修正 yaw 连贯性（[FPSController.cs:L164-L185](file:///d:/unity/Portals/Assets/Scripts/Demo/FPSController.cs#L164-L185)）。

### 3.2 CloudTest（球面采样与实例生成）
- **采样方法**：使用 `goldenRatio` 与 `angleIncrement` 生成近似均匀的球面 azimuth 分布（Fibonacci sphere 思路），并通过 `inclination=acos(...)` 做高度映射（[CloudTest.cs:L71-L103](file:///d:/unity/Portals/Assets/Scripts/Demo/CloudTest.cs#L71-L103)）。
- **复杂度**：O(numViewDirections + numClouds)（[CloudTest.cs:L74-L103](file:///d:/unity/Portals/Assets/Scripts/Demo/CloudTest.cs#L74-L103)）。

## 4. Shaders（切片与显示）

### 4.1 Portal.shader（Portal 屏幕显示）
- **displayMask**：脚本写入的开关，用于在 `_MainTex` 与 `_InactiveColour` 间切换（[Portal.shader:L45-L67](file:///d:/unity/Portals/Assets/Scripts/Core/Shaders/Portal.shader#L45-L67)）。
- **采样方式**：通过 `ComputeScreenPos` 得到屏幕坐标，再除以 w 得到 uv（[Portal.shader:L50-L66](file:///d:/unity/Portals/Assets/Scripts/Core/Shaders/Portal.shader#L50-L66)）。

### 4.2 Slice.shader（半空间裁剪切片）
- **切片参数**：`sliceNormal/sliceCentre/sliceOffsetDst` 为世界空间参数（[Slice.shader:L51-L56](file:///d:/unity/Portals/Assets/Scripts/Core/Shaders/Slice.shader#L51-L56)）。
- **关键裁剪表达式**：`clip(dot(offsetToSliceCentre, sliceNormal))`，相当于基于平面的半空间裁剪（[Slice.shader:L63-L66](file:///d:/unity/Portals/Assets/Scripts/Core/Shaders/Slice.shader#L63-L66)）。

## 5. API 接口说明
- **HTTP/网络 API**：无。本项目为 Unity 客户端示例，代码中未实现请求方法/路径/错误码等服务端接口定义。
- **脚本级“接口”（公共方法）**：Portal 的 `PrePortalRender/Render/PostPortalRender` 构成内部渲染管线接口（[Portal.cs:L120-L189](file:///d:/unity/Portals/Assets/Scripts/Core/Portal.cs#L120-L189)）。

## 6. 关键技术决策与权衡
- **Portal 渲染时序选在 OnPreCull**：确保 Portal 视图在主相机渲染前准备完成，避免一帧延迟与视觉撕裂（[MainCamera.cs:L38-L59](file:///d:/unity/Portals/Assets/Scripts/Core/MainCamera.cs#L38-L59)）。
- **递归渲染 + 可见性裁剪**：用 `recursionLimit` 控制成本，并通过 `BoundsOverlap` 提前终止递归，降低不必要的 portalCam.Render 调用（[Portal.cs:L150-L170](file:///d:/unity/Portals/Assets/Scripts/Core/Portal.cs#L150-L170)，[CameraUtility.cs:L51-L81](file:///d:/unity/Portals/Assets/Scripts/Core/CameraUtility.cs#L51-L81)）。
- **切片依赖材质属性名**：脚本直接写入 `sliceCentre/sliceNormal/sliceOffsetDst`（字符串形式），实现简单但对 Shader 属性命名强耦合（[Portal.cs:L343-L351](file:///d:/unity/Portals/Assets/Scripts/Core/Portal.cs#L343-L351)，[Slice.shader:L24-L26](file:///d:/unity/Portals/Assets/Scripts/Core/Shaders/Slice.shader#L24-L26)）。

## 7. 技术难点与已知问题
- **切片残片/接缝**：`HandleClipping()` 目前是经验性 hack，依赖 `hideDst/showDst` 等常量；不同模型/尺度/相机参数下可能仍会出现伪影（[Portal.cs:L199-L218](file:///d:/unity/Portals/Assets/Scripts/Core/Portal.cs#L199-L218)）。
  - **建议**：若要提升鲁棒性，可从两条线并行评估：① 更稳健的 oblique clip plane/深度策略；② 在 Slice.shader 中引入更精确的厚度/双面裁剪策略，减少对极端偏移量的依赖（参考 [Portal.cs:L357-L385](file:///d:/unity/Portals/Assets/Scripts/Core/Portal.cs#L357-L385) 与 [Slice.shader:L63-L66](file:///d:/unity/Portals/Assets/Scripts/Core/Shaders/Slice.shader#L63-L66)）。
- **材质实例化开销**：`PortalTraveller.GetMaterials()` 访问 `renderer.materials` 会实例化材质，频繁进入/离开 Portal 或大量 traveller 时可能带来内存增长（[PortalTraveller.cs:L117-L135](file:///d:/unity/Portals/Assets/Scripts/Core/PortalTraveller.cs#L117-L135)）。
  - **建议**：若不需要 per-instance 材质修改，可考虑改用 `sharedMaterials`（需评估对切片参数写入是否可接受），或缓存材质引用并避免重复收集。

