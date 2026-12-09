using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Isolated pose authoring: clone of the hero in a preview scene, sample clips, apply bone
// offsets about model axes, render side/front/iso strips.
public static class PoseLab
{
    public static Scene scene;
    public static GameObject model;      // Skinned_Mesh_0 (clip root)
    public static Transform modelRoot;   // clone of CharacterModel
    public static Dictionary<string, Transform> bones = new Dictionary<string, Transform>();
    static Camera cam;
    public static readonly Vector3 Offset = new Vector3(0, -500, 0);
    static List<GameObject> spawned = new List<GameObject>();

    public static void Setup()
    {
        if (model != null) return;
        scene = SceneManager.GetActiveScene();
        var src = GameObject.Find("Player").transform.Find("CharacterModel").gameObject;
        var clone = Object.Instantiate(src);
        clone.name = "PoseLabModel"; spawned.Add(clone);
        
        foreach (var mb in clone.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(mb);
        foreach (var a in clone.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(a);
        foreach (var c in clone.GetComponentsInChildren<Camera>(true)) Object.DestroyImmediate(c.gameObject);
        foreach (var l in clone.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(l.gameObject);
        clone.transform.SetPositionAndRotation(Offset, Quaternion.identity);
        modelRoot = clone.transform;
        foreach (var tr in clone.GetComponentsInChildren<Transform>(true)) if (tr.name == "root") { model = tr.parent.gameObject; break; }
        foreach (var t in model.GetComponentsInChildren<Transform>(true))
            if (!bones.ContainsKey(t.name)) bones[t.name] = t;

        var lightGo = new GameObject("L"); spawned.Add(lightGo);
        
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Point; light.range = 30; light.intensity = 3f; lightGo.transform.position = Offset + new Vector3(3, 5, 4);
        lightGo.transform.rotation = Quaternion.Euler(50, -30, 0);

        var camGo = new GameObject("C"); spawned.Add(camGo);
        
        cam = camGo.AddComponent<Camera>();
        cam.orthographic = true; cam.orthographicSize = 1.4f;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.25f, 0.25f, 0.28f);
        cam.enabled = false;
    }

    public static void Dispose()
    {
        foreach (var g in spawned) if (g != null) Object.DestroyImmediate(g);
        spawned.Clear();
        model = null; bones.Clear();
    }

    public static void Sample(AnimationClip clip, float t)
    {
        clip.SampleAnimation(model, t);
    }

    // Rotate a bone about a model-space axis ("x" right, "y" up, "z" forward), degrees.
    public static void Rot(string bone, string axis, float deg)
    {
        Vector3 a = axis == "x" ? modelRoot.right : axis == "y" ? modelRoot.up : modelRoot.forward;
        var t = bones[bone];
        t.rotation = Quaternion.AngleAxis(deg, a) * t.rotation;
    }

    public static Texture2D Render(int size = 360, float ortho = 1.4f, string center = "pelvis")
    {
        cam.orthographicSize = ortho;
        // Views: side (from +x), front (from +z), iso (game-like).
        var smr = modelRoot.GetComponentInChildren<SkinnedMeshRenderer>(true);
        smr.gameObject.SetActive(true);
        var baked = new Mesh();
        smr.BakeMesh(baked, true);
        var tmp = new GameObject("Bake");
        
        tmp.transform.SetPositionAndRotation(smr.transform.position, smr.transform.rotation); tmp.transform.localScale = smr.transform.lossyScale;
        tmp.AddComponent<MeshFilter>().sharedMesh = baked;
        var mr = tmp.AddComponent<MeshRenderer>(); mr.sharedMaterials = smr.sharedMaterials;
        smr.enabled = false;

        Vector3 c = bones[center].position;
        Vector3[] dirs = { Vector3.right, Vector3.forward, new Vector3(1, 1.1f, -1).normalized, new Vector3(-1, 0.3f, 0) };
        var outTex = new Texture2D(size * dirs.Length, size, TextureFormat.RGB24, false);
        var rt = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32);
        for (int i = 0; i < dirs.Length; i++)
        {
            cam.transform.position = c + dirs[i] * 6f;
            cam.transform.LookAt(c);
            cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            outTex.ReadPixels(new Rect(0, 0, size, size), i * size, 0);
        }
        outTex.Apply();
        cam.targetTexture = null; RenderTexture.active = null; Object.DestroyImmediate(rt);
        smr.enabled = true; Object.DestroyImmediate(tmp); Object.DestroyImmediate(baked);
        return outTex;
    }

    public static string Strip(string file, Texture2D[] frames)
    {
        int w = frames[0].width, h = frames[0].height;
        var tex = new Texture2D(w, h * frames.Length, TextureFormat.RGB24, false);
        for (int i = 0; i < frames.Length; i++)
            tex.SetPixels(0, h * (frames.Length - 1 - i), w, h, frames[i].GetPixels());
        tex.Apply();
        var path = "C:/Users/Pavel/AppData/Local/Temp/claude/s/596567798197/scratchpad/" + file;
        System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
        return path;
    }


    public static Vector3 P(float x, float y, float z) => modelRoot.TransformPoint(new Vector3(x, y, z));
    public static Vector3 D(float x, float y, float z) => modelRoot.TransformDirection(new Vector3(x, y, z).normalized);

    public static void Aim(string bone, string child, Vector3 dir)
    {
        var a = bones[bone]; var b = bones[child];
        a.rotation = Quaternion.FromToRotation(b.position - a.position, dir) * a.rotation;
    }

    // Two-bone IK: a (upper) -> b (mid) -> c (end) reaching target, bending toward pole direction.
    public static void IK(string a, string b, string c, Vector3 target, Vector3 poleDir)
    {
        var A = bones[a]; var B = bones[b]; var C = bones[c];
        float la = (B.position - A.position).magnitude, lb = (C.position - B.position).magnitude;
        Vector3 to = target - A.position;
        float d = Mathf.Clamp(to.magnitude, Mathf.Abs(la - lb) + 1e-3f, la + lb - 1e-3f);
        Vector3 dir = to.normalized;
        float cosA = Mathf.Clamp((la * la + d * d - lb * lb) / (2f * la * d), -1f, 1f);
        float angA = Mathf.Acos(cosA);
        Vector3 bend = (poleDir - dir * Vector3.Dot(poleDir, dir)).normalized;
        Vector3 mid = A.position + dir * (Mathf.Cos(angA) * la) + bend * (Mathf.Sin(angA) * la);
        A.rotation = Quaternion.FromToRotation(B.position - A.position, mid - A.position) * A.rotation;
        Vector3 end = A.position + dir * d;
        B.rotation = Quaternion.FromToRotation(C.position - B.position, end - B.position) * B.rotation;
    }

    // Sword axis in hand_r local space, measured once from the mesh (farthest hand-weighted vertex).
    public static Vector3 swordLocal, edgeLocal; public static float swordLength, pommel;
    public static void MeasureSword()
    {
        var hand = bones["hand_r"];
        var mf = hand.GetComponentInChildren<MeshFilter>(true);
        var M = mf.transform.localToWorldMatrix; float best = 0; Vector3 tip = hand.position;
        var verts = mf.sharedMesh.vertices;
        foreach (var p in verts)
        {
            var w = M.MultiplyPoint3x4(p); float dd = (w - hand.position).sqrMagnitude;
            if (dd > best) { best = dd; tip = w; }
        }
        swordLocal = hand.InverseTransformDirection((tip - hand.position).normalized);
        swordLength = Mathf.Sqrt(best);
        // Edge axis: widest direction across the blade (40-80 % of its length). The sign is the
        // knuckle side (true edge), taken from the direction to the middle finger.
        var inv = Quaternion.Inverse(hand.rotation); var cross = new List<Vector3>(); pommel = 0f;
        foreach (var p in verts)
        {
            var l = inv * (M.MultiplyPoint3x4(p) - hand.position); float a = Vector3.Dot(l, swordLocal);
            pommel = Mathf.Min(pommel, a);
            if (a > 0.45f * swordLength && a < 0.8f * swordLength) cross.Add(l - swordLocal * a);
        }
        Vector3 ortho = Vector3.Cross(swordLocal, Vector3.up).normalized; float bw = 0f;
        for (int k = 0; k < 180; k += 2)
        {
            var d = Quaternion.AngleAxis(k, swordLocal) * ortho; float mn = 1e9f, mx = -1e9f;
            foreach (var q in cross) { float v = Vector3.Dot(q, d); mn = Mathf.Min(mn, v); mx = Mathf.Max(mx, v); }
            if (mx - mn > bw) { bw = mx - mn; edgeLocal = d; }
        }
        Vector3 knuckles = inv * (bones["middle_01_r"].position - hand.position);
        if (Vector3.Dot(edgeLocal, knuckles) < 0f) edgeLocal = -edgeLocal;
    }

    public static Vector3 SwordTip() { var h = bones["hand_r"]; return h.position + h.TransformDirection(swordLocal) * swordLength; }

    // Point the sword along dir and roll it so its true edge faces 'edge' as well as it can.
    public static void AimSword(Vector3 dir, Vector3 edge)
    {
        var h = bones["hand_r"];
        h.rotation = Quaternion.LookRotation(dir, edge) * Quaternion.Inverse(Quaternion.LookRotation(swordLocal, edgeLocal));
    }

    // Moves the twist of hand about the forearm axis (relative to the rest pose) into the forearm,
    // keeping the hand's world rotation, so the wrist does not wring.
    public static void UntwistWrist(string lower, string hand, Quaternion restLocal, float amount = 1f)
    {
        var L = bones[lower]; var H = bones[hand];
        Quaternion world = H.rotation;
        Quaternion dev = H.localRotation * Quaternion.Inverse(restLocal);
        Vector3 axis = H.localPosition.normalized;
        Vector3 r = new Vector3(dev.x, dev.y, dev.z); Vector3 pr = Vector3.Dot(r, axis) * axis;
        var twist = new Quaternion(pr.x, pr.y, pr.z, dev.w);
        float m = Mathf.Sqrt(twist.x * twist.x + twist.y * twist.y + twist.z * twist.z + twist.w * twist.w);
        if (m < 1e-5f) return;
        twist = new Quaternion(twist.x / m, twist.y / m, twist.z / m, twist.w / m);
        L.localRotation = L.localRotation * Quaternion.Slerp(Quaternion.identity, twist, amount);
        H.rotation = world;
    }

    public static float WristTwist(string hand, Quaternion restLocal)
    {
        var H = bones[hand];
        Quaternion dev = H.localRotation * Quaternion.Inverse(restLocal);
        Vector3 axis = H.localPosition.normalized;
        Vector3 r = new Vector3(dev.x, dev.y, dev.z);
        float t = 2f * Mathf.Atan2(Vector3.Dot(r, axis), dev.w) * Mathf.Rad2Deg;
        return Mathf.DeltaAngle(0f, t);
    }

    public static Dictionary<string, (Vector3 p, Quaternion r)> Capture()
    {
        var d = new Dictionary<string, (Vector3, Quaternion)>();
        foreach (var t in model.GetComponentsInChildren<Transform>(true))
            if (t != model.transform) d[AnimationUtility.CalculateTransformPath(t, model.transform)] = (t.localPosition, t.localRotation);
        return d;
    }

    public static void Apply(Dictionary<string, (Vector3 p, Quaternion r)> pose)
    {
        foreach (var kv in pose) { var t = model.transform.Find(kv.Key); if (t) { t.localPosition = kv.Value.p; t.localRotation = kv.Value.r; } }
    }

    public static AnimationClip BuildClip(string name, float[] times, Dictionary<string, (Vector3 p, Quaternion r)>[] poses, float fps = 30f)
    {
        var clip = new AnimationClip { name = name, frameRate = fps };
        foreach (var path in poses[0].Keys)
        {
            var cs = new AnimationCurve[7];
            for (int k = 0; k < 7; k++) cs[k] = new AnimationCurve();
            Quaternion prev = poses[0][path].r;
            for (int i = 0; i < poses.Length; i++)
            {
                var (pp, rr) = poses[i][path];
                if (Quaternion.Dot(prev, rr) < 0f) rr = new Quaternion(-rr.x, -rr.y, -rr.z, -rr.w);
                prev = rr;
                float[] vals = { pp.x, pp.y, pp.z, rr.x, rr.y, rr.z, rr.w };
                for (int k = 0; k < 7; k++) cs[k].AddKey(new Keyframe(times[i], vals[k]));
            }
            string[] props = { "m_LocalPosition.x", "m_LocalPosition.y", "m_LocalPosition.z", "m_LocalRotation.x", "m_LocalRotation.y", "m_LocalRotation.z", "m_LocalRotation.w" };
            for (int k = 0; k < 7; k++)
            {
                for (int i = 0; i < cs[k].length; i++) AnimationUtility.SetKeyBroken(cs[k], i, false);
                for (int i = 0; i < cs[k].length; i++) cs[k].SmoothTangents(i, 0f);
                clip.SetCurve(path, typeof(Transform), props[k], cs[k]);
            }
        }
        clip.EnsureQuaternionContinuity();
        return clip;
    }

    public static AnimationClip Clip(string name)
    {
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Animations/retargeted_animations.fbx"))
            if (o is AnimationClip ac && ac.name == name) return ac;
        return null;
    }
}
