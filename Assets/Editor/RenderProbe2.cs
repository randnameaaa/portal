using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class RenderProbe
{
    const string OutDir = @"C:\Users\16406\Desktop\计算机图形学大作业\probe";

    [MenuItem("Tools/Portal/Render Probe")]
    public static void Run()
    {
        Directory.CreateDirectory(OutDir);
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);

        var main = GameObject.Find("Main Camera").GetComponent<Camera>();
        var A = GameObject.Find("PortalA").transform;
        var B = GameObject.Find("PortalB").transform;
        var screenFront = GameObject.Find("PortalScreen").GetComponent<Renderer>();
        var screenBack = GameObject.Find("PortalScreen2").GetComponent<Renderer>();

        var rtFront = NewRT();
        var rtBack = NewRT();

        SetView(main, new Vector3(3.5f, 1.6f, -1.5f), -35f);
        Shoot(main, A, B, rtFront, screenFront, rtBack, screenBack);
        RenderTo(main, 1280, 720, "60_front_oblique", 1);
        RenderTo(main, 1280, 720, "61_front_oblique_aa4", 4);

        SetView(main, new Vector3(2.5f, 1.6f, 202.5f), 0f);
        LookAt(main, new Vector3(0f, 1.25f, 205.82f));
        Shoot(main, A, B, rtFront, screenFront, rtBack, screenBack);
        RenderTo(main, 1280, 720, "62_back_oblique", 1);
        RenderTo(main, 1280, 720, "63_back_oblique_aa4", 4);

        rtFront.Release(); rtBack.Release();
        Debug.Log("[Probe] DONE");
    }

    static RenderTexture NewRT()
    {
        var rt = new RenderTexture(600, 500, 24, RenderTextureFormat.ARGB32);
        rt.antiAliasing = 4;
        rt.Create();
        return rt;
    }

    static void SetView(Camera cam, Vector3 pos, float yaw)
    {
        cam.transform.position = pos;
        cam.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
    }

    static void LookAt(Camera cam, Vector3 target)
    {
        var dir = target - cam.transform.position;
        cam.transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
    }

    static void Shoot(Camera main, Transform A, Transform B,
                      RenderTexture rtFront, Renderer screenFront,
                      RenderTexture rtBack, Renderer screenBack)
    {
        DoPortal(main, A, B, rtFront, screenFront);
        DoPortal(main, B, A, rtBack, screenBack);
    }

    static void DoPortal(Camera main, Transform from, Transform to, RenderTexture rt, Renderer screen)
    {
        Matrix4x4 m = to.localToWorldMatrix
                    * Matrix4x4.Rotate(Quaternion.Euler(0f, 180f, 0f))
                    * from.worldToLocalMatrix;

        var go = new GameObject("probeCam");
        var cam = go.AddComponent<Camera>();
        cam.CopyFrom(main);
        cam.enabled = false;
        cam.targetTexture = rt;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 1000f;
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.transform.SetPositionAndRotation(
            m.MultiplyPoint3x4(main.transform.position),
            m.rotation * main.transform.rotation);

        float near = 0.05f, hw = 1.52f, hh = 1.27f;
        Vector3[] cs = {
            to.TransformPoint(new Vector3(-hw, -hh, 0f)),
            to.TransformPoint(new Vector3( hw, -hh, 0f)),
            to.TransformPoint(new Vector3(-hw,  hh, 0f)),
            to.TransformPoint(new Vector3( hw,  hh, 0f)),
        };
        Matrix4x4 w2l = cam.transform.worldToLocalMatrix;
        float l = float.MaxValue, r = float.MinValue, b = float.MaxValue, t = float.MinValue;
        int behind = 0;
        foreach (var c in cs)
        {
            Vector3 v = w2l.MultiplyPoint3x4(c);
            if (v.z < near) { behind++; continue; }
            Vector3 p = v * (near / v.z);
            l = Mathf.Min(l, p.x); r = Mathf.Max(r, p.x);
            b = Mathf.Min(b, p.y); t = Mathf.Max(t, p.y);
        }
        if (behind > 0) { l = -0.01f; r = 0.01f; b = -0.01f; t = 0.01f; }

        Matrix4x4 proj = Matrix4x4.Frustum(l, r, b, t, near, cam.farClipPlane);

        Matrix4x4 zflip = Matrix4x4.Scale(new Vector3(1f, 1f, -1f));
        Matrix4x4 w2c = zflip * w2l;
        Vector3 planePoint = to.position - to.forward * 0.01f;
        Vector3 n = w2c.MultiplyVector(to.forward);
        Vector3 pp = w2c.MultiplyPoint3x4(planePoint);
        Vector4 plane = new Vector4(n.x, n.y, n.z, -Vector3.Dot(n, pp));
        Vector4 q = proj.inverse * new Vector4(Sgn(plane.x), Sgn(plane.y), 1f, 1f);
        float denom = Vector4.Dot(plane, q);
        if (!Mathf.Approximately(denom, 0f))
        {
            Vector4 cvec = plane * (2f / denom);
            Vector4 row3 = proj.GetRow(3);
            proj.SetRow(2, cvec - row3);
            Vector3 probe = to.position + to.forward * 5f;
            Vector3 probeCam = w2c.MultiplyPoint3x4(probe);
            Vector4 clip = proj * new Vector4(probeCam.x, probeCam.y, probeCam.z, 1f);
            if (clip.z + clip.w < 0f) proj.SetRow(2, -cvec - row3);
        }

        cam.projectionMatrix = proj;
        cam.Render();
        cam.targetTexture = null;

        if (screen != null)
        {
            var mpb = new MaterialPropertyBlock();
            Matrix4x4 gpuProj = GL.GetGPUProjectionMatrix(proj, true);
            mpb.SetMatrix("_PortalVP", gpuProj * w2c * m);
            mpb.SetTexture("_MainTex", rt);
            screen.SetPropertyBlock(mpb);
        }

        Object.DestroyImmediate(go);
    }

    static void RenderTo(Camera cam, int w, int h, string name, int aa)
    {
        var oldFlags = cam.clearFlags; var oldBg = cam.backgroundColor;

        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        rt.antiAliasing = aa;
        rt.Create();
        cam.targetTexture = rt;
        cam.Render();
        cam.targetTexture = null;
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(OutDir, name + ".png"), tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        rt.Release(); Object.DestroyImmediate(rt);

        cam.clearFlags = oldFlags; cam.backgroundColor = oldBg;
        Debug.Log("[Probe] 写出 " + name + " (aa=" + aa + ")");
    }

    static float Sgn(float v) { return v >= 0f ? 1f : -1f; }
}
