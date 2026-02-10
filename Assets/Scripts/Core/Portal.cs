/*
 * 文件：Portal.cs
 * 功能概述：实现 Portal 的渲染与传送逻辑，包括递归视图渲染、穿越检测、以及对穿越物体的切片参数更新。
 * 主要模块说明：
 * - 递归渲染：通过 portalCam 按 recursionLimit 递归渲染 Portal 视图。
 * - Traveller 管理：跟踪 PortalTraveller 的进入/离开，并在跨越平面时执行 Teleport。
 * - 切片与裁剪：通过 shader 参数 sliceCentre/sliceNormal/sliceOffsetDst 处理穿越物体的可视裁切，并调整 near clip plane 以避免裁剪错误。
 * 作者信息：未知（仓库未提供）
 * 创建日期：未知
 * 修改日期：2026-02-11
 * 版本记录：
 * - v1.0：创建（日期未知）
 * - v1.1：2026-02-11 统一中文注释与补全方法说明
 */

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Portal：负责与 linkedPortal 形成一对传送门，并提供渲染与传送功能。
/// </summary>
public class Portal : MonoBehaviour {
    [Header ("Main Settings")]
    /// <summary>
    /// 与当前 Portal 配对的 Portal（双向链接）。
    /// </summary>
    public Portal linkedPortal;
    /// <summary>
    /// Portal 的屏幕 MeshRenderer，用于显示 RenderTexture 以及做可见性/裁剪判定。
    /// </summary>
    public MeshRenderer screen;
    /// <summary>
    /// 递归渲染层数上限；数值越高，Portal 中看到 Portal 的层数越多，性能开销越大。
    /// </summary>
    public int recursionLimit = 5;

    [Header ("Advanced Settings")]
    /// <summary>
    /// 近裁剪平面偏移量（near clip plane offset），用于减少与 Portal 平面的深度精度/裁剪伪影。
    /// </summary>
    public float nearClipOffset = 0.05f;
    /// <summary>
    /// 当 Portal 平面距离相机过近时，不使用 oblique clip plane 的阈值，避免近距离伪影。
    /// </summary>
    public float nearClipLimit = 0.2f;

    // 私有变量
    RenderTexture viewTexture;
    Camera portalCam;
    Camera playerCam;
    Material firstRecursionMat;
    List<PortalTraveller> trackedTravellers;
    MeshFilter screenMeshFilter;

    /// <summary>
    /// Unity 生命周期：初始化相机、缓存组件、创建 Traveller 列表，并设置 screen 的显示掩码。
    /// </summary>
    /// <remarks>
    /// 参数：无。返回值：无。
    /// 可能抛出的异常：
    /// - System.NullReferenceException：当 screen 未在 Inspector 赋值，或 Portal 子物体缺少 Camera 组件时。
    /// </remarks>
    void Awake () {
        playerCam = Camera.main;
        portalCam = GetComponentInChildren<Camera> ();
        portalCam.enabled = false;
        trackedTravellers = new List<PortalTraveller> ();
        screenMeshFilter = screen.GetComponent<MeshFilter> ();
        screen.material.SetInt ("displayMask", 1);
    }

    /// <summary>
    /// Unity 生命周期：在每帧末尾处理 Traveller 的跨越检测与克隆体同步。
    /// </summary>
    /// <remarks>
    /// 参数：无。返回值：无。可能抛出的异常：无（按当前实现；若依赖对象缺失会导致 NullReferenceException）。
    /// </remarks>
    void LateUpdate () {
        HandleTravellers ();
    }

