namespace Game.Render;

public enum BackendKind { D3D11, Vulkan }
public sealed class GraphicsDeviceFactory { public BackendKind DefaultBackend => BackendKind.D3D11; }
public sealed class SwapchainRenderer { public int DrawCalls { get; private set; } public void BeginFrame() => DrawCalls = 0; public void EndFrame() { } }
public sealed record Mesh(string Name, int VertexCount, int IndexCount);
public sealed record Material(float Metallic, float Roughness, float[] Albedo);
public sealed class TextureLoader { public byte[] CreateChecker(int w, int h) => Enumerable.Range(0, w * h * 4).Select(i => (byte)(i % 255)).ToArray(); }
public sealed class PipelineCache { private readonly Dictionary<string, string> _cache = new(); public string GetOrAdd(string key) => _cache.TryGetValue(key, out var v) ? v : _cache[key] = key; }
public sealed class ShadowPass { public int ShadowMapSize { get; } = 1024; }
public sealed class PostProcessPass { public float Exposure { get; set; } = 1f; public float BloomIntensity { get; set; } = .2f; }
