using PatiPatlatma.Entities.Players;
using PatiPatlatma.MapObjects;
using PatiPatlatma.PowerUps;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace PatiPatlatma.Data
{
    /// <summary>
    /// Bir bölümün "neyle" kurulacağı: karolar ve prefab'lar. <see cref="LevelData"/> "nereye" sorusunu cevaplar;
    /// ikisi ayrı tutulduğu için aynı harita farklı bir odada (temada) yeniden kullanılabilir.
    /// </summary>
    [CreateAssetMenu(menuName = "Pati Patlatma/Level Theme", fileName = "LevelTheme")]
    public sealed class LevelTheme : ScriptableObject
    {
        [Header("Karolar")]
        [SerializeField] private TileBase floorTile;
        [SerializeField] private TileBase bookshelfTile;
        [SerializeField] private TileBase borderTile;

        [Header("Sistemler")]
        [SerializeField] private FlameSpriteLibrary flames;

        [Header("Prefab'lar")]
        [SerializeField] private Player player;
        [SerializeField] private DestructibleBlock box;
        [SerializeField] private ExplosiveBarrel barrel;
        [SerializeField] private IndestructibleWall furniture;
        [SerializeField] private PortalTile portal;
        [SerializeField] private PowerUp powerUp;

        [Tooltip("Kapı çiftlerinin renkleri; i. çift i. sprite'ı kullanır.")]
        [SerializeField] private Sprite[] portalSprites = System.Array.Empty<Sprite>();

        public TileBase FloorTile => floorTile;
        public TileBase BookshelfTile => bookshelfTile;
        public TileBase BorderTile => borderTile;
        public FlameSpriteLibrary Flames => flames;
        public Player Player => player;
        public DestructibleBlock Box => box;
        public ExplosiveBarrel Barrel => barrel;
        public IndestructibleWall Furniture => furniture;
        public PortalTile Portal => portal;
        public PowerUp PowerUp => powerUp;

        public Sprite PortalSprite(int pairIndex) =>
            portalSprites.Length == 0 ? null : portalSprites[pairIndex % portalSprites.Length];

#if UNITY_EDITOR
        public void EditorConfigure(TileBase floor, TileBase bookshelf, TileBase border, FlameSpriteLibrary flameLibrary,
            Player playerPrefab, DestructibleBlock boxPrefab, ExplosiveBarrel barrelPrefab, IndestructibleWall furniturePrefab,
            PortalTile portalPrefab, PowerUp powerUpPrefab, Sprite[] portalColors)
        {
            floorTile = floor;
            bookshelfTile = bookshelf;
            borderTile = border;
            flames = flameLibrary;
            player = playerPrefab;
            box = boxPrefab;
            barrel = barrelPrefab;
            furniture = furniturePrefab;
            portal = portalPrefab;
            powerUp = powerUpPrefab;
            portalSprites = portalColors;
        }
#endif
    }
}
