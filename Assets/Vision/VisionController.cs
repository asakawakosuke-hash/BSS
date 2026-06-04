using UnityEngine;

namespace VisionSystem
{
    public class VisionController : MonoBehaviour
    {
        [Header("判定")]
        [SerializeReference]
        private VisionComponent _vision;

        [Header("描画")]
        [SerializeField] private TilemapController _tilemapController;
        [SerializeField] private Material _visionMaterial;
        [SerializeField]
        private VisionMeshBuilder.Settings _meshSettings = new()
        {
            range = 5f,
            fieldOfView = 20f,
            rayCount = 48,
        };

        public event System.Action<VisionComponent> OnPlayerDetected;

        private Transform _player;

        // 方向数分の配列
        private VisionMeshBuilder[] _meshBuilders;
        private IVisionRenderer[] _renderers;
        private int _directionCount;

        private void Start()
        {
            var go = GameObject.FindWithTag("Player");
            _player = go != null ? go.transform : null;

            _vision?.Initialize(_tilemapController);
            Subscribe(_vision);

            InitializeRenderers();
        }

        private void InitializeRenderers()
        {
            // 既存のレンダラーをクリーンアップ
            CleanupRenderers();

            _directionCount = _vision?.GetDirectionCount() ?? 1;
            _meshBuilders = new VisionMeshBuilder[_directionCount];
            _renderers = new IVisionRenderer[_directionCount];

            for (int i = 0; i < _directionCount; i++)
            {
                _meshBuilders[i] = new VisionMeshBuilder(_tilemapController);
                _meshBuilders[i].Initialize(_meshSettings);

                _renderers[i] = new OverlayVisionRenderer(_visionMaterial);
                _renderers[i].Initialize(gameObject);
            }
        }

        private void CleanupRenderers()
        {
            if (_renderers == null) return;
            foreach (var r in _renderers)
                r?.Cleanup();
            _renderers = null;
            _meshBuilders = null;
        }

        private void Update()
        {
            _vision?.Tick(transform, _player);

            // 方向数が変わった場合（SetVision後など）に再初期化
            int currentCount = _vision?.GetDirectionCount() ?? 1;
            if (currentCount != _directionCount)
                InitializeRenderers();

            UpdateMesh();
        }

        private void UpdateMesh()
        {
            if (_vision == null || _renderers == null) return;

            if (!_vision.IsActive)
            {
                foreach (var r in _renderers) r.SetVisible(false);
                return;
            }

            // 全方向のメッシュを更新
            var directions = GetDirectionsFromVision();
            for (int i = 0; i < _directionCount; i++)
            {
                _renderers[i].SetVisible(true);
                var mesh = _meshBuilders[i].Build(transform.position, directions[i], _meshSettings);
                _renderers[i].Render(mesh, transform.position);
            }
        }

        // VisionComponentのGetDirectionVectorsはprotectedなので、
        // publicラッパーをVisionComponentに追加するか、
        // GetPrimaryDirection相当をインデックス指定で取得する
        private Vector2[] GetDirectionsFromVision()
        {
            // VisionComponentにGetDirectionVectors()のpublicラッパーが必要（後述）
            return _vision.GetDirectionVectors();
        }

        public void SetVision(VisionComponent vision)
        {
            Unsubscribe(_vision);
            _vision = vision;
            Subscribe(_vision);
            InitializeRenderers(); // 方向数が変わるので再初期化
        }

        private void Subscribe(VisionComponent v)
        {
            if (v != null) v.OnPlayerDetected += HandleDetection;
        }

        private void Unsubscribe(VisionComponent v)
        {
            if (v != null) v.OnPlayerDetected -= HandleDetection;
        }

        private void HandleDetection(VisionComponent source)
        {
            if (_renderers == null) return;
            foreach (var r in _renderers)
                r.SetColor(new Color(1f, 0f, 0f, 0.6f));
            OnPlayerDetected?.Invoke(source);
        }

        private void OnDestroy()
        {
            Unsubscribe(_vision);
            CleanupRenderers();
        }

        /// <summary>
        /// 全視界を90°単位で回転（正=左回転, 負=右回転）
        /// </summary>
        public void RotateFacing(int angleDeg)
        {
            _vision?.RotateFacing(angleDeg);
        }

        /// <summary>
        /// 絶対指定で上書きしたい場合用
        /// </summary>
        public void SetFacing(DirectionFlags facing)
        {
            if (_vision == null) return;
            _vision.DirectionMask = facing;
        }
    }
}