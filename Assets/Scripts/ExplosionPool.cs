using UnityEngine;
using System.Collections.Generic;

public class ExplosionPool : MonoBehaviour
{
    public static ExplosionPool Instance { get; private set; }

    [Header("Explosion Prefabs")]
    [SerializeField] ParticleSystem fireBlastPrefab;
    [SerializeField] ParticleSystem shockBlastPrefab;

    [Header("Pool Settings")]
    [SerializeField] int initialPoolSize = 10;
    [SerializeField] int maxPoolSize = 30;

    Queue<ParticleSystem> fireBlastPool = new Queue<ParticleSystem>();
    Queue<ParticleSystem> shockBlastPool = new Queue<ParticleSystem>();

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        InitializePools();
    }

    void InitializePools()
    {
        for (int i = 0; i < initialPoolSize; i++)
        {
            CreateFireBlast();
            CreateShockBlast();
        }
    }

    ParticleSystem CreateFireBlast()
    {
        ParticleSystem ps = Instantiate(fireBlastPrefab, transform);
        ps.gameObject.SetActive(false);
        
        var main = ps.main;
        main.stopAction = ParticleSystemStopAction.Disable;
        
        fireBlastPool.Enqueue(ps);
        return ps;
    }

    ParticleSystem CreateShockBlast()
    {
        ParticleSystem ps = Instantiate(shockBlastPrefab, transform);
        ps.gameObject.SetActive(false);
        
        var main = ps.main;
        main.stopAction = ParticleSystemStopAction.Disable;
        
        shockBlastPool.Enqueue(ps);
        return ps;
    }

    public void PlayFireBlast(Vector3 position)
    {
        ParticleSystem ps = GetFireBlast();
        if (ps == null) return;

        ps.transform.position = position;
        ps.gameObject.SetActive(true);
        ps.Play();
        
        StartCoroutine(ReturnToPoolWhenFinished(ps, fireBlastPool));
    }

    public void PlayShockBlast(Vector3 position)
    {
        ParticleSystem ps = GetShockBlast();
        if (ps == null) return;

        ps.transform.position = position;
        ps.gameObject.SetActive(true);
        ps.Play();
        
        StartCoroutine(ReturnToPoolWhenFinished(ps, shockBlastPool));
    }

    ParticleSystem GetFireBlast()
    {
        if (fireBlastPool.Count > 0)
        {
            return fireBlastPool.Dequeue();
        }

        if (transform.childCount < maxPoolSize)
        {
            return CreateFireBlast();
        }

        Debug.LogWarning("Fire blast pool exhausted!");
        return null;
    }

    ParticleSystem GetShockBlast()
    {
        if (shockBlastPool.Count > 0)
        {
            return shockBlastPool.Dequeue();
        }

        if (transform.childCount < maxPoolSize)
        {
            return CreateShockBlast();
        }

        Debug.LogWarning("Shock blast pool exhausted!");
        return null;
    }

    System.Collections.IEnumerator ReturnToPoolWhenFinished(ParticleSystem ps, Queue<ParticleSystem> pool)
    {
        yield return new WaitWhile(() => ps.isPlaying);
        
        ps.gameObject.SetActive(false);
        pool.Enqueue(ps);
    }
}
