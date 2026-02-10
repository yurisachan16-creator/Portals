/*
 * 文件：Spawner.cs
 * 功能概述：简单生成器示例：可在 Start 自动生成一次，或按 Space 键生成 prefab。
 * 主要模块说明：
 * - Start：根据 spawnAtStart 决定是否立即 Spawn。
 * - Update：监听 KeyCode.Space 触发 Spawn。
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
/// Spawner：用于演示在场景中实例化 prefab 的简单脚本。
/// </summary>
public class Spawner : MonoBehaviour {

    /// <summary>
    /// 是否在 Start 时自动生成一次。
    /// </summary>
    public bool spawnAtStart;
    /// <summary>
    /// 需要生成的预制体（prefab）。
    /// </summary>
    public GameObject prefab;

    /// <summary>
    /// Unity 生命周期：输出提示日志，并按配置决定是否立即生成。
    /// </summary>
    /// <remarks>
    /// 参数：无。返回值：无。
    /// 可能抛出的异常：System.NullReferenceException（prefab 未赋值时 Instantiate 会报错/异常）。
    /// </remarks>
    void Start () {
        Debug.Log ("Press Space to spawn cubes");
        if (spawnAtStart) {
            Spawn ();
        }
    }

    /// <summary>
    /// Unity 生命周期：监听 KeyCode.Space 触发 Spawn。
    /// </summary>
    /// <remarks>
    /// 参数：无。返回值：无。
    /// 可能抛出的异常：无（按当前实现；prefab 为 null 时 Spawn 内会报错/异常）。
    /// </remarks>
    void Update () {
        if (Input.GetKeyDown (KeyCode.Space)) {
            Spawn ();
        }
    }

    /// <summary>
    /// 在当前 Transform 的位置与旋转处实例化 prefab。
    /// </summary>
    /// <remarks>
    /// 参数：无。返回值：无。
    /// 可能抛出的异常：System.NullReferenceException（prefab 未赋值时）。
    /// </remarks>
    void Spawn () {
        Instantiate (prefab, transform.position, transform.rotation);
    }
}
