using UnityEngine;

namespace Game2048.Game
{
    /// <summary>
    /// 球是 GameMaster 在 Start 里 Instantiate 的，sceneLoaded 时还不存在，
    /// 所以这里持续扫描一段时间，给新出现的球挂上掉出保护。
    /// </summary>
    public sealed class PinballBallKeeperInstaller : MonoBehaviour
    {
        float _nextScan = 0.6f;
        int _rounds;

        void Update()
        {
            _nextScan -= Time.deltaTime;
            if (_nextScan > 0f) return;

            _nextScan = 1f;
            _rounds++;

            var bodies = Object.FindObjectsByType<Rigidbody>();
            for (int i = 0; i < bodies.Length; i++)
            {
                var rb = bodies[i];
                if (rb == null || rb.isKinematic) continue;
                if (rb.GetComponent<SphereCollider>() == null) continue;
                if (rb.GetComponent<PinballBallKeeper>() != null) continue;

                var keeper = rb.gameObject.AddComponent<PinballBallKeeper>();
                keeper.Bind();
            }

            if (_rounds >= 20) Destroy(this);
        }
    }
}
