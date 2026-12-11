using System;
using UnityEngine;

// The gap the player swims through to reach the next level. The scenery is built here from the sprites in
// Resources/ExitPassage: on each side a tall rock with coral next to the gap, and a sandy island with kelp
// further out, standing on the bottom of the screen. They rise into place when the passage appears.
[RequireComponent(typeof(BoxCollider))]
public class LevelExitPassage : MonoBehaviour
{
    [SerializeField] private float gapHalfWidth = 1.25f;   // Open water between the two rocks
    [SerializeField] private float rockHeight = 2.9f;      // World units
    [SerializeField] private float islandHeight = 1.9f;
    [SerializeField] private float riseTime = 1.2f;

    private Action entered;
    private bool mustLeaveFirst;
    private Transform scenery;
    private Vector3 sceneryTarget;
    private float sceneryDrop, riseTimer;

    void Awake()
    {
        // Entrance trigger spans the whole gap, so swimming through anywhere counts
        BoxCollider entrance = GetComponent<BoxCollider>();
        Vector3 size = entrance.size;
        size.x = gapHalfWidth * 2f;
        entrance.size = size;

        BuildScenery();
    }

    void BuildScenery()
    {
        Sprite rock = Resources.Load<Sprite>("ExitPassage/exit_pyramid");
        Sprite island = Resources.Load<Sprite>("ExitPassage/exit_island");
        if (rock == null || island == null) return;

        // Floor = bottom edge of the screen, in this object's local space
        Camera cam = Camera.main;
        float floorY = cam != null ? cam.transform.position.y - cam.orthographicSize - transform.position.y : -1.5f;

        var root = new GameObject("Passage Scenery");
        scenery = root.transform;
        scenery.SetParent(transform, false);

        float rockScale = rockHeight / rock.bounds.size.y;
        float rockW = rock.bounds.size.x * rockScale;
        float islandScale = islandHeight / island.bounds.size.y;
        float islandW = island.bounds.size.x * islandScale;
        const float sink = 0.06f;                       // Bottoms dip a little below the screen edge
        const float overlap = 0.35f;                    // Island tucks behind the rock

        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f;
            bool flip = i == 1;                         // The sheet's rock peaks towards the right: as is on the left, mirrored on the right

            // Island first (further out, behind), then the rock beside the gap
            float rockCentre = side * (gapHalfWidth + rockW * 0.5f);
            float islandCentre = side * (gapHalfWidth + rockW - overlap + islandW * 0.5f);

            AddPiece(island, islandCentre, floorY + islandHeight * (0.5f - sink), islandScale, -6, i == 1);
            AddPiece(rock, rockCentre, floorY + rockHeight * (0.5f - sink), rockScale, -5, flip);
        }

        sceneryTarget = scenery.localPosition;
        sceneryDrop = rockHeight + 0.5f;
        scenery.localPosition = sceneryTarget + Vector3.down * sceneryDrop;
    }

    void AddPiece(Sprite sprite, float x, float y, float scale, int order, bool flipX)
    {
        var go = new GameObject(sprite.name);
        go.transform.SetParent(scenery, false);
        go.transform.localPosition = new Vector3(x, y, 0f);
        go.transform.localScale = new Vector3(scale, scale, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
        sr.flipX = flipX;                               // Before the collider is built: it reads the flip in Awake
        go.AddComponent<SpriteShapeCollider>();
    }

    void Update()
    {
        if (scenery == null || riseTimer >= riseTime) return;
        riseTimer += Time.deltaTime;
        float rise = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(riseTimer / riseTime));
        scenery.localPosition = sceneryTarget + Vector3.down * sceneryDrop * (1f - rise);
    }

    public void Open(PlayerMovement player, Action onEntered)
    {
        entered = onEntered;
        if (player.TryGetComponent(out Collider playerCollider))
        {
            BoxCollider entrance = GetComponent<BoxCollider>();
            Vector3 center = transform.TransformPoint(entrance.center);
            mustLeaveFirst = new Bounds(center, entrance.size).Intersects(playerCollider.bounds);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (entered == null || mustLeaveFirst || !other.CompareTag("Player")) return;

        Action proceed = entered;
        entered = null;
        proceed();
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player")) mustLeaveFirst = false;
    }
}
