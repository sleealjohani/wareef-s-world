#nullable enable
using System.Collections.Generic;
using UnityEngine;
using WareefsWorld.Core;

namespace WareefsWorld.Gameplay
{
    /// <summary>Describes one furniture placeholder the room builder should spawn.</summary>
    public readonly struct FurnitureSpec
    {
        public readonly string Name;
        public readonly Vector3 Position;
        public readonly Vector3 Size;
        public readonly Color Color;
        public readonly string? StationId;      // non-null => an interactable station sits here
        public readonly string? StationVerb;    // "Sit", "Open", "Look"
        public readonly Vector3 ApproachOffset;  // where the character stands to use it, relative to Position

        public FurnitureSpec(string name, Vector3 position, Vector3 size, Color color,
            string? stationId = null, string? stationVerb = null, Vector3 approachOffset = default)
        {
            Name = name;
            Position = position;
            Size = size;
            Color = color;
            StationId = stationId;
            StationVerb = stationVerb;
            ApproachOffset = approachOffset;
        }
    }

    /// <summary>References the builder hands back so the bootstrap can wire stations and camera.</summary>
    public sealed class RoomHandles
    {
        public Transform Root = null!;
        public readonly List<(FurnitureSpec spec, Transform body, Transform approach)> Furniture = new();
        public Bounds FloorBounds;
    }

    /// <summary>
    /// Builds the entire bedroom procedurally from primitives at runtime.
    /// </summary>
    /// <remarks>
    /// This is the deliberate seam that lets the game run and be iterated on with zero art. Every
    /// object here is a grey-box stand-in for something a 3D artist must model: the floor, the four
    /// walls, the rug, and each piece of furniture. The layout, dimensions (a 4×5 m room), station
    /// positions and approach points are real and load-bearing — an artist replaces the <em>meshes</em>
    /// under these transforms without moving them, and the gameplay keeps working. Nothing here is
    /// throwaway; it is the coordinate system the finished room will inhabit. See docs/ART_TODO.md for
    /// exactly what has to be delivered to make each placeholder real.
    /// </remarks>
    public sealed class RoomBuilder
    {
        // Room is 4 m (X) by 5 m (Z), 2.7 m tall. Origin at floor centre.
        public const float Width = 4f;
        public const float Depth = 5f;
        public const float Height = 2.7f;
        private const float WallThickness = 0.1f;

        private static readonly Color WallColor = new(0.96f, 0.91f, 0.86f);   // warm plaster
        private static readonly Color FloorColor = new(0.80f, 0.68f, 0.55f);  // light wood
        private static readonly Color RugColor = new(0.86f, 0.72f, 0.72f);    // dusty rose

        private readonly Shader _litShader;
        private readonly Dictionary<Color, Material> _materialCache = new();

        public RoomBuilder()
        {
            // Match the active pipeline so grey-box materials never render magenta before URP is assigned.
            _litShader = ShaderCatalog.Lit();
        }

        /// <summary>The furniture layout of the v1 room. One place to read the whole room's contents.</summary>
        public static IReadOnlyList<FurnitureSpec> DefaultLayout() => new[]
        {
            // Study desk against the far wall — the productivity heart of the room.
            new FurnitureSpec("StudyDesk", new Vector3(-1.1f, 0.375f, 2.0f), new Vector3(1.2f, 0.75f, 0.6f),
                new Color(0.65f, 0.45f, 0.32f), StationIds.StudyDesk, "Sit", new Vector3(0f, 0f, -0.7f)),

            // Bed in the near-left corner.
            new FurnitureSpec("Bed", new Vector3(-1.15f, 0.3f, -1.4f), new Vector3(1.4f, 0.5f, 2.0f),
                new Color(0.72f, 0.78f, 0.85f), StationIds.Bed, "Rest", new Vector3(0.95f, 0f, 0f)),

            // Wardrobe on the left wall.
            new FurnitureSpec("Wardrobe", new Vector3(-1.7f, 1.0f, 0.4f), new Vector3(0.5f, 2.0f, 1.0f),
                new Color(0.55f, 0.40f, 0.30f), StationIds.Wardrobe, "Open", new Vector3(0.75f, 0f, 0f)),

            // Window on the far wall — the weather and time-of-day read through here.
            new FurnitureSpec("Window", new Vector3(0.9f, 1.4f, 2.44f), new Vector3(1.2f, 1.2f, 0.06f),
                new Color(0.70f, 0.85f, 0.95f), StationIds.Window, "Look", new Vector3(0f, 0f, -0.8f)),

            // Bookshelf / diary nook on the right wall.
            new FurnitureSpec("Bookshelf", new Vector3(1.7f, 0.9f, -0.6f), new Vector3(0.4f, 1.8f, 1.4f),
                new Color(0.60f, 0.42f, 0.30f), StationIds.Diary, "Open", new Vector3(-0.7f, 0f, 0f)),

            // A soft chair near the middle for first-person / idle.
            new FurnitureSpec("Plant", new Vector3(1.5f, 0.4f, 1.9f), new Vector3(0.4f, 0.8f, 0.4f),
                new Color(0.45f, 0.62f, 0.40f)),
        };

