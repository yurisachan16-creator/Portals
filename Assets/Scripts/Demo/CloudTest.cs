/*
 * 文件：CloudTest.cs
 * 功能概述：云朵分布示例：使用近似均匀的球面采样（基于 goldenRatio 的增量法）生成 cloudPrefab 视点标记，并随机生成 numClouds 个 cloudCorePrefab。
 * 主要模块说明：
 * - 视点方向采样：在球面上生成 numViewDirections 个方向，用于可视化或测试。
 * - 云核心生成：使用 System.Random(seed) 生成随机 t，并映射到球面坐标。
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
/// CloudTest：云朵生成与球面分布示例（非生产代码）。
/// </summary>
public class CloudTest : MonoBehaviour {
    /// <summary>
    /// 球面采样的方向数量（越大越密集，生成开销越高）。
    /// </summary>
    public int numViewDirections = 100;
    /// <summary>
    /// 随机生成的云核心数量。
    /// </summary>
    public int numClouds = 10;
    /// <summary>
    /// 云核心随机种子（randomizeCloudSeed 为 true 时会被覆盖）。
    /// </summary>
    public int cloudSpawnSeed;
    /// <summary>
    /// 是否随机化云核心种子。
    /// </summary>
    public bool randomizeCloudSeed;

    /// <summary>
    /// 生成半径（单位：米）。
    /// </summary>
    public float spawnRadius = 10;
    [Range (0, 1)]
    /// <summary>
    /// 起始高度参数（0~1）：用于将采样限制到球冠/半球（通过 inclination 的计算体现）。
    /// </summary>
    public float startHeight;
    /// <summary>
    /// 用于可视化方向的云 prefab。
    /// </summary>
    public GameObject cloudPrefab;
    /// <summary>
    /// 用于表示云核心的 prefab（CloudCoreTest）。
    /// </summary>
    public GameObject cloudCorePrefab;

    /// <summary>
    /// Unity 生命周期：生成方向标记与云核心实例。
    /// </summary>
    /// <remarks>
    /// 参数：无。返回值：无。
    /// 可能抛出的异常：
    /// - System.NullReferenceException：cloudPrefab/cloudCorePrefab 未赋值时 Instantiate 会报错/异常。
    /// 算法说明（球面采样）：
    /// - 使用 goldenRatio 与 angleIncrement 生成近似均匀的 azimuth 分布（常见于 Fibonacci sphere 采样）。
    /// - inclination 通过 acos 映射，使点在球面上的分布更均匀；startHeight 用于限制采样高度范围。
    /// </remarks>
    void Start () {
        
        float goldenRatio = (1 + Mathf.Sqrt (5)) / 2;
        float angleIncrement = Mathf.PI * 2 * goldenRatio;

        for (int i = 0; i < numViewDirections; i++) {
            float t = (float) i / numViewDirections;
            float inclination = Mathf.Acos (1 - (1 - startHeight) * t);
            float azimuth = angleIncrement * i;

            float x = Mathf.Sin (inclination) * Mathf.Sin (azimuth);
            float y = Mathf.Cos (inclination);
            float z = Mathf.Sin (inclination) * Mathf.Cos (azimuth);

            var g = Instantiate (cloudPrefab, transform.position + new Vector3 (x, y, z) * spawnRadius, Quaternion.identity, transform);
        }

        if (randomizeCloudSeed) {
            // -10000~10000：示例范围，用于方便测试不同分布；并非安全相关随机数
            cloudSpawnSeed = Random.Range (-10000, 10000);
        }
        var prng = new System.Random (cloudSpawnSeed);

        for (int i = 0; i < numClouds; i++) {
            float t = (float) prng.NextDouble ();
            float inclination = Mathf.Acos (1 - (1 - startHeight) * t);
            float azimuth = angleIncrement * i;

            float x = Mathf.Sin (inclination) * Mathf.Sin (azimuth);
            float y = Mathf.Cos (inclination);
            float z = Mathf.Sin (inclination) * Mathf.Cos (azimuth);

            var g = Instantiate (cloudCorePrefab, transform.position + new Vector3 (x, y, z) * spawnRadius, Quaternion.identity, transform);
        }
    }
}
