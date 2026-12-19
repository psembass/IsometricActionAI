using UnityEngine;
public static class CamShot
{
    // Renders Main Camera (optionally at another ortho size / position offset) to a PNG.
    public static string ShotAt(string file, Vector3 target, float orthoSize, int w = 640, int h = 640)
    {
        var cam = GameObject.Find("Main Camera").GetComponent<Camera>();
        var off = target - cam.transform.forward * 30f - cam.transform.position;
        return Shot(file, orthoSize, off, w, h);
    }

    public static string Shot(string file, float orthoSize = 0f, Vector3 offset = default, int w = 1280, int h = 720)
    {
        var cam = GameObject.Find("Main Camera").GetComponent<Camera>();
        float oldSize = cam.orthographicSize; var oldPos = cam.transform.position;
        if (orthoSize > 0f) cam.orthographicSize = orthoSize;
        cam.transform.position += offset;
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
        cam.targetTexture = null; RenderTexture.active = null; Object.DestroyImmediate(rt);
        cam.orthographicSize = oldSize; cam.transform.position = oldPos;
        var path = "C:/Users/Pavel/AppData/Local/Temp/claude/s/596567798197/scratchpad/" + file;
        System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
        return path;
    }
}
