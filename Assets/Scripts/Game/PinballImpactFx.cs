using UnityEngine;

namespace Game2048.Game
{
    /// <summary>
    /// 撞击反馈：球撞到任何东西就按冲击强度震屏 + 打火花。
    /// 挂在球上，球的碰撞事件能覆盖台面所有部件。
    /// </summary>
    public sealed class PinballImpactFx : MonoBehaviour
    {
        float _lastTime;

        void OnCollisionEnter(Collision collision)
        {
            if (Time.time - _lastTime < 0.045f) return;

            float speed = collision.relativeVelocity.magnitude;
            if (speed < 1.6f) return;

            _lastTime = Time.time;

            PinballScoreFx.AddShake(Mathf.Clamp(0.015f + speed * 0.007f, 0.02f, 0.16f));

            if (speed > 3.2f && collision.contactCount > 0)
            {
                var contact = collision.GetContact(0);
                SpawnSparks(contact.point, contact.normal, speed);
            }
        }

        void SpawnSparks(Vector3 position, Vector3 normal, float speed)
        {
            ParticlePool.Burst(
                position,
                normal,
                new Color(1f, 0.86f, 0.55f),
                Mathf.Clamp(8 + Mathf.RoundToInt(speed * 2f), 8, 24),
                2.5f,
                6f + speed,
                0.05f,
                0.14f);
        }

    }
}
