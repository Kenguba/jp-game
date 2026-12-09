using UnityEngine;
using FDSGAME.Data;
using FDSGAME.Monsters;
using FDSGAME.Weapons;

namespace FDSGAME.Gameplay
{
    /// <summary>
    /// Hit feel (00008R), hung on the ONE damage event every weapon
    /// funnels into — Monster.HitTaken, raised inside TakeDamage after
    /// the judgement — so effects can never diverge from damage again:
    /// - a spark burst at the hit point (colour/flavour per weapon
    ///   archetype, bigger and gold on a kill)
    /// - a synthesized hit sound (no audio files: three short clips
    ///   generated at startup, plus a death sweep on a kill)
    /// - a floating damage number (gold on a kill, "MISS" on a
    ///   wrong-kana hit, where the judgement dealt no damage)
    /// Enemy flinch and knockback live in Monster itself (hit clip via
    /// MonsterVisual, shove in TakeDamage). Everything here is pooled
    /// at startup — no per-hit allocation beyond the event call.
    /// </summary>
    public class HitFeedback : MonoBehaviour
    {
        private const int SparkPoolSize = 28;
        private const int TextPoolSize = 8;
        private const int SampleRate = 22050;

        private class Spark
        {
            public Transform Node;
            public Vector3 Velocity;
            public Vector3 BaseScale;
            public float Life;
            public float MaxLife;
        }

        private class FloatText
        {
            public TextMesh Mesh;
            public Transform Node;
            public Color BaseColor;
            public float Life;
            public float MaxLife;
        }

        private readonly Spark[] _sparks = new Spark[SparkPoolSize];
        private readonly FloatText[] _texts = new FloatText[TextPoolSize];
        private int _sparkCursor;
        private int _textCursor;
        private AudioSource _audio;
        private AudioClip _meleeClip;
        private AudioClip _gunClip;
        private AudioClip _bowClip;
        private AudioClip _deathClip;
        private Material _meleeMat;
        private Material _gunMat;
        private Material _bowMat;
        private Material _goldMat;

        private void Awake()
        {
            _meleeMat = MakeMaterial(new Color(1f, 0.85f, 0.5f));
            _gunMat = MakeMaterial(new Color(1f, 0.55f, 0.2f));
            _bowMat = MakeMaterial(new Color(0.65f, 1f, 0.6f));
            _goldMat = MakeMaterial(new Color(1f, 0.8f, 0.25f));

            for (var i = 0; i < SparkPoolSize; i++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "HitSpark";
                Destroy(go.GetComponent<Collider>());
                go.transform.SetParent(transform, false);
                go.SetActive(false);
                _sparks[i] = new Spark { Node = go.transform };
            }

            for (var i = 0; i < TextPoolSize; i++)
            {
                var go = new GameObject("DamageNumber");
                go.transform.SetParent(transform, false);
                var mesh = go.AddComponent<TextMesh>();
                mesh.fontSize = 64;
                mesh.characterSize = 0.32f;
                mesh.alignment = TextAlignment.Center;
                mesh.anchor = TextAnchor.MiddleCenter;
                go.SetActive(false);
                _texts[i] = new FloatText { Mesh = mesh, Node = go.transform };
            }

            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _meleeClip = Synth("HitMelee", 0.13f, 170f, 70f, 0.5f, 9f);
            _gunClip = Synth("HitGun", 0.10f, 110f, 45f, 0.8f, 12f);
            _bowClip = Synth("HitBow", 0.11f, 340f, 200f, 0.3f, 10f);
            _deathClip = Synth("HitDeath", 0.30f, 240f, 50f, 0.35f, 6f);
        }

        private void OnEnable() => Monster.HitTaken += OnHitTaken;
        private void OnDisable() => Monster.HitTaken -= OnHitTaken;

        private void OnHitTaken(Monster monster, float amount, GameObject attacker, HitOutcome outcome)
        {
            if (monster == null) return;
            var archetype = WeaponArchetype.Melee;
            var controller = attacker != null ? attacker.GetComponent<WeaponController>() : null;
            if (controller != null && controller.CurrentDefinition != null)
                archetype = controller.CurrentDefinition.archetype;

            var point = monster.transform.position + Vector3.up * 1.1f;
            var killed = outcome == HitOutcome.Killed;
            Burst(point, archetype, killed);
            ShowNumber(point, amount, outcome);

            var clip = archetype == WeaponArchetype.Gun ? _gunClip
                : archetype == WeaponArchetype.Bow ? _bowClip
                : _meleeClip;
            if (clip != null) _audio.PlayOneShot(clip, 0.55f);
            if (killed && _deathClip != null) _audio.PlayOneShot(_deathClip, 0.5f);
        }

