using Seedlionaire.Core;
using Seedlionaire.Economy;
using Seedlionaire.Packing;
using UnityEngine;
using UnityEngine.UI;

namespace Seedlionaire.UI
{
    /// <summary>
    /// Bảng nhỏ nổi trên thùng mè: còn bao nhiêu gam mè và đủ khoảng bao nhiêu gói.
    /// Luôn xoay về phía người chơi. Tìm SeedSource ở vật cha.
    /// </summary>
    public class SeedBinLabel : MonoBehaviour
    {
        [SerializeField] float scale = 0.0018f;

        SeedSource source;
        Text text;
        Transform cam;
        bool dirty = true;

        void Start()
        {
            source = GetComponentInParent<SeedSource>();
            if (source == null) { enabled = false; return; }

            var canvasGo = new GameObject("BinCanvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)canvasGo.transform;
            rt.sizeDelta = new Vector2(360, 130);
            rt.localScale = Vector3.one * scale;

            var bg = UIFactory.NewImage("Bg", rt, new Color(0.2f, 0.13f, 0.07f, 0.75f), UIFactory.Rounded);
            bg.rectTransform.Stretch();
            text = UIFactory.NewText("Text", rt, 40, Color.white);
            text.rectTransform.Stretch(8);

            source.Changed += MarkDirty;
            Loc.LanguageChanged += MarkDirty;
        }

        void OnDestroy()
        {
            if (source != null) source.Changed -= MarkDirty;
            Loc.LanguageChanged -= MarkDirty;
        }

        void MarkDirty() => dirty = true;

        void LateUpdate()
        {
            if (cam == null) { var c = Camera.main; if (c != null) cam = c.transform; else return; }
            Vector3 dir = transform.position - cam.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(dir);

            if (!dirty || text == null) return;
            dirty = false;
            if (source.infinite) { text.text = Loc.Get("bin_label_infinite"); return; }
            double grams = source.Grams;
            double perPack = Wallet.Instance != null ? Wallet.Instance.Config.targetGrams : 100d;
            double packs = perPack > 0 ? System.Math.Floor(grams / perPack) : 0;
            text.text = grams < 0.5
                ? Loc.Get("bin_label_empty")
                : Loc.Get("bin_label", NumberFormat.Short(grams), NumberFormat.Short(packs));
        }
    }
}
