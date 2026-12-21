using Game2048.Pinball;
using Game2048.Controls;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GatilhoPinball : MonoBehaviour
{
    private GameObject ball;

    public int MinImpulseForce = 20;
    public int MaxImpulseForce = 70;
    public float SecondsToFullCharge = 2.5f;
    private float curr_ImpulseForce;

    public Color emptyColor;
    public Color fullColor;

    private float timer = 0;
    bool canShoot = true;
    bool _wasHolding;
    float _lastShotTime = -10f;

    private AudioSource soundEffect;
    private MeshRenderer my_meshrenderer;

    // Start is called before the first frame update
    void LateUpdate()
    {
        _wasHolding = BallInLane() && (InputBridge.PointerHeld || PinballKeys.GetKey(KeyCode.Space));
    }

    void Start()
    {


        curr_ImpulseForce = MinImpulseForce;
        my_meshrenderer = GetComponent<MeshRenderer>();
        soundEffect = GetComponent<AudioSource>();
    }

    // Update is called once per frame
    /// <summary>
    /// 球是否静止在发射道里。
    /// 不再用坐标判断（这个项目的台面朝向和尺寸跟我们的假设不一样），
    /// 改成看速度：球基本不动就认为可以蓄力发射。
    /// </summary>
    bool BallInLane()
    {
        if (ball == null) ball = FindBall();
        if (ball == null) return false;

        var body = ball.GetComponent<Rigidbody>();
        if (body == null) return false;

        return body.linearVelocity.sqrMagnitude < 1f;
    }

    /// <summary>三级查找球：标签 → 名字 → 场景里最近的球形刚体。</summary>
    GameObject FindBall()
    {
        var tagged = GameObject.FindGameObjectWithTag("Player");
        if (tagged != null) return tagged;

        var named = GameObject.Find("Balls");
        if (named != null) return named;

        var bodies = Object.FindObjectsByType<Rigidbody>();
        float nearest = float.MaxValue;
        Rigidbody pick = null;

        for (int i = 0; i < bodies.Length; i++)
        {
            var rb = bodies[i];
            if (rb == null || rb.isKinematic) continue;
            if (rb.GetComponent<SphereCollider>() == null) continue;

            float d = (rb.transform.position - transform.position).sqrMagnitude;
            if (d < nearest)
            {
                nearest = d;
                pick = rb;
            }
        }

        return pick != null ? pick.gameObject : null;
    }

    void Update()
    {
        // 手机上按住屏幕蓄力、松手发射，同时兼容键盘空格
        bool holding = BallInLane() && (InputBridge.PointerHeld || PinballKeys.GetKey(KeyCode.Space));

        if (holding)
        {
            timer += Time.deltaTime;

            Color lerpedColor = Color.Lerp(emptyColor, fullColor, timer/SecondsToFullCharge);

            my_meshrenderer.material.color = lerpedColor;
            my_meshrenderer.material.SetColor("_EmissionColor", lerpedColor);

            if (curr_ImpulseForce < MaxImpulseForce)
            {
                float ChargeIncreaseRate = Time.deltaTime / SecondsToFullCharge;
                curr_ImpulseForce += (MaxImpulseForce - MinImpulseForce) * ChargeIncreaseRate;
            }
        }
        
        // 球一旦离开发射区 holding 就会变 false，这里加冷却防止被反复踢回原地
        if (_wasHolding && !holding && Time.time - _lastShotTime > 0.8f)
        {
            _lastShotTime = Time.time;
            if (canShoot)
            {
                ball = FindBall();
                ball.GetComponent<Rigidbody>().AddForce(transform.up * curr_ImpulseForce, ForceMode.Impulse);
            }
            soundEffect.volume = curr_ImpulseForce / MaxImpulseForce;
            soundEffect.Play();
            curr_ImpulseForce = MinImpulseForce;
            timer = 0f;
            my_meshrenderer.material.color = emptyColor;
            my_meshrenderer.material.SetColor("_EmissionColor", emptyColor);
            timer = 0;
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        canShoot = true;
    }

    void OnCollisionExit(Collision collision)
    {
        canShoot = false;
    }
}
