using System.Collections.Generic;
using UnityEngine;
using VContainer;
using VContainer.Unity;

public class CrystalSpawner : MonoBehaviour
{
    [SerializeField] private List<CrystalItem> prefabs = new();
    [SerializeField] private float fallSpeed = 1.5f;
    [SerializeField] private float spawnInterval = 2f;
    [SerializeField] private float spawnY = 6f;
    [SerializeField] private float screenPadding = 0.5f;

    private IObjectResolver _resolver;
    private GameState _gameState;
    private float _timer;
    private Camera _cam;

    [Inject]
    public void Construct(IObjectResolver resolver, GameState gameState)
    {
        _resolver = resolver;
        _gameState = gameState;
    }

    private void Start()
    {
        _cam = Camera.main;
        _timer = 0f;
    }

    private void Update()
    {
        if (prefabs.Count == 0) 
            return;
        if (!_gameState.IsPlaying) 
            return;

        _timer += Time.deltaTime;
        if (_timer >= spawnInterval)
        {
            _timer -= spawnInterval;
            Spawn();
        }
    }

    private void Spawn()
    {
        float halfWidth = _cam.orthographicSize * _cam.aspect;
        float x = Random.Range(-halfWidth + screenPadding, halfWidth - screenPadding);

        var prefab = prefabs[Random.Range(0, prefabs.Count)];
        var crystal = _resolver.Instantiate(prefab, new Vector3(x, spawnY, 0f), Quaternion.identity);
        crystal.Init(fallSpeed);
    }
}