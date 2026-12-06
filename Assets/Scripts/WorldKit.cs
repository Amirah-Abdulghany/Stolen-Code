using UnityEngine;

public static class WorldKit
{
    public static Material Paint(Color color)
    {
        Shader shader = Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Legacy Shaders/Diffuse");

        Material material = new Material(shader);
        material.color = color;
        return material;
    }

    public static Material Glow(Color color, float brightness = 1.5f)
    {
        Material material = Paint(color * 0.4f);
        material.EnableKeyword("_EMISSION");
        material.SetColor("_EmissionColor", color * brightness);
        return material;
    }

    public static void SetGlow(Renderer renderer, Color color, float brightness = 1.5f)
    {
        renderer.sharedMaterial.color = color * 0.4f;
        renderer.sharedMaterial.SetColor("_EmissionColor", color * brightness);
    }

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

    public static GameObject Decoration(string name, Vector3 center, Vector3 size, Material material, Transform parent)
    {
        GameObject box = Box(name, center, size, material, parent);
        Object.Destroy(box.GetComponent<Collider>());
        return box;
    }

    public static void Room(Transform parent, float width, float depth, float height, Material floor, Material walls, Material ceiling)
    {
        float t = 0.2f;
        Box("Floor", new Vector3(0, -0.05f, 0), new Vector3(width, 0.1f, depth), floor, parent);
        Box("Ceiling", new Vector3(0, height + 0.05f, 0), new Vector3(width, 0.1f, depth), ceiling, parent);
        Box("Wall North", new Vector3(0, height / 2, depth / 2 + t / 2), new Vector3(width + 2 * t, height, t), walls, parent);
        Box("Wall South", new Vector3(0, height / 2, -depth / 2 - t / 2), new Vector3(width + 2 * t, height, t), walls, parent);
        Box("Wall East", new Vector3(width / 2 + t / 2, height / 2, 0), new Vector3(t, height, depth), walls, parent);
        Box("Wall West", new Vector3(-width / 2 - t / 2, height / 2, 0), new Vector3(t, height, depth), walls, parent);
    }

    public static GameObject Prop(GameObject prefab, Vector3 position, Vector3 faceDirection, Transform parent)
    {
        if (prefab == null) return null;

        // Office Pack Props Face +X
        float yaw = YawOf(faceDirection) - 90f;
        GameObject prop = Object.Instantiate(prefab, position, Quaternion.Euler(0, yaw, 0));
        prop.transform.SetParent(parent, true);
        return prop;
    }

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

    const float TextScale = 0.1f;

    public static TextMesh Label(string text, Vector3 position, Vector3 readerLooksToward, float letterHeight, Color color, Transform parent)
    {
        GameObject holder = new GameObject("Label");
        holder.transform.SetParent(parent, false);
        holder.transform.position = position;
        holder.transform.rotation = Quaternion.LookRotation(readerLooksToward);

        MeshRenderer letters = holder.AddComponent<MeshRenderer>();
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

    public static void SetMood(Color ambientLight, Color fogColor, float fogDensity)
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = ambientLight;
        RenderSettings.fog = fogDensity > 0;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = fogColor;
        RenderSettings.fogDensity = fogDensity;
    }

    public static GameObject SpawnPlayer(Vector3 feetPosition, Vector3 lookDirection, Color background)
    {
        GameObject player = new GameObject("Player");
        player.transform.position = feetPosition + Vector3.up * 1.05f;
        player.transform.rotation = Quaternion.Euler(0, YawOf(lookDirection), 0);

        GameObject eyes = new GameObject("Main Camera");
        eyes.tag = "MainCamera";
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

    public static float YawOf(Vector3 direction)
    {
        return Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
    }
}