        private void Burst(Vector3 point, WeaponArchetype archetype, bool killed)
        {
            var material = killed ? _goldMat
                : archetype == WeaponArchetype.Gun ? _gunMat
                : archetype == WeaponArchetype.Bow ? _bowMat
                : _meleeMat;
            var count = killed ? 12 : 8;
            for (var n = 0; n < count; n++)
            {
                var spark = _sparks[_sparkCursor];
                _sparkCursor = (_sparkCursor + 1) % SparkPoolSize;
                var dir = Random.onUnitSphere;
                dir.y = Mathf.Abs(dir.y) * 0.7f + 0.25f;
                dir.Normalize();
                var speed = Random.Range(2.2f, killed ? 6f : 4.6f);
                spark.Velocity = dir * speed;
                spark.MaxLife = spark.Life = Random.Range(0.3f, 0.45f);
                var s = Random.Range(0.045f, 0.085f);
                spark.BaseScale = new Vector3(s, s, s * 2.6f);
                spark.Node.position = point;
                spark.Node.rotation = Quaternion.LookRotation(dir);
                spark.Node.localScale = spark.BaseScale;
                var renderer = spark.Node.GetComponent<MeshRenderer>();
                if (renderer != null) renderer.sharedMaterial = material;
                spark.Node.gameObject.SetActive(true);
            }
        }

        private void ShowNumber(Vector3 point, float amount, HitOutcome outcome)
        {
            var entry = _texts[_textCursor];
            _textCursor = (_textCursor + 1) % TextPoolSize;
            entry.BaseColor = outcome == HitOutcome.Killed
                ? new Color(1f, 0.8f, 0.25f)
                : outcome == HitOutcome.WrongKana
                    ? new Color(0.85f, 0.45f, 0.4f)
                    : Color.white;
            entry.Mesh.text = outcome == HitOutcome.WrongKana
                ? "MISS"
                : Mathf.RoundToInt(amount).ToString();
            entry.Mesh.color = entry.BaseColor;
            entry.MaxLife = entry.Life = 0.8f;
            entry.Node.position = point + Vector3.up * 0.55f;
            entry.Node.gameObject.SetActive(true);
        }

        private void Update()
        {
            var dt = Time.deltaTime;
            foreach (var spark in _sparks)
            {
                if (spark.Life <= 0f) continue;
                spark.Life -= dt;
                if (spark.Life <= 0f)
                {
                    spark.Node.gameObject.SetActive(false);
                    continue;
                }
                spark.Velocity.y -= 5.4f * dt;
                spark.Node.position += spark.Velocity * dt;
                var t = spark.Life / spark.MaxLife;
                spark.Node.localScale = spark.BaseScale * (0.25f + 0.75f * t);
            }

            var camera = Camera.main;
            foreach (var entry in _texts)
            {
                if (entry.Life <= 0f) continue;
                entry.Life -= dt;
                if (entry.Life <= 0f)
                {
                    entry.Node.gameObject.SetActive(false);
                    continue;
                }
                entry.Node.position += Vector3.up * (1.1f * dt);
                if (camera != null) entry.Node.rotation = camera.transform.rotation;
                var color = entry.BaseColor;
                color.a = Mathf.Clamp01(entry.Life / (entry.MaxLife * 0.6f));
                entry.Mesh.color = color;
            }
        }

        /// <summary>One shared spark material per flavour (same shader
        /// resolution as EnvironmentPalette: Standard in this pipeline).</summary>
        private static Material MakeMaterial(Color color)
        {
            var shader = Shader.Find("Standard") ?? Shader.Find("Unlit/Color");
            var material = new Material(shader) { name = "HitSpark" };
            material.color = color;
            return material;
        }

        /// <summary>A short synthesized impact clip: a pitched thump
        /// sweeping down under a noise burst, exponentially decaying.
        /// Generated once at startup — no audio assets in the APK.</summary>
        private static AudioClip Synth(string name, float seconds, float freqFrom,
                                       float freqTo, float noiseMix, float decay)
        {
            var samples = Mathf.Max(1, Mathf.RoundToInt(seconds * SampleRate));
            var clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            var data = new float[samples];
            var phase = 0f;
            for (var i = 0; i < samples; i++)
            {
                var t = i / (float)samples;
                var freq = Mathf.Lerp(freqFrom, freqTo, t);
                phase += 2f * Mathf.PI * freq / SampleRate;
                var env = Mathf.Exp(-decay * t);
                var noise = Random.Range(-1f, 1f);
                data[i] = (Mathf.Sin(phase) * (1f - noiseMix) + noise * noiseMix) * env * 0.8f;
            }
            clip.SetData(data, 0);
            return clip;
        }
    }
}
