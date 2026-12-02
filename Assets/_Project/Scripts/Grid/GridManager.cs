using PatiPatlatma.Core.Services;
using PatiPatlatma.Interfaces;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace PatiPatlatma.Grid
{
    /// <summary>
    /// <see cref="GridModel"/>'i sahneye bağlayan adaptör. Dünya ↔ grid dönüşümünün TEK noktasıdır
    /// ve Unity'nin Grid bileşeniyle hizalıdır. Statik duvarları Tilemap'ten okur.
    /// </summary>
    [DefaultExecutionOrder(-500)]
    [RequireComponent(typeof(UnityEngine.Grid))]
    public sealed class GridManager : MonoBehaviour
    {
        [SerializeField, Min(1)] private int width = 15;
        [SerializeField, Min(1)] private int height = 13;
        [Tooltip("Kırılmaz duvar karolarının bulunduğu Tilemap. Karo olan her hücre statik engel olur.")]
        [SerializeField] private Tilemap solidTilemap;

        private UnityEngine.Grid _unityGrid;

        public GridModel Model { get; private set; }
        public int Width => width;
        public int Height => height;

        private void Awake()
        {
            _unityGrid = GetComponent<UnityEngine.Grid>();
            Model = new GridModel(width, height);
            ReadSolidTerrain();
            Model.OccupantMoved += DispatchStepTriggers;
            ServiceLocator.Register(this);
        }

        private void OnDestroy() => ServiceLocator.Unregister(this);

        /// <summary>Bir işgalci yeni hücreye girdiğinde o hücredeki IStepTrigger'ları (kapan, power-up, kapı) haberdar eder.</summary>
        private void DispatchStepTriggers(IGridOccupant mover, GridPosition from, GridPosition to)
        {
            foreach (var trigger in Model.GetOccupants<IStepTrigger>(to))
                if (!ReferenceEquals(trigger, mover)) trigger.OnEntered(mover);
        }

        public void Configure(int newWidth, int newHeight, Tilemap solid)
        {
            width = newWidth;
            height = newHeight;
            solidTilemap = solid;
        }

        public GridPosition WorldToCell(Vector3 world) => GridPosition.From(_unityGrid.WorldToCell(world));

        public Vector3 CellToWorld(GridPosition p) => _unityGrid.GetCellCenterWorld(p.ToVector3Int());

        public Vector3 GridCenterWorld =>
            (CellToWorld(GridPosition.Zero) + CellToWorld(new GridPosition(width - 1, height - 1))) * 0.5f;

        private void ReadSolidTerrain()
        {
            if (solidTilemap == null) return;
            foreach (var cell in Model.AllCells())
                if (solidTilemap.HasTile(cell.Position.ToVector3Int()))
                    Model.SetSolidTerrain(cell.Position, true);
        }

        private void OnDrawGizmosSelected()
        {
            var g = GetComponent<UnityEngine.Grid>();
            Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.6f);
            var min = g.CellToWorld(Vector3Int.zero);
            var size = new Vector3(width * g.cellSize.x, height * g.cellSize.y, 0f);
            Gizmos.DrawWireCube(min + size * 0.5f, size);
        }
    }
}
