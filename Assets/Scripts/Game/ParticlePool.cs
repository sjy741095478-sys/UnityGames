using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Game2048.Game
{
    /// <summary>
    /// 粒子对象池：预建固定数量的粒子系统反复复用，运行时不 new GameObject / Material，
    /// 避免弹球高频碰撞时产生 GC 卡顿。池满时直接丢弃本次特效，不做额外分配。
    /// </summary>
    public sealed class ParticlePool : MonoBehaviour
    {
        public static ParticlePool Instance;

        const int Capacity = 14;

        readonly List<ParticleSystem> _all = new List<ParticleSystem>();
        readonly Queue<ParticleSystem> _free = new Queue<ParticleSystem>();
        Material _material;

        void Awake()
        {
            Instance = this;

            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            _material = new Material(shader);

            for (int i = 0; i < Capacity; i++)
            {
                var ps = BuildOne(i);
                _all.Add(ps);
                _free.Enqueue(ps);
            }
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        ParticleSystem BuildOne(int index)
        {
            var go = new GameObject("PooledFx_" + index);
            go.transform.SetParent(transform, false);

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 7f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
            main.startColor = Color.white;
            main.gravityModifier = 0.55f;
            main.maxParticles = 32;

            var emission = ps.emission;
            emission.rateOverTime = 0f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 55f;
            shape.radius = 0.05f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(new Color(1f, 0.72f, 0.35f), 0.45f),
                    new GradientColorKey(new Color(1f, 0.35f, 0.18f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(0.8f, 0.55f),
                    new GradientAlphaKey(0f, 1f)
                });
            col.color = gradient;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.material = _material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;

            return ps;
        }

        /// <summary>打一发粒子；直接从池里取，取不到就丢弃（不新建对象）。</summary>
        public static void Burst(Vector3 position, Vector3 direction, Color tint,
            int count, float speedMin, float speedMax, float sizeMin, float sizeMax)
        {
            if (Instance == null) return;
            Instance.DoBurst(position, direction, tint, count, speedMin, speedMax, sizeMin, sizeMax);
        }

        void DoBurst(Vector3 position, Vector3 direction, Color tint,
            int count, float speedMin, float speedMax, float sizeMin, float sizeMax)
        {
            if (_free.Count == 0) return;

            var ps = _free.Dequeue();
            if (ps == null) return;

            ps.transform.position = position;
            if (direction.sqrMagnitude > 0.001f)
            {
                ps.transform.rotation = Quaternion.LookRotation(direction);
            }

            var main = ps.main;
            main.startColor = tint;
            main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);

            var emission = ps.emission;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Mathf.Clamp(count, 1, 30)) });

            ps.Clear();
            ps.Play();

            StartCoroutine(Release(ps, 1.1f));
        }

        IEnumerator Release(ParticleSystem ps, float delay)
        {
            yield return new WaitForSeconds(delay);

            if (ps == null) yield break;

            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (!_free.Contains(ps)) _free.Enqueue(ps);
        }
    }
}