        /// <summary>Instantiate the room under a fresh root and return handles to its parts.</summary>
        public RoomHandles Build(IReadOnlyList<FurnitureSpec>? layout = null)
        {
            layout ??= DefaultLayout();
            var handles = new RoomHandles();

            var root = new GameObject("Room").transform;
            handles.Root = root;

            BuildFloor(root, handles);
            BuildWalls(root);
            BuildRug(root);

            foreach (var spec in layout)
            {
                var body = BuildBox(spec.Name, spec.Position, spec.Size, spec.Color, root);
                Transform approach;
                if (spec.StationId != null)
                {
                    var ap = new GameObject($"{spec.Name}_Approach").transform;
                    ap.SetParent(root);
                    ap.position = spec.Position + spec.ApproachOffset;
                    // Approach faces the furniture, so the character settles looking at it.
                    var toFurniture = (spec.Position - ap.position);
                    toFurniture.y = 0f;
                    if (toFurniture.sqrMagnitude > 0.0001f)
                        ap.rotation = Quaternion.LookRotation(toFurniture.normalized, Vector3.up);
                    approach = ap;
                }
                else
                {
                    approach = body;
                }
                handles.Furniture.Add((spec, body, approach));
            }

            Log.Info($"Room built: {layout.Count} furniture pieces, {Width}×{Depth}m floor.");
            return handles;
        }

        private void BuildFloor(Transform root, RoomHandles handles)
        {
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.transform.SetParent(root);
            floor.transform.localScale = new Vector3(Width, WallThickness, Depth);
            floor.transform.position = new Vector3(0f, -WallThickness * 0.5f, 0f);
            Paint(floor, FloorColor);
            floor.AddComponent<FloorMarker>(); // classifies this collider as walkable for taps
            floor.isStatic = true;
            handles.FloorBounds = new Bounds(Vector3.zero, new Vector3(Width, 0.02f, Depth));
        }

        private void BuildWalls(Transform root)
        {
            float h = Height;
            // Far (+Z) and near (-Z) walls span X; left (-X) and right (+X) walls span Z.
            MakeWall("Wall_Far", new Vector3(0, h / 2, Depth / 2), new Vector3(Width, h, WallThickness), root);
            MakeWall("Wall_Near", new Vector3(0, h / 2, -Depth / 2), new Vector3(Width, h, WallThickness), root);
            MakeWall("Wall_Left", new Vector3(-Width / 2, h / 2, 0), new Vector3(WallThickness, h, Depth), root);
            MakeWall("Wall_Right", new Vector3(Width / 2, h / 2, 0), new Vector3(WallThickness, h, Depth), root);
        }

        private void MakeWall(string name, Vector3 pos, Vector3 size, Transform root)
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = name;
            wall.transform.SetParent(root);
            wall.transform.position = pos;
            wall.transform.localScale = size;
            wall.layer = LayerMask.NameToLayer("Default");
            Paint(wall, WallColor);
            wall.isStatic = true;
        }

        private void BuildRug(Transform root)
        {
            var rug = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rug.name = "Rug";
            rug.transform.SetParent(root);
            rug.transform.localScale = new Vector3(2.2f, 0.02f, 2.6f);
            rug.transform.position = new Vector3(0.1f, 0.011f, 0.2f);
            Paint(rug, RugColor);
            Object.Destroy(rug.GetComponent<Collider>()); // the rug is decoration, not an obstacle
            rug.isStatic = true;
        }

        private Transform BuildBox(string name, Vector3 pos, Vector3 size, Color color, Transform root)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(root);
            go.transform.position = pos;
            go.transform.localScale = size;
            Paint(go, color);
            go.isStatic = true;
            return go.transform;
        }

        private void Paint(GameObject go, Color color)
        {
            var renderer = go.GetComponent<Renderer>();
            if (renderer == null) return;
            if (!_materialCache.TryGetValue(color, out var mat))
            {
                mat = new Material(_litShader) { name = $"Mat_{ColorUtility.ToHtmlStringRGB(color)}" };
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.15f);
                _materialCache[color] = mat;
            }
            renderer.sharedMaterial = mat;
        }
    }
}