    /// <summary>
    /// 处理 trackedTravellers：检测 PortalTraveller 是否跨越 Portal 平面，跨越则执行 Teleport；未跨越则更新 graphicsClone 位置与旋转。
    /// </summary>
    /// <remarks>
    /// 参数：无。返回值：无。
    /// 可能抛出的异常：
    /// - System.NullReferenceException：linkedPortal 未设置或 traveller.graphicsClone 未初始化时。
    /// </remarks>
    void HandleTravellers () {

        for (int i = 0; i < trackedTravellers.Count; i++) {
            PortalTraveller traveller = trackedTravellers[i];
            Transform travellerT = traveller.transform;
            var m = linkedPortal.transform.localToWorldMatrix * transform.worldToLocalMatrix * travellerT.localToWorldMatrix;

            Vector3 offsetFromPortal = travellerT.position - transform.position;
            int portalSide = System.Math.Sign (Vector3.Dot (offsetFromPortal, transform.forward));
            int portalSideOld = System.Math.Sign (Vector3.Dot (traveller.previousOffsetFromPortal, transform.forward));
            // 当 traveller 从 Portal 的一侧跨越到另一侧时执行 Teleport
            if (portalSide != portalSideOld) {
                var positionOld = travellerT.position;
                var rotOld = travellerT.rotation;
                traveller.Teleport (transform, linkedPortal.transform, m.GetColumn (3), m.rotation);
                traveller.graphicsClone.transform.SetPositionAndRotation (positionOld, rotOld);
                // 由于 OnTriggerEnter/Exit 是否在下一帧触发取决于 FixedUpdate 时序，这里主动通知 linkedPortal 继续跟踪 traveller
                linkedPortal.OnTravellerEnterPortal (traveller);
                trackedTravellers.RemoveAt (i);
                i--;

            } else {
                traveller.graphicsClone.transform.SetPositionAndRotation (m.GetColumn (3), m.rotation);
                // 可选：在此处更新切片参数（当前实现选择在 Pre/PostPortalRender 统一处理）
                traveller.previousOffsetFromPortal = offsetFromPortal;
            }
        }
    }

    /// <summary>
    /// 在本帧任何 Portal 相机渲染之前调用：为所有 trackedTravellers 更新切片参数。
    /// </summary>
    /// <remarks>
    /// 参数：无。返回值：无。可能抛出的异常：无（按当前实现；缺失材质或 Shader 属性会导致 Unity 报错/异常）。
    /// </remarks>
    public void PrePortalRender () {
        foreach (var traveller in trackedTravellers) {
            UpdateSliceParams (traveller);
        }
    }

    /// <summary>
    /// 手动渲染挂在当前 Portal 下的 portalCam。
    /// </summary>
    /// <remarks>
    /// 调用时序：PrePortalRender 之后、PostPortalRender 之前。
    /// 参数：无。返回值：无。
    /// 可能抛出的异常：
    /// - System.NullReferenceException：linkedPortal/playerCam/screen 未正确初始化时。
    /// </remarks>
    public void Render () {

        // 当玩家相机看不到 linkedPortal.screen 时，跳过渲染以节省性能
        if (!CameraUtility.VisibleFromCamera (linkedPortal.screen, playerCam)) {
            return;
        }

        CreateViewTexture ();

        var localToWorldMatrix = playerCam.transform.localToWorldMatrix;
        var renderPositions = new Vector3[recursionLimit];
        var renderRotations = new Quaternion[recursionLimit];

        int startIndex = 0;
        portalCam.projectionMatrix = playerCam.projectionMatrix;
        for (int i = 0; i < recursionLimit; i++) {
            if (i > 0) {
                // 当通过当前 Portal 看不到 linkedPortal 时，无需继续递归渲染
                if (!CameraUtility.BoundsOverlap (screenMeshFilter, linkedPortal.screenMeshFilter, portalCam)) {
                    break;
                }
            }
            localToWorldMatrix = transform.localToWorldMatrix * linkedPortal.transform.worldToLocalMatrix * localToWorldMatrix;
            int renderOrderIndex = recursionLimit - i - 1;
            renderPositions[renderOrderIndex] = localToWorldMatrix.GetColumn (3);
            renderRotations[renderOrderIndex] = localToWorldMatrix.rotation;

            portalCam.transform.SetPositionAndRotation (renderPositions[renderOrderIndex], renderRotations[renderOrderIndex]);
            startIndex = renderOrderIndex;
        }

        // 将本 Portal 的 screen 设为 ShadowsOnly，使 portalCam 能“看穿”屏幕表面
        screen.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
        linkedPortal.screen.material.SetInt ("displayMask", 0);

        for (int i = startIndex; i < recursionLimit; i++) {
            portalCam.transform.SetPositionAndRotation (renderPositions[i], renderRotations[i]);
            SetNearClipPlane ();
            HandleClipping ();
            portalCam.Render ();

            if (i == startIndex) {
                linkedPortal.screen.material.SetInt ("displayMask", 1);
            }
        }

        // 恢复 screen 的阴影投射模式
        screen.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
    }

