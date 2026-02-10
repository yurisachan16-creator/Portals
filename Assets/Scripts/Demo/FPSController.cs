/*
 * 文件：FPSController.cs
 * 功能概述：第一人称角色控制器示例（基于 CharacterController），支持行走/奔跑/跳跃与鼠标视角，并能作为 PortalTraveller 穿越 Portal。
 * 主要模块说明：
 * - 移动：根据 Horizontal/Vertical 输入计算目标速度，使用 SmoothDamp 平滑速度变化。
 * - 重力/跳跃：手动累计 verticalVelocity 并通过 controller.Move 应用；支持“宽限时间”跳跃（coyote time）。
 * - 视角：根据 Mouse X/Y 调整 yaw/pitch，并使用 SmoothDampAngle 平滑旋转。
 * - Teleport：在穿越 Portal 时修正 yaw 并转换 velocity 到目标 Portal 的坐标系。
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
/// FPSController：可穿越 Portal 的第一人称角色控制器示例。
/// </summary>
public class FPSController : PortalTraveller {

    /// <summary>步行速度（单位：米/秒）。</summary>
    public float walkSpeed = 3;
    /// <summary>奔跑速度（单位：米/秒）。</summary>
    public float runSpeed = 6;
    /// <summary>移动速度平滑时间（SmoothDamp）。</summary>
    public float smoothMoveTime = 0.1f;
    /// <summary>跳跃初速度（单位：米/秒）。</summary>
    public float jumpForce = 8;
    /// <summary>重力加速度（单位：米/秒²），以手动方式累积到 verticalVelocity。</summary>
    public float gravity = 18;

    /// <summary>是否在 Start 时锁定鼠标光标。</summary>
    public bool lockCursor;
    /// <summary>鼠标灵敏度（影响 yaw/pitch 的增量）。</summary>
    public float mouseSensitivity = 10;
    /// <summary>pitch 的最小/最大角度限制（度）。</summary>
    public Vector2 pitchMinMax = new Vector2 (-40, 85);
    /// <summary>旋转平滑时间（SmoothDampAngle）。</summary>
    public float rotationSmoothTime = 0.1f;

    CharacterController controller;
    Camera cam;
    /// <summary>水平角（度）。</summary>
    public float yaw;
    /// <summary>俯仰角（度）。</summary>
    public float pitch;
    float smoothYaw;
    float smoothPitch;

    float yawSmoothV;
    float pitchSmoothV;
    float verticalVelocity;
    Vector3 velocity;
    Vector3 smoothV;
    Vector3 rotationSmoothVelocity;
    Vector3 currentRotation;

    bool jumping;
    float lastGroundedTime;
    bool disabled;

    /// <summary>
    /// Unity 生命周期：初始化 Camera/CharacterController 引用，并设置初始 yaw/pitch 与光标锁定状态。
    /// </summary>
    /// <remarks>
    /// 参数：无。返回值：无。
    /// 可能抛出的异常：
    /// - System.NullReferenceException：场景缺少 Camera.main 或本对象缺少 CharacterController 组件时。
    /// </remarks>
    void Start () {
        cam = Camera.main;
        if (lockCursor) {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        controller = GetComponent<CharacterController> ();

        yaw = transform.eulerAngles.y;
        pitch = cam.transform.localEulerAngles.x;
        smoothYaw = yaw;
        smoothPitch = pitch;
    }

    /// <summary>
    /// Unity 生命周期：处理输入、移动/跳跃/重力与视角旋转；可通过按键切换暂停/调试。
    /// </summary>
    /// <remarks>
    /// 参数：无。返回值：无。
    /// 可能抛出的异常：无（按当前实现；缺失组件会导致 NullReferenceException）。
    /// 关键配置项说明：
    /// - 0.15f：coyote time（离地宽限时间），允许玩家在离地后短时间内仍可跳跃。
    /// - 5：鼠标输入“异常大幅度”过滤阈值，用于启动时抑制镜头突变（示例 hack）。
    /// </remarks>
    void Update () {
        if (Input.GetKeyDown (KeyCode.P)) {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Debug.Break ();
        }
        if (Input.GetKeyDown (KeyCode.O)) {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            disabled = !disabled;
        }

        if (disabled) {
            return;
        }

        Vector2 input = new Vector2 (Input.GetAxisRaw ("Horizontal"), Input.GetAxisRaw ("Vertical"));

        Vector3 inputDir = new Vector3 (input.x, 0, input.y).normalized;
        Vector3 worldInputDir = transform.TransformDirection (inputDir);

        float currentSpeed = (Input.GetKey (KeyCode.LeftShift)) ? runSpeed : walkSpeed;
        Vector3 targetVelocity = worldInputDir * currentSpeed;
        velocity = Vector3.SmoothDamp (velocity, targetVelocity, ref smoothV, smoothMoveTime);

        verticalVelocity -= gravity * Time.deltaTime;
        velocity = new Vector3 (velocity.x, verticalVelocity, velocity.z);

        var flags = controller.Move (velocity * Time.deltaTime);
        if (flags == CollisionFlags.Below) {
            jumping = false;
            lastGroundedTime = Time.time;
            verticalVelocity = 0;
        }

        if (Input.GetKeyDown (KeyCode.Space)) {
            float timeSinceLastTouchedGround = Time.time - lastGroundedTime;
            if (controller.isGrounded || (!jumping && timeSinceLastTouchedGround < 0.15f)) {
                jumping = true;
                verticalVelocity = jumpForce;
            }
        }

        float mX = Input.GetAxisRaw ("Mouse X");
        float mY = Input.GetAxisRaw ("Mouse Y");

        // 非常粗糙的 hack：用于防止游戏启动瞬间相机突然向下摆动（过滤异常大的鼠标输入）
        float mMag = Mathf.Sqrt (mX * mX + mY * mY);
        if (mMag > 5) {
            mX = 0;
            mY = 0;
        }

        yaw += mX * mouseSensitivity;
        pitch -= mY * mouseSensitivity;
        pitch = Mathf.Clamp (pitch, pitchMinMax.x, pitchMinMax.y);
        smoothPitch = Mathf.SmoothDampAngle (smoothPitch, pitch, ref pitchSmoothV, rotationSmoothTime);
        smoothYaw = Mathf.SmoothDampAngle (smoothYaw, yaw, ref yawSmoothV, rotationSmoothTime);

        transform.eulerAngles = Vector3.up * smoothYaw;
        cam.transform.localEulerAngles = Vector3.right * smoothPitch;

    }

    /// <summary>
    /// 穿越 Portal 时的传送处理：设置位置后修正 yaw/smoothYaw，并将 velocity 转换到目标 Portal 坐标系。
    /// </summary>
    /// <param name="fromPortal">源 Portal。</param>
    /// <param name="toPortal">目标 Portal。</param>
    /// <param name="pos">传送后的世界坐标位置。</param>
    /// <param name="rot">传送后的世界坐标旋转。</param>
    /// <remarks>
    /// 返回值：无。
    /// 可能抛出的异常：无（按当前实现）。
    /// 注意事项：Physics.SyncTransforms 用于同步 Transform 变化，避免随后的物理查询/碰撞使用旧数据。
    /// </remarks>
    public override void Teleport (Transform fromPortal, Transform toPortal, Vector3 pos, Quaternion rot) {
        transform.position = pos;
        Vector3 eulerRot = rot.eulerAngles;
        float delta = Mathf.DeltaAngle (smoothYaw, eulerRot.y);
        yaw += delta;
        smoothYaw += delta;
        transform.eulerAngles = Vector3.up * smoothYaw;
        velocity = toPortal.TransformVector (fromPortal.InverseTransformVector (velocity));
        Physics.SyncTransforms ();
    }

}
