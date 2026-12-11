using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.SceneManagement;

// Неделя 14–15: object pooling. Пули, стрелы, сферы босса и частицы создаются один раз,
// потом выключаются и включаются снова — без Instantiate/Destroy на каждый выстрел и без пауз GC.
// Один ObjectPool на каждый префаб. При выгрузке сцены объекты уничтожаются вместе с ней — пулы очищаем.
public static class Pool
{
    static readonly Dictionary<GameObject, ObjectPool<GameObject>> pools = new Dictionary<GameObject, ObjectPool<GameObject>>();
    static readonly Dictionary<GameObject, ObjectPool<GameObject>> owners = new Dictionary<GameObject, ObjectPool<GameObject>>();
    static bool hooked;

    public static T Spawn<T>(T prefab, Vector3 position, Quaternion rotation) where T : Component
    {
        GameObject go = Spawn(prefab.gameObject, position, rotation);
        return go != null ? go.GetComponent<T>() : null;
    }

    public static GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        if (prefab == null)
            return null;
        Hook();
        if (!pools.TryGetValue(prefab, out var pool))
        {
            pool = new ObjectPool<GameObject>(
                createFunc: () => Create(prefab),
                actionOnGet: null,                                  // Включаем сами — уже на нужном месте.
                actionOnRelease: go => go.SetActive(false),
                actionOnDestroy: go =>
                {
                    // Пул переполнен — лишний объект удаляем. При выходе из Play Mode пулы очищаются
                    // уже в режиме редактора: там Destroy даёт ошибку, а сцену Unity и так удалит сама.
                    if (go != null && Application.isPlaying)
                        Object.Destroy(go);
                },
                collectionCheck: false, defaultCapacity: 16, maxSize: 128);
            pools[prefab] = pool;
        }
        GameObject g = pool.Get();
        owners[g] = pool;
        g.transform.SetPositionAndRotation(position, rotation);
        g.SetActive(true);                                          // OnEnable снаряда видит правильный поворот.
        ParticleSystem ps = g.GetComponent<ParticleSystem>();
        if (ps != null)
        {
            ps.Clear(true);
            ps.Play(true);
        }
        return g;
    }

    // Вместо Destroy: если объект из пула — возвращаем его в пул, иначе обычный Destroy.
    public static void Despawn(GameObject go)
    {
        if (go == null || !Application.isPlaying)
            return;   // Выход из Play Mode: Unity сам уничтожает сцену.
        if (owners.TryGetValue(go, out var pool))
        {
            if (go.activeSelf)                                      // Защита от двойного Release.
                pool.Release(go);
        }
        else
        {
            Object.Destroy(go);
        }
    }

    public static int CountAll(GameObject prefab) => pools.TryGetValue(prefab, out var p) ? p.CountAll : 0;

    static GameObject Create(GameObject prefab)
    {
        GameObject go = Object.Instantiate(prefab);
        go.SetActive(false);                                        // Сразу выключаем: включит Spawn уже на месте.
        go.name = prefab.name;
        // Частицы раньше удаляли себя (Stop Action = Destroy). В пуле они возвращаются через колбэк.
        ParticleSystem ps = go.GetComponent<ParticleSystem>();
        if (ps != null)
        {
            var main = ps.main;
            if (main.stopAction == ParticleSystemStopAction.Destroy)
            {
                main.stopAction = ParticleSystemStopAction.Callback;
                go.AddComponent<PooledParticles>();
            }
        }
        return go;
    }

    static void Hook()
    {
        if (hooked)
            return;
        hooked = true;
        SceneManager.sceneUnloaded += _ =>
        {
            pools.Clear();
            owners.Clear();
        };
    }
}

// Частицы доиграли — возвращаемся в пул (вызывается Unity при Stop Action = Callback).
public class PooledParticles : MonoBehaviour
{
    void OnParticleSystemStopped()
    {
        Pool.Despawn(gameObject);
    }
}
