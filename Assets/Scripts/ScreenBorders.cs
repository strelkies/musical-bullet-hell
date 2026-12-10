using UnityEngine;

public class ScreenBorders : MonoBehaviour
{
    public float wallThickness = 2f;
    public PhysicsMaterial2D wallMaterial;

    void Start()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        float halfHeight = cam.orthographicSize;
        float halfWidth  = cam.orthographicSize * cam.aspect;
        Vector2 camPos = cam.transform.position;

        CreateWall("Floor", new Vector2(camPos.x, camPos.y - halfHeight - (wallThickness * 0.5f)),
                   new Vector2((halfWidth * 2f) + (wallThickness * 2f), wallThickness), "Ground");

        CreateWall("Ceiling", new Vector2(camPos.x, camPos.y + halfHeight + (wallThickness * 0.5f)),
                   new Vector2((halfWidth * 2f) + (wallThickness * 2f), wallThickness), "Untagged");

        CreateWall("LeftWall", new Vector2(camPos.x - halfWidth - (wallThickness * 0.5f), camPos.y),
                   new Vector2(wallThickness, halfHeight * 2f), "Untagged");

        CreateWall("RightWall", new Vector2(camPos.x + halfWidth + (wallThickness * 0.5f), camPos.y),
                   new Vector2(wallThickness, halfHeight * 2f), "Untagged");
    }

    // Update is called once per frame
    private void CreateWall(string wallName, Vector2 position, Vector2 size, string tagName)
    {
        GameObject wall = new GameObject(wallName);
        wall.transform.SetParent(transform);
        wall.transform.position = position;
        wall.tag = tagName;

        int groundLayerIndex = LayerMask.NameToLayer("Ground");
        if (tagName == "Ground" && groundLayerIndex != -1)
        {
            wall.layer = groundLayerIndex;
        }

        BoxCollider2D col = (BoxCollider2D)wall.AddComponent(typeof(BoxCollider2D));
        col.size = size;
        if (wallMaterial != null) col.sharedMaterial = wallMaterial;
    }
}