    /// <summary>
    /// 处理 Portal 视图渲染时的切片/裁剪问题：根据 portalCam 相对 Portal 的位置动态调整 traveller 与其 graphicsClone 的切片偏移。
    /// </summary>
    /// <remarks>
    /// 参数：无。返回值：无。
    /// 可能抛出的异常：
    /// - System.NullReferenceException：trackedTravellers 或 linkedPortal.trackedTravellers 中对象未正确初始化时。
    /// </remarks>
    void HandleClipping () {
        // traveller 切片时常见两类图形问题：
        // 1) Portal 背面仍会出现一条很细的 mesh “残片”
        //    理想情况下 oblique clip plane 能解决，但即便 offset 为 0 仍可能可见
        // 2) 被切片的 mesh 与 Portal 屏幕上的画面之间出现细小“接缝”
        //
        // 这里通过在 Portal 视图渲染阶段动态调整 sliceOffsetDst 来缓解上述问题。
        // 这属于经验性修正（hack）：更优雅的方式可能需要更精细的深度/裁剪策略或 shader 处理。
        const float hideDst = -1000;
        const float showDst = 1000;
        float screenThickness = linkedPortal.ProtectScreenFromClipping (portalCam.transform.position);

        foreach (var traveller in trackedTravellers) {
            if (SameSideOfPortal (traveller.transform.position, portalCamPos)) {
                // 对应问题 1：将切片面偏移到很远处以彻底隐藏背面残片
                traveller.SetSliceOffsetDst (hideDst, false);
            } else {
                // 对应问题 2：将切片面偏移到很远处以减少接缝可见性
                traveller.SetSliceOffsetDst (showDst, false);
            }

            // 保障 graphicsClone 在通过当前 Portal 可见时也被正确切片
            int cloneSideOfLinkedPortal = -SideOfPortal (traveller.transform.position);
            bool camSameSideAsClone = linkedPortal.SideOfPortal (portalCamPos) == cloneSideOfLinkedPortal;
            if (camSameSideAsClone) {
                traveller.SetSliceOffsetDst (screenThickness, true);
            } else {
                traveller.SetSliceOffsetDst (-screenThickness, true);
            }
        }

        var offsetFromPortalToCam = portalCamPos - transform.position;
        foreach (var linkedTraveller in linkedPortal.trackedTravellers) {
            var travellerPos = linkedTraveller.graphicsObject.transform.position;
            var clonePos = linkedTraveller.graphicsClone.transform.position;
            // 处理 linkedPortal 的 graphicsClone 通过当前 Portal 的可见性与切片
            bool cloneOnSameSideAsCam = linkedPortal.SideOfPortal (travellerPos) != SideOfPortal (portalCamPos);
            if (cloneOnSameSideAsCam) {
                // 对应问题 1
                linkedTraveller.SetSliceOffsetDst (hideDst, true);
            } else {
                // 对应问题 2
                linkedTraveller.SetSliceOffsetDst (showDst, true);
            }

            // 保障 linkedPortal 的 traveller 在通过当前 Portal 可见时也被正确切片
            bool camSameSideAsTraveller = linkedPortal.SameSideOfPortal (linkedTraveller.transform.position, portalCamPos);
            if (camSameSideAsTraveller) {
                linkedTraveller.SetSliceOffsetDst (screenThickness, false);
            } else {
                linkedTraveller.SetSliceOffsetDst (-screenThickness, false);
            }
        }
    }

