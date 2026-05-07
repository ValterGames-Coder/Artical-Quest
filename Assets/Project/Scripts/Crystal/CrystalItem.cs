using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using VContainer;

[RequireComponent(typeof(Collider2D))]
public class CrystalItem : MonoBehaviour
{
    [field: SerializeField] public CrystalData Data { get; private set; }
    [SerializeField] private LayerMask boardLayer;
    [SerializeField] private float rotateDuration = 0.12f;

    private GameState _gameState;
    private BoardService _board;

    private int _angle;
    private float _fallSpeed;
    private bool _dragging;
    private bool _placed;
    private bool _rotating;
    private bool _initialized;

    private readonly List<Transform> _points = new();
    private readonly List<Vector3> _offsets = new();
    private readonly List<TriangleCell> _occupied = new();

    private CancellationTokenSource _rotateCts;
    private Camera _camera;
    private SpriteRenderer _sprite;
    private Collider2D _collider;

    [Inject]
    public void Construct(GameState gameState, BoardService board)
    {
        _gameState = gameState;
        _board = board;
    }

    public void Init(float fallSpeed)
    {
        _collider = GetComponent<Collider2D>();
        _sprite = GetComponent<SpriteRenderer>();
        _camera = Camera.main;

        _fallSpeed = fallSpeed;
        _angle = 0;
        SetRotation(_angle);

        if (Data == null || Data.Frames.Count == 0) return;

        ApplyFrame(_angle);
        _initialized = true;
    }

    private void OnDestroy()
    {
        _rotateCts?.Cancel();
        _rotateCts?.Dispose();
        ClearPoints();
    }

    private void Update()
    {
        if (!_initialized || _placed) 
            return;
        if (_gameState is { IsPlaying: false }) 
            return;

        if (_dragging)
            HandleDrag();
        else
            Fall();
    }

    private void Fall()
    {
        transform.position += Vector3.down * (_fallSpeed * Time.deltaTime);
        SyncPoints();

        if (transform.position.y < -10f)
        {
            _gameState?.CrystalMissed.OnNext(this);
            Destroy(gameObject);
        }
    }

    private void HandleDrag()
    {
        var mouse = _camera.ScreenToWorldPoint(Input.mousePosition);
        mouse.z = 0f;
        transform.position = mouse;
        SyncPoints();

        if (!_rotating && (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Space)))
        {
            int next = (_angle + 60) % 360;
            _rotateCts?.Cancel();
            _rotateCts?.Dispose();
            _rotateCts = new CancellationTokenSource();
            RotateAsync(_angle, next, _rotateCts.Token).Forget();
        }
    }

    private void OnMouseDown()
    {
        if (_placed) 
            return;
        if (_gameState is { IsPlaying: false }) 
            return;
        
        _dragging = true;
    }

    private void OnMouseUp()
    {
        if (_placed || !_dragging) 
            return;
        _dragging = false;

        if (_points.Count > 0 && Data != null && Data.HasFrame(_angle))
        {
            if (TryPlace())
                Lock();
        }
    }

    private async UniTaskVoid RotateAsync(int from, int to, CancellationToken ct)
    {
        _rotating = true;
        _angle = to;
        ApplyFrame(to);

        float fromZ = from;
        float toZ = (from == 300 && to == 0) ? 360f : to;

        float elapsed = 0f;
        while (elapsed < rotateDuration)
        {
            if (ct.IsCancellationRequested) 
                break;
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / rotateDuration);
            t = t * t * (3f - 2f * t);
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(fromZ, toZ, t));
            await UniTask.Yield(PlayerLoopTiming.Update, ct);
        }

        SetRotation(_angle);
        _rotating = false;
    }

    private void ApplyFrame(int angle)
    {
        ClearPoints();
        var frame = Data?.GetFrame(angle);
        if (frame == null) 
            return;

        var center = transform.position;
        for (int i = 0; i < frame.Offsets.Count; i++)
        {
            var go = new GameObject($"Pt_{i}");
            go.transform.position = center + frame.Offsets[i];
            _points.Add(go.transform);
            _offsets.Add(frame.Offsets[i]);
        }
    }

    private void SyncPoints()
    {
        var center = transform.position;
        for (int i = 0; i < _points.Count; i++)
            if (_points[i])
                _points[i].position = center + _offsets[i];
    }

    private void ClearPoints()
    {
        foreach (var t in _points)
            if (t) Destroy(t.gameObject);
        _points.Clear();
        _offsets.Clear();
    }

    private bool TryPlace()
    {
        var frame = Data.GetFrame(_angle);
        if (frame == null) 
            return false;

        var targets = new List<TriangleCell>();

        for (int i = 0; i < _points.Count; i++)
        {
            var hit = Physics2D.OverlapPoint(_points[i].position, boardLayer);
            if (!hit) 
                return false;

            var cell = hit.GetComponent<TriangleCell>();
            if (!cell || cell.isOccupied || cell.isDown != frame.Orientations[i])
                return false;

            targets.Add(cell);
        }

        if (targets.Count != _points.Count) 
            return false;

        var snap = targets[0].transform.position - _points[0].position;
        transform.position += snap;
        SyncPoints();

        foreach (var c in targets)
            _board?.OccupyCell(c);
        _occupied.AddRange(targets);

        return true;
    }

    private void Lock()
    {
        _placed = true;
        _dragging = false;
        _rotateCts?.Cancel();
        _rotating = false;
        ClearPoints();

        _collider.enabled = false;
        _sprite.sortingOrder = 0;

        _gameState?.CrystalPlaced.OnNext(this);
        if (_gameState != null) 
            _gameState.PlacedCount.Value++;
    }

    private void SetRotation(int angle) =>
        transform.rotation = Quaternion.Euler(0f, 0f, angle);

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.green;
        foreach (var p in _points)
            if (p) Gizmos.DrawSphere(p.position, 0.04f);
    }
}