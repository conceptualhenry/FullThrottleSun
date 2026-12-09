using NUnit.Framework;
using UnityEngine;
using System.Collections.Generic;

public class AssetSpawner : MonoBehaviour
{
    [SerializeField] List<GameObject> assets;
    void Start()
    {
        Instantiate(assets[Random.Range(0, assets.Count)], this.transform.position, Quaternion.identity, this.transform);
    }
}
