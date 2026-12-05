using Seedlionaire.Core;
using Seedlionaire.UI;
using Seedlionaire.Upgrades;
using UnityEngine;

namespace Seedlionaire.Processing
{
    /// <summary>
    /// Trạm sơ chế làm tay: máy đập (bấm liên tục), nong sàng (giữ để lắc), chảo rang (giữ để đảo).
    /// Mỗi lần làm chuyển mè từ kho vào sang kho ra của ProductionLine.
    /// </summary>
    public class WorkStation : MonoBehaviour, IInteractable
    {
        public enum Mode { Click, Hold }

        [SerializeField] StageId stage = StageId.Thresh;
        [SerializeField] Mode mode = Mode.Click;
        [SerializeField] string verbKey = "prompt_thresh";
        [SerializeField] string emptyKey = "station_empty_thresh";
        [SerializeField] string sound = "thresh";
        [SerializeField, Tooltip("Phần sẽ rung/lắc khi làm (cái chày, cái nong, cái xẻng).")] Transform workPart;
        [SerializeField] ParticleSystem workParticles;

        float soundTimer;
        float wobble;
        Vector3 partRestPos;
        Quaternion partRestRot;
        double heldWork;
        float popupTimer;

        public StageId Stage => stage;

        void Awake()
        {
            if (workPart != null) { partRestPos = workPart.localPosition; partRestRot = workPart.localRotation; }
        }

        ProductionLine Line => ProductionLine.Instance;
        ProductionConfig Cfg => UpgradeState.Instance != null ? UpgradeState.Instance.Config : null;
        float Mult => UpgradeState.Instance != null ? UpgradeState.Instance.ManualMult(stage) : 1f;

        double Available => Line != null ? Line.InputOf(stage) : 0;
        bool OutputFull => Line != null && stage < StageId.Pack && Line.IsFull(stage + 1);

        public string Prompt
        {
            get
            {
                if (Available < 1) return Loc.Get(emptyKey);
                if (OutputFull) return Loc.Get("station_output_full");
                return Loc.Get(verbKey, NumberFormat.Short(Available));
            }
        }

        public bool CanInteract => Line != null && Available >= 1 && !OutputFull;
        public float HoldDuration => mode == Mode.Hold ? float.PositiveInfinity : 0f;

        public void Interact()
        {
            if (mode != Mode.Click || Cfg == null) return;
            double grams = Cfg.threshGramsPerClick * Mult;
            double done = Line.ManualProcess(stage, grams);
            if (done <= 0) return;
            wobble = 1f;
            Sfx.Play(sound, transform.position, 0.9f, Random.Range(0.85f, 1.15f));
            CameraShake.Kick(0.015f);
            if (workParticles != null) workParticles.Emit(12);
            WorldPopups.Show(transform.position + Vector3.up * 1.3f + Random.insideUnitSphere * 0.15f,
                "+" + Loc.Get("grams_format", NumberFormat.Short(done)), PopupStyle.Normal);
        }

        public void OnHoldProgress(float dt)
        {
            if (mode != Mode.Hold || Cfg == null || dt <= 0f) return;
            float baseRate = stage == StageId.Roast ? Cfg.roastGramsPerSec : Cfg.winnowGramsPerSec;
            double done = Line.ManualProcess(stage, baseRate * Mult * dt);
            if (done <= 0) return;
            heldWork += done;
            wobble = Mathf.Min(1f, wobble + dt * 6f);
            soundTimer -= dt;
            if (soundTimer <= 0f)
            {
                soundTimer = 0.25f;
                Sfx.Play(sound, transform.position, 0.6f, Random.Range(0.9f, 1.1f));
                if (workParticles != null) workParticles.Emit(6);
            }
            popupTimer -= dt;
            if (popupTimer <= 0f)
            {
                popupTimer = 0.6f;
                WorldPopups.Show(transform.position + Vector3.up * 1.3f, "+" + Loc.Get("grams_format", NumberFormat.Short(heldWork)), PopupStyle.Normal);
                heldWork = 0;
            }
        }

        void Update()
        {
            if (workPart == null) return;
            wobble = Mathf.MoveTowards(wobble, 0f, Time.deltaTime * 3f);
            float t = Time.time;
            switch (mode)
            {
                case Mode.Click: // chày đập lên xuống
                    workPart.localPosition = partRestPos + Vector3.up * (Mathf.Abs(Mathf.Sin(t * 18f)) * 0.12f * wobble);
                    break;
                case Mode.Hold:  // nong lắc / xẻng đảo
                    workPart.localRotation = partRestRot * Quaternion.Euler(Mathf.Sin(t * 14f) * 12f * wobble, 0f, Mathf.Cos(t * 11f) * 10f * wobble);
                    workPart.localPosition = partRestPos + new Vector3(Mathf.Sin(t * 14f), 0f, Mathf.Cos(t * 9f)) * 0.04f * wobble;
                    break;
            }
        }
    }
}
