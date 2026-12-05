using Seedlionaire.Core;
using Seedlionaire.Packing;
using UnityEngine;
using UnityEngine.UI;

namespace Seedlionaire.UI
{
    /// <summary>
    /// Tâm ngắm + chữ gợi ý thao tác + vòng tiến độ khi giữ nút + số gam trong vật đang cầm.
    /// </summary>
    public class Crosshair : MonoBehaviour
    {
        [SerializeField] HandGrabber grabber;
        [SerializeField] Interactor interactor;

        Image dot, ring;
        Text prompt, readout;

        void Awake()
        {
            if (grabber == null) grabber = FindAnyObjectByType<HandGrabber>();
            if (interactor == null) interactor = FindAnyObjectByType<Interactor>();

            var root = UIFactory.NewRect("Crosshair", UIRoot.Canvas.transform).Stretch();
            ring = UIFactory.NewImage("Ring", root, new Color(1f, 0.85f, 0.3f, 0.9f), UIFactory.Circle);
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Top;
            ring.rectTransform.Place(new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(44, 44));
            var hole = UIFactory.NewImage("Hole", ring.transform, new Color(0, 0, 0, 0.0f), UIFactory.Circle);
            hole.rectTransform.Stretch(8);

            dot = UIFactory.NewImage("Dot", root, Color.white, UIFactory.Circle);
            dot.rectTransform.Place(new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(8, 8));
            UIFactory.AddOutline(dot, new Color(0, 0, 0, 0.5f), 1f);

            prompt = UIFactory.NewText("Prompt", root, 30, Color.white);
            prompt.rectTransform.Place(new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, 1f), new Vector2(0, -40), new Vector2(900, 120));
            UIFactory.AddOutline(prompt, new Color(0, 0, 0, 0.75f), 2f);

            readout = UIFactory.NewText("Readout", root, 34, new Color(1f, 0.95f, 0.75f));
            readout.rectTransform.Place(new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0f, 0.5f), new Vector2(40, 30), new Vector2(500, 60));
            readout.alignment = TextAnchor.MiddleLeft;
            UIFactory.AddOutline(readout, new Color(0, 0, 0, 0.75f), 2f);
        }

        void Update()
        {
            bool playing = PlayerFocus.Playing;
            dot.enabled = playing;
            prompt.enabled = playing;
            readout.enabled = playing;
            ring.enabled = false;
            if (!playing) return;

            string p = "";
            string r = "";
            bool active = false;

            if (grabber != null && grabber.Held != null)
            {
                active = true;
                var held = grabber.Held;
                var container = held.GetComponent<SeedContainer>();
                var bag = held.GetComponent<PackBag>();
                if (container != null)
                {
                    if (bag != null)
                    {
                        r = Loc.Get("readout_bag", Mathf.RoundToInt(container.Grams), Mathf.RoundToInt(TargetGrams));
                        if (bag.IsSealed) r += "  " + Loc.Get("readout_sealed");
                        if (bag.IsLabeled) r += "  " + Loc.Get("readout_labeled");
                    }
                    else r = Loc.Get("readout_grams", Mathf.RoundToInt(container.Grams));
                    p = container.open && container.Grams > 0 ? Loc.Get("hint_pour") : Loc.Get("hint_holding");
                }
                else p = Loc.Get("hint_holding");
            }
            else if (grabber != null && grabber.Hovered != null)
            {
                active = true;
                p = Loc.Get(grabber.Hovered.promptKey);
                var bag = grabber.Hovered.GetComponent<PackBag>();
                if (bag != null) r = Loc.Get("readout_bag", Mathf.RoundToInt(bag.Grams), Mathf.RoundToInt(TargetGrams));
            }
            else if (interactor != null && interactor.Hovered != null)
            {
                active = interactor.Hovered.CanInteract;
                p = interactor.Hovered.Prompt;
                float prog = interactor.HoldProgress;
                if (prog > 0f) { ring.enabled = true; ring.fillAmount = prog; }
            }

            dot.rectTransform.sizeDelta = Vector2.one * (active ? 16f : 8f);
            dot.color = active ? new Color(1f, 0.85f, 0.3f) : new Color(1f, 1f, 1f, 0.85f);
            prompt.text = p;
            readout.text = r;
        }

        static float TargetGrams => Economy.Wallet.Instance != null ? Economy.Wallet.Instance.Config.targetGrams : 100f;
    }
}
