using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public static class Art
{
    static readonly Dictionary<string, Mesh> meshes = new();
    static readonly Dictionary<string, Stack<GameObject>> pool = new();
    static Transform shelf;

    public static Material Palette => Resources.Load<Material>("Art/M_Palette");
    public static Material Flat => Resources.Load<Material>("Art/M_Flat");

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear()
    {
        meshes.Clear();
        pool.Clear();
    }

    public static Mesh Mesh(string name)
    {
        if (meshes.TryGetValue(name, out var m) && m) return m;
        var prefab = Resources.Load<GameObject>("Models/" + name);
        return meshes[name] = prefab ? prefab.GetComponentInChildren<MeshFilter>().sharedMesh : null;
    }

    public static GameObject Get(string name, Transform parent)
    {
        GameObject go = null;
        if (pool.TryGetValue(name, out var stack)) while (stack.Count > 0 && !go) go = stack.Pop();
        if (!go)
        {
            go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.GetComponent<MeshFilter>().sharedMesh = Mesh(name);
            go.GetComponent<MeshRenderer>().sharedMaterial = Palette;
        }
        go.transform.SetParent(parent, false);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;
        go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
        go.SetActive(true);
        return go;
    }

    public static void Free(GameObject go)
    {
        if (!go) return;
        if (!shelf) shelf = new GameObject("Shelf").transform;
        for (int i = go.transform.childCount - 1; i >= 0; i--) Free(go.transform.GetChild(i).gameObject);
        go.SetActive(false);
        go.transform.SetParent(shelf, false);
        if (!go.GetComponent<MeshFilter>()) { Object.Destroy(go); return; }
        if (!pool.TryGetValue(go.name, out var s)) pool[go.name] = s = new Stack<GameObject>();
        s.Push(go);
    }
}
