// 临时诊断脚本（仅编辑器使用，不会进入打包）：
// 目的 = 找出「游戏画面正中那 6 个深色椭圆斑块」到底是哪个对象画的。
// 用法：菜单栏 Tools -> 诊断屏幕中心黑圈（需要在 Play 模式下、斑块出现时点）。
// 诊断完可以直接删除本文件夹 Assets/_Diag。
#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class DiagCenterBlobs
{
    [MenuItem("Tools/诊断屏幕中心黑圈")]
    public static void Run()
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            Debug.LogError("[诊断] 找不到 Main Camera");
            return;
        }

        var sb = new StringBuilder();
        Vector2 center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        sb.AppendLine("=========== 屏幕中心黑圈诊断 ===========");
        sb.AppendLine("Screen = " + Screen.width + " x " + Screen.height + "  center = " + center);

        // ---------- A. 世界空间的 SpriteRenderer ----------
        sb.AppendLine();
        sb.AppendLine("--- A. 中心 500px 内的 SpriteRenderer ---");
        int cntA = 0;
        SpriteRenderer[] srs = Resources.FindObjectsOfTypeAll<SpriteRenderer>();
        for (int i = 0; i < srs.Length; i++)
        {
            SpriteRenderer sr = srs[i];
            if (sr == null || !sr.gameObject.scene.IsValid()) continue;
            Vector3 sp = cam.WorldToScreenPoint(sr.transform.position);
            if (sp.z <= 0f) continue;
            float d = Vector2.Distance(new Vector2(sp.x, sp.y), center);
            if (d > 500f) continue;
            cntA++;
            sb.AppendLine(string.Format(
                "[SR] {0} | d={1:F0}px | sprite={2} | color={3} | layer={4}/{5} | z={6:F2} | scale={7} | active={8}",
                PathOf(sr.transform), d,
                sr.sprite != null ? sr.sprite.name : "null",
                sr.color, sr.sortingLayerName, sr.sortingOrder,
                sr.transform.position.z, sr.transform.lossyScale,
                sr.gameObject.activeInHierarchy));
        }
        if (cntA == 0) sb.AppendLine("(无)");

        // ---------- B. 粒子系统 ----------
        sb.AppendLine();
        sb.AppendLine("--- B. 中心 500px 内的粒子系统 ---");
        int cntB = 0;
        ParticleSystem[] pss = Resources.FindObjectsOfTypeAll<ParticleSystem>();
        for (int i = 0; i < pss.Length; i++)
        {
            ParticleSystem ps = pss[i];
            if (ps == null || !ps.gameObject.scene.IsValid()) continue;
            Vector3 sp = cam.WorldToScreenPoint(ps.transform.position);
            if (sp.z <= 0f) continue;
            float d = Vector2.Distance(new Vector2(sp.x, sp.y), center);
            if (d > 500f) continue;
            cntB++;
            sb.AppendLine(string.Format(
                "[PS] {0} | d={1:F0}px | alive={2} | maxParticles={3} | shape={4} | z={5:F2} | active={6}",
                PathOf(ps.transform), d, ps.particleCount, ps.main.maxParticles,
                ps.shape.enabled ? ps.shape.shapeType.ToString() : "off",
                ps.transform.position.z, ps.gameObject.activeInHierarchy));
        }
        if (cntB == 0) sb.AppendLine("(无)");

        // ---------- C. 覆盖屏幕中心的 UI ----------
        sb.AppendLine();
        sb.AppendLine("--- C. 覆盖屏幕中心的 UI (Image / RawImage) ---");
        int cntC = 0;
        Image[] imgs = Resources.FindObjectsOfTypeAll<Image>();
        for (int i = 0; i < imgs.Length; i++)
        {
            Image im = imgs[i];
            if (im == null || !im.gameObject.scene.IsValid()) continue;
            if (!im.enabled) continue;
            Canvas cv = im.GetComponentInParent<Canvas>();
            if (cv == null) continue;
            Camera uiCam = cv.renderMode == RenderMode.ScreenSpaceOverlay ? null : cv.worldCamera;
            if (!RectTransformUtility.RectangleContainsScreenPoint(im.rectTransform, center, uiCam)) continue;
            cntC++;
            sb.AppendLine(string.Format(
                "[UI-Image] {0} | canvas={1}({2}) | sprite={3} | color={4} | type={5} | size={6}",
                PathOf(im.transform), PathOf(cv.transform), cv.renderMode,
                im.sprite != null ? im.sprite.name : "null", im.color, im.type,
                im.rectTransform.rect.size));
        }
        RawImage[] raws = Resources.FindObjectsOfTypeAll<RawImage>();
        for (int i = 0; i < raws.Length; i++)
        {
            RawImage ri = raws[i];
            if (ri == null || !ri.gameObject.scene.IsValid()) continue;
            if (!ri.enabled) continue;
            Canvas cv = ri.GetComponentInParent<Canvas>();
            if (cv == null) continue;
            Camera uiCam = cv.renderMode == RenderMode.ScreenSpaceOverlay ? null : cv.worldCamera;
            if (!RectTransformUtility.RectangleContainsScreenPoint(ri.rectTransform, center, uiCam)) continue;
            cntC++;
            sb.AppendLine(string.Format(
                "[UI-RawImage] {0} | canvas={1}({2}) | tex={3} | color={4} | uv={5} | size={6}",
                PathOf(ri.transform), PathOf(cv.transform), cv.renderMode,
                ri.texture != null ? ri.texture.name : "null", ri.color, ri.uvRect,
                ri.rectTransform.rect.size));
        }
        if (cntC == 0) sb.AppendLine("(无)");

        // ---------- D. 相机上的图像特效组件 ----------
        sb.AppendLine();
        sb.AppendLine("--- D. 相机上的附加组件（排查看是否后处理）---");
        Camera[] cams = Resources.FindObjectsOfTypeAll<Camera>();
        for (int i = 0; i < cams.Length; i++)
        {
            Camera c = cams[i];
            if (c == null || !c.gameObject.scene.IsValid()) continue;
            MonoBehaviour[] mbs = c.GetComponents<MonoBehaviour>();
            string extra = "";
            for (int k = 0; k < mbs.Length; k++)
            {
                if (mbs[k] == null) continue;
                extra += mbs[k].GetType().Name + " ";
            }
            sb.AppendLine(string.Format("[Cam] {0} | ortho={1} size={2} | depth={3} | clear={4} | cullingMask={5} | comps={6}",
                PathOf(c.transform), c.orthographic, c.orthographicSize, c.depth, c.clearFlags,
                c.cullingMask, extra));
        }

        sb.AppendLine("=========== 诊断结束 ===========");
        string text = sb.ToString();
        Debug.Log(text);
        System.IO.File.WriteAllText("diag_center_blobs.txt", text);
        Debug.Log("[诊断] 同时已写到工程根目录 diag_center_blobs.txt");
    }

    private static string PathOf(Transform t)
    {
        var parts = new List<string>();
        Transform cur = t;
        int guard = 0;
        while (cur != null && guard++ < 30)
        {
            parts.Insert(0, cur.name);
            cur = cur.parent;
        }
        return string.Join("/", parts.ToArray());
    }
}
#endif