    /// <summary>
    /// 在所有 Portal 渲染完成、但 playerCam 开始渲染之前调用：恢复 Traveller 切片参数，并保护 screen 避免与 near clip plane 互相裁剪。
    /// </summary>
    /// <remarks>
    /// 参数：无。返回值：无。可能抛出的异常：无（按当前实现）。
    /// </remarks>
    public void PostPortalRender () {
        foreach (var traveller in trackedTravellers) {
            UpdateSliceParams (traveller);
        }
        ProtectScreenFromClipping (playerCam.transform.position);
    }

    /// <summary>
    /// 创建或更新 viewTexture，并将 portalCam 输出绑定到该 RenderTexture；同时把该纹理设置到 linkedPortal.screen 的 _MainTex。
    /// </summary>
    /// <remarks>
    /// 参数：无。返回值：无。
    /// 可能抛出的异常：
    /// - System.NullReferenceException：portalCam 或 linkedPortal.screen 未初始化时。
    /// </remarks>
    void CreateViewTexture () {
        if (viewTexture == null || viewTexture.width != Screen.width || viewTexture.height != Screen.height) {
            if (viewTexture != null) {
                viewTexture.Release ();
            }
            viewTexture = new RenderTexture (Screen.width, Screen.height, 0);
            // 将 portalCam 的渲染输出写入 viewTexture
            portalCam.targetTexture = viewTexture;
            // 将 viewTexture 显示到 linkedPortal.screen
            linkedPortal.screen.material.SetTexture ("_MainTex", viewTexture);
        }
    }

