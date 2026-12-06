using UnityEngine;

// Small helpers for building a level out of code: boxes, rooms, lights, signs,
// office props and the player. Levels 2 and 3 use these to build themselves
// when you press Play, so their scenes stay almost empty.
//
// Directions use the usual Unity compass: +Z is "north" (Vector3.forward),
// +X is "east" (Vector3.right).
public static class WorldKit
{
    // ------------------------------------------------------------------
    // Materials
    // ------------------------------------------------------------------

    // A plain coloured surface.
    public static Material Paint(Color color)
    {
        Shader shader = Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Legacy Shaders/Diffuse");

        Material material = new Material(shader);
        material.color = color;
        return material;
    }

    // A surface that glows (screens, LEDs, signs).
    public static Material Glow(Color color, float brightness = 1.5f)
    {
        Material material = Paint(color * 0.4f);
        material.EnableKeyword("_EMISSION");
        material.SetColor("_EmissionColor", color * brightness);
        return material;
    }

    // Change the glow colour of something built with Glow().
    public static void SetGlow(Renderer renderer, Color color, float brightness = 1.5f)
    {
        renderer.sharedMaterial.color = color * 0.4f;
        renderer.sharedMaterial.SetColor("_EmissionColor", color * brightness);
    }

    // ------------------------------------------------------------------
    // Shapes
    // ------------------------------------------------------------------

    // A box with a collider, placed by its centre point and size in metres.
    public static GameObject Box(string name, Vector3 center, Vector3 size, Material material, Transform parent)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.localPosition = center;
        box.transform.localScale = size;
        box.GetComponent<Renderer>().sharedMaterial = material;
        return box;
    }

    // Same as Box but without a collider: for small details the player should never bump into
    // (LEDs, floor lines, screens).
    public static GameObject Decoration(string name, Vector3 center, Vector3 size, Material material, Transform parent)
    {
        GameObject box = Box(name, center, size, material, parent);
        Object.Destroy(box.GetComponent<Collider>());
        return box;
    }

    // Floor, ceiling and four walls around the origin. The floor's surface is at y = 0.
    public static void Room(Transform parent, float width, float depth, float height, Material floor, Material walls, Material ceiling)
    {
        float t = 0.2f; // wall thickness
        Box("Floor", new Vector3(0, -0.05f, 0), new Vector3(width, 0.1f, depth), floor, parent);
        Box("Ceiling", new Vector3(0, height + 0.05f, 0), new Vector3(width, 0.1f, depth), ceiling, parent);
        Box("Wall North", new Vector3(0, height / 2, depth / 2 + t / 2), new Vector3(width + 2 * t, height, t), walls, parent);
        Box("Wall South", new Vector3(0, height / 2, -depth / 2 - t / 2), new Vector3(width + 2 * t, height, t), walls, parent);
        Box("Wall East", new Vector3(width / 2 + t / 2, height / 2, 0), new Vector3(t, height, depth), walls, parent);
        Box("Wall West", new Vector3(-width / 2 - t / 2, height / 2, 0), new Vector3(t, height, depth), walls, parent);
    }

    // ------------------------------------------------------------------
    // Props, lights and signs
    // ------------------------------------------------------------------

    // Places an office-pack prefab standing on the floor and facing a direction.
    // Office pack props face +X when they aren't rotated (that's how Level 1 uses
    // desks and chairs), so we turn them 90 degrees less than the direction we want.
    // Returns null (and builds nothing) if the prefab slot was left empty.
    public static GameObject Prop(GameObject prefab, Vector3 position, Vector3 faceDirection, Transform parent)
    {
        if (prefab == null) return null;

        float yaw = YawOf(faceDirection) - 90f;
        GameObject prop = Object.Instantiate(prefab, position, Quaternion.Euler(0, yaw, 0));
        prop.transform.SetParent(parent, true);
        return prop;
    }

    // mainLight = true for the room's main lights: they are always drawn in full detail.
    // (Unity only draws a few lights per object in full detail; without this, the pulsing
    // alarm lights can push the room lights out and make them flicker.)
    public static Light PointLight(Vector3 position, Color color, float intensity, float range, Transform parent, bool mainLight = false)
    {
        GameObject lamp = new GameObject("Light");
        lamp.transform.SetParent(parent, false);
        lamp.transform.localPosition = position;

        Light light = lamp.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
        light.shadows = LightShadows.None;
        light.renderMode = mainLight ? LightRenderMode.ForcePixel : LightRenderMode.Auto;
        return light;
    }

    // If labels come out too big or too small, change this number.
    const float TextScale = 0.1f;

    // Floating 3D text. readerLooksToward = the direction the player looks while reading it
    // (a sign on the north wall is read looking north, so pass Vector3.forward).
    public static TextMesh Label(string text, Vector3 position, Vector3 readerLooksToward, float letterHeight, Color color, Transform parent)
    {
        GameObject holder = new GameObject("Label");
        holder.transform.SetParent(parent, false);
        holder.transform.position = position;
        holder.transform.rotation = Quaternion.LookRotation(readerLooksToward);

        MeshRenderer letters = holder.AddComponent<MeshRenderer>(); // TextMesh draws through this
        TextMesh label = holder.AddComponent<TextMesh>();
        Font font = BuiltInFont();
        if (font != null)
        {
            label.font = font;
            letters.sharedMaterial = font.material;
        }
        label.fontSize = 64;
        label.characterSize = letterHeight / (label.fontSize * TextScale);
        label.anchor = TextAnchor.MiddleCenter;
        label.alignment = TextAlignment.Center;
        label.color = color;
        label.text = text;
        return label;
    }

    static Font builtInFont;

    static Font BuiltInFont()
    {
        if (builtInFont == null)
        {
            try { builtInFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }
            catch (System.Exception) { Debug.LogWarning("Couldn't load the built-in font; 3D labels will be blank."); }
        }
        return builtInFont;
    }

    // ------------------------------------------------------------------
    // Atmosphere and the player
    // ------------------------------------------------------------------

    // Sets the general light level of the scene and (optionally) a little fog.
    public static void SetMood(Color ambientLight, Color fogColor, float fogDensity)
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = ambientLight;
        RenderSettings.fog = fogDensity > 0;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = fogColor;
        RenderSettings.fogDensity = fogDensity;
    }

    // Builds the same first-person player as Level 1: a capsule that walks with
    // PlayerController, a camera at eye height, and an Interactor for the E key.
    public static GameObject SpawnPlayer(Vector3 feetPosition, Vector3 lookDirection, Color background)
    {
        GameObject player = new GameObject("Player");
        // Position first, then the CharacterController (moving it afterwards can be ignored).
        player.transform.position = feetPosition + Vector3.up * 1.05f;
        player.transform.rotation = Quaternion.Euler(0, YawOf(lookDirection), 0);

        GameObject eyes = new GameObject("Main Camera");
        eyes.tag = "MainCamera"; // PlayerController finds the camera with Camera.main
        eyes.transform.SetParent(player.transform, false);
        eyes.transform.localPosition = new Vector3(0, 0.6f, 0);

        Camera camera = eyes.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = background;
        camera.nearClipPlane = 0.05f;
        eyes.AddComponent<AudioListener>();

        CharacterController body = player.AddComponent<CharacterController>();
        body.height = 2f;
        body.radius = 0.4f;

        player.AddComponent<PlayerController>();
        player.AddComponent<Interactor>();
        return player;
    }

    // The compass angle (in degrees) of a direction: north = 0, east = 90.
    public static float YawOf(Vector3 direction)
    {
        return Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
    }
}
