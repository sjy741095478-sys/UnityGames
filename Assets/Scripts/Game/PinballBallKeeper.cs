using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game2048.Game
{
    /// <summary>
    /// 球掉出台面后自动回到出生点，避免玩家卡死在一个空台面上。
    /// 运行时挂在球上，不改它的场景。
    /// </summary>
    public sealed class PinballBallKeeper : MonoBehaviour
    {
        Vector3 _home;
        Quaternion _homeRotation;
        Rigidbody _body;
        float _outTimer;
        Vector3 _lastPos;
        float _stuckTimer;

        public void Bind()
        {
            // 只轻微放大：发射道宽度有限，放太大球会卡在通道里出不来
            transform.localScale = transform.localScale * 1.12f;

            MakeMetallic();
            AddTrail();

            if (GetComponent<PinballImpactFx>() == null)
            {
                gameObject.AddComponent<PinballImpactFx>();
            }

            _home = transform.position;
            _homeRotation = transform.rotation;
            _body = GetComponent<Rigidbody>();
        }

        void MakeMetallic()
        {
            var renderer = GetComponent<Renderer>();
            if (renderer == null) return;

            var mat = renderer.material;

            // 能量球贴图（球面 UV，会自然包成一颗发光球）
            var orb = Resources.Load<Sprite>("Art/orb");
            if (orb != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", orb.texture);
                if (mat.HasProperty("_EmissionMap")) mat.SetTexture("_EmissionMap", orb.texture);
            }

            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.92f);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.94f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.96f, 0.97f, 1f));
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", new Color(0.55f, 0.65f, 0.8f) * 0.6f);
        }

        void AddTrail()
        {
            var trail = GetComponent<TrailRenderer>();
            if (trail == null) trail = gameObject.AddComponent<TrailRenderer>();

            trail.time = 0.32f;
            trail.startWidth = 0.34f;
            trail.endWidth = 0.02f;
            trail.minVertexDistance = 0.06f;
            trail.numCapVertices = 4;
            trail.alignment = LineAlignment.View;

            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            trail.material = mat;

            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(0.75f, 0.95f, 1f), 0f),
                    new GradientColorKey(new Color(0.35f, 0.65f, 1f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0.85f, 0f),
                    new GradientAlphaKey(0f, 1f)
                });
            trail.colorGradient = gradient;
        }

        void Update()
        {
            // 卡死解救：球在台面某处长时间几乎不动，就随机推一把
            var body = _body != null ? _body : GetComponent<Rigidbody>();
            bool slow = body != null && body.linearVelocity.sqrMagnitude < 0.25f;
            bool moved = (transform.position - _lastPos).sqrMagnitude < 0.01f;

            if (slow && moved && transform.position.y > -8f)
            {
                _stuckTimer += Time.deltaTime;
                if (_stuckTimer > 2.5f)
                {
                    _stuckTimer = 0f;
                    var push = new Vector3(Random.Range(-0.8f, 0.8f), 1f, Random.Range(-0.3f, 0.3f)).normalized * 3f;
                    body.AddForce(push, ForceMode.Impulse);
                }
            }
            else
            {
                _stuckTimer = 0f;
            }
            _lastPos = transform.position;

            if (transform.position.y > -8f)
            {
                _outTimer = 0f;
                return;
            }

            _outTimer += Time.deltaTime;
            if (_outTimer < 0.4f) return;

            _outTimer = 0f;
            PinballGameLoop.NotifyBallLost();
            transform.SetPositionAndRotation(_home, _homeRotation);

            if (_body != null)
            {
                _body.linearVelocity = Vector3.zero;
                _body.angularVelocity = Vector3.zero;
            }
        }
    }

    public static class PinballBallSpawner
    {
        public static void AttachToBalls()
        {
            var balls = GameObject.Find("Balls");
            if (balls == null) return;

            var keepers = balls.GetComponentsInChildren<PinballBallKeeper>();
            if (keepers != null && keepers.Length > 0) return;

            var bodies = balls.GetComponentsInChildren<Rigidbody>();
            for (int i = 0; i < bodies.Length; i++)
            {
                var rb = bodies[i];
                if (rb == null) continue;
                var keeper = rb.gameObject.AddComponent<PinballBallKeeper>();
                keeper.Bind();
            }
        }
    }
}