    /// <summary>
    /// 动态设置 screen 的厚度与位置，使其不会与相机 near clip plane 相互裁剪（尤其是玩家穿越时）。
    /// </summary>
    /// <param name="viewPoint">观察点（通常为 Camera 的位置）。</param>
    /// <returns>计算得到的 screenThickness。</returns>
    /// <remarks>
    /// 可能抛出的异常：
    /// - System.NullReferenceException：screen 或 playerCam 未初始化时。
    /// </remarks>
    float ProtectScreenFromClipping (Vector3 viewPoint) {
        float halfHeight = playerCam.nearClipPlane * Mathf.Tan (playerCam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float halfWidth = halfHeight * playerCam.aspect;
        float dstToNearClipPlaneCorner = new Vector3 (halfWidth, halfHeight, playerCam.nearClipPlane).magnitude;
        float screenThickness = dstToNearClipPlaneCorner;

        Transform screenT = screen.transform;
        bool camFacingSameDirAsPortal = Vector3.Dot (transform.forward, transform.position - viewPoint) > 0;
        screenT.localScale = new Vector3 (screenT.localScale.x, screenT.localScale.y, screenThickness);
        screenT.localPosition = Vector3.forward * screenThickness * ((camFacingSameDirAsPortal) ? 0.5f : -0.5f);
        return screenThickness;
    }

    /// <summary>
    /// 为指定 PortalTraveller 更新切片参数（sliceCentre/sliceNormal/sliceOffsetDst），同时同步其 graphicsClone 的切片参数。
    /// </summary>
    /// <param name="traveller">需要更新切片参数的 PortalTraveller。</param>
    /// <remarks>
    /// 返回值：无。
    /// 可能抛出的异常：
    /// - System.NullReferenceException：traveller.originalMaterials/cloneMaterials 未初始化时（通常意味着尚未 EnterPortalThreshold）。
    /// </remarks>
    void UpdateSliceParams (PortalTraveller traveller) {
        // 计算 sliceNormal：用 Portal 的 forward 作为切片法线，方向由 side 决定
        int side = SideOfPortal (traveller.transform.position);
        Vector3 sliceNormal = transform.forward * -side;
        Vector3 cloneSliceNormal = linkedPortal.transform.forward * side;

        // 计算 sliceCentre：以 Portal 的位置作为切片中心
        Vector3 slicePos = transform.position;
        Vector3 cloneSlicePos = linkedPortal.transform.position;

        // 调整 sliceOffsetDst：当 playerCam 与 traveller 位于 Portal 两侧时，偏移切片面以避免切片穿透模型
        float sliceOffsetDst = 0;
        float cloneSliceOffsetDst = 0;
        float screenThickness = screen.transform.localScale.z;

        bool playerSameSideAsTraveller = SameSideOfPortal (playerCam.transform.position, traveller.transform.position);
        if (!playerSameSideAsTraveller) {
            sliceOffsetDst = -screenThickness;
        }
        bool playerSameSideAsCloneAppearing = side != linkedPortal.SideOfPortal (playerCam.transform.position);
        if (!playerSameSideAsCloneAppearing) {
            cloneSliceOffsetDst = -screenThickness;
        }

        // 写入 shader 参数（依赖材质/Shader 中存在对应属性）
        for (int i = 0; i < traveller.originalMaterials.Length; i++) {
            traveller.originalMaterials[i].SetVector ("sliceCentre", slicePos);
            traveller.originalMaterials[i].SetVector ("sliceNormal", sliceNormal);
            traveller.originalMaterials[i].SetFloat ("sliceOffsetDst", sliceOffsetDst);

            traveller.cloneMaterials[i].SetVector ("sliceCentre", cloneSlicePos);
            traveller.cloneMaterials[i].SetVector ("sliceNormal", cloneSliceNormal);
            traveller.cloneMaterials[i].SetFloat ("sliceOffsetDst", cloneSliceOffsetDst);

        }

    }

    /// <summary>
    /// 使用自定义 projectionMatrix（oblique clip plane）将 portalCam 的 near clip plane 与 Portal 平面对齐，减少透视裁剪错误。
    /// </summary>
    /// <remarks>
    /// 注意：oblique clip plane 会影响 depth buffer 精度，可能导致 screenspace AO 等屏幕空间效果出现伪影。
    /// 参数：无。返回值：无。
    /// 可能抛出的异常：无（按当前实现）。
    /// </remarks>
    void SetNearClipPlane () {
        // 学习资料（oblique near-plane clipping）：
        // http://www.terathon.com/lengyel/Lengyel-Oblique.pdf
        Transform clipPlane = transform;
        int dot = System.Math.Sign (Vector3.Dot (clipPlane.forward, transform.position - portalCam.transform.position));

        Vector3 camSpacePos = portalCam.worldToCameraMatrix.MultiplyPoint (clipPlane.position);
        Vector3 camSpaceNormal = portalCam.worldToCameraMatrix.MultiplyVector (clipPlane.forward) * dot;
        float camSpaceDst = -Vector3.Dot (camSpacePos, camSpaceNormal) + nearClipOffset;

        // 当相机非常接近 Portal 时不使用 oblique clip plane（经验结论：可能会出现视觉伪影）
        if (Mathf.Abs (camSpaceDst) > nearClipLimit) {
            Vector4 clipPlaneCameraSpace = new Vector4 (camSpaceNormal.x, camSpaceNormal.y, camSpaceNormal.z, camSpaceDst);

            // 根据新的 clip plane 更新 projectionMatrix
            // 使用 playerCam.CalculateObliqueMatrix，保证沿用 playerCam 的 fov 等设置
            portalCam.projectionMatrix = playerCam.CalculateObliqueMatrix (clipPlaneCameraSpace);
        } else {
            portalCam.projectionMatrix = playerCam.projectionMatrix;
        }
    }

    /// <summary>
    /// 将 traveller 加入 trackedTravellers，并初始化其进入 Portal 的阈值状态与 previousOffsetFromPortal。
    /// </summary>
    /// <param name="traveller">进入 Portal 触发区域的 PortalTraveller。</param>
    /// <remarks>
    /// 返回值：无。
    /// 可能抛出的异常：无（按当前实现）。
    /// </remarks>
    void OnTravellerEnterPortal (PortalTraveller traveller) {
        if (!trackedTravellers.Contains (traveller)) {
            traveller.EnterPortalThreshold ();
            traveller.previousOffsetFromPortal = traveller.transform.position - transform.position;
            trackedTravellers.Add (traveller);
        }
    }

    /// <summary>
    /// Unity 触发器回调：当 Collider 进入触发区域时尝试注册 PortalTraveller。
    /// </summary>
    /// <param name="other">进入触发区域的 Collider。</param>
    /// <remarks>
    /// 返回值：无。可能抛出的异常：无（按当前实现）。
    /// </remarks>
    void OnTriggerEnter (Collider other) {
        var traveller = other.GetComponent<PortalTraveller> ();
        if (traveller) {
            OnTravellerEnterPortal (traveller);
        }
    }

    /// <summary>
    /// Unity 触发器回调：当 Collider 离开触发区域时取消注册 PortalTraveller（若不是 Teleport 导致的离开）。
    /// </summary>
    /// <param name="other">离开触发区域的 Collider。</param>
    /// <remarks>
    /// 返回值：无。可能抛出的异常：无（按当前实现）。
    /// </remarks>
    void OnTriggerExit (Collider other) {
        var traveller = other.GetComponent<PortalTraveller> ();
        if (traveller && trackedTravellers.Contains (traveller)) {
            traveller.ExitPortalThreshold ();
            trackedTravellers.Remove (traveller);
        }
    }

    /*
     ** 辅助/便捷方法：
     */

    /// <summary>
    /// 计算位置 pos 位于 Portal 平面的哪一侧（基于 Portal 的 transform.forward）。
    /// </summary>
    /// <param name="pos">世界坐标位置。</param>
    /// <returns>侧向符号：-1/0/1。</returns>
    /// <remarks>
    /// 可能抛出的异常：无（按当前实现）。
    /// </remarks>
    int SideOfPortal (Vector3 pos) {
        return System.Math.Sign (Vector3.Dot (pos - transform.position, transform.forward));
    }

    /// <summary>
    /// 判断两个位置 posA、posB 是否位于 Portal 平面的同一侧。
    /// </summary>
    /// <param name="posA">世界坐标位置 A。</param>
    /// <param name="posB">世界坐标位置 B。</param>
    /// <returns>同侧返回 true，否则返回 false。</returns>
    /// <remarks>
    /// 可能抛出的异常：无（按当前实现）。
    /// </remarks>
    bool SameSideOfPortal (Vector3 posA, Vector3 posB) {
        return SideOfPortal (posA) == SideOfPortal (posB);
    }

    /// <summary>
    /// 获取 portalCam 的世界坐标位置。
    /// </summary>
    /// <remarks>
    /// 返回值：portalCam.transform.position。
    /// 可能抛出的异常：System.NullReferenceException（portalCam 未初始化时）。
    /// </remarks>
    Vector3 portalCamPos {
        get {
            return portalCam.transform.position;
        }
    }

    /// <summary>
    /// Unity 编辑器回调：当 Inspector 属性变更时，确保 linkedPortal 的反向引用指回当前 Portal。
    /// </summary>
    /// <remarks>
    /// 参数：无。返回值：无。可能抛出的异常：无（按当前实现）。
    /// </remarks>
    void OnValidate () {
        if (linkedPortal != null) {
            linkedPortal.linkedPortal = this;
        }
    }
}
