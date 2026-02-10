/*
 * 文件：Car.cs
 * 功能概述：示例 Traveller（汽车）：沿 forward 自动移动，并可通过按键切换行驶/停止。
 * 主要模块说明：
 * - Update：根据 speed 推进位置，并通过 SmoothDamp 平滑逼近 targetSpeed。
 * - 输入：按下 KeyCode.C 在 maxSpeed 与 0 之间切换。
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
/// Car：PortalTraveller 示例实现，演示穿越 Portal 时仅需继承 PortalTraveller 即可获得基本传送/切片支持。
/// </summary>
public class Car : PortalTraveller {
    /// <summary>
    /// 最大速度（单位：米/秒）。
    /// </summary>
    public float maxSpeed = 1;
    /// <summary>
    /// 当前速度（平滑后的值）。
    /// </summary>
    float speed;
    /// <summary>
    /// 目标速度（0 或 maxSpeed）。
    /// </summary>
    float targetSpeed;
    /// <summary>
    /// SmoothDamp 的速度引用参数（Unity API 要求以 ref 传入）。
    /// </summary>
    float smoothV;

    /// <summary>
    /// Unity 生命周期：初始化 targetSpeed，并输出按键提示。
    /// </summary>
    /// <remarks>
    /// 参数：无。返回值：无。可能抛出的异常：无（按当前实现）。
    /// </remarks>
    void Start () {
        Debug.Log ("Press C to stop/start car");
        targetSpeed = maxSpeed;
    }

    /// <summary>
    /// Unity 生命周期：推进车辆位置，并根据输入切换目标速度。
    /// </summary>
    /// <remarks>
    /// 参数：无。返回值：无。
    /// 可能抛出的异常：无（按当前实现）。
    /// 注意事项：SmoothDamp 的 smoothTime 使用 0.5f，值越小响应越快但更不平滑。
    /// </remarks>
    void Update () {
        float moveDst = Time.deltaTime * speed;
        transform.position += transform.forward * Time.deltaTime * speed;

        if (Input.GetKeyDown (KeyCode.C)) {
            targetSpeed = (targetSpeed == 0) ? maxSpeed : 0;
        }
        speed = Mathf.SmoothDamp (speed, targetSpeed, ref smoothV, .5f);
    }
}
