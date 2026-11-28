using UnityEngine;

// Shared by the projection's meshes and its CPU-drawn text. Cell centres are in
// bottom-left-origin viewport coordinates; velocity is measured in viewports/second.
internal sealed class UpperProjectionFlowField : System.IDisposable
{
    private const int Width = 32;
    private const int Height = 18;
    private const int Count = Width * Height;
    private const float StepTime = 1f / 30f;
    private const float Aspect = (float)Width / Height;
    private const float MaxVelocity = .14f;
    private static readonly int TextureId = Shader.PropertyToID("_ThoughtFlowField");
    private static readonly int ReadyId = Shader.PropertyToID("_ThoughtFlowReady");

    // xy = transport, z = wave height, w = deposited concentration.
    private Vector4[] cells = new Vector4[Count];
    private Vector4[] next = new Vector4[Count];
    private readonly float[] previousPressure = new float[Count];
    private readonly Vector4[] idleBasis = new Vector4[Count];
    private readonly Color32[] pixels = new Color32[Count];
    private Texture2D texture;
    private float accumulator;
    private float age;
    private Vector2 lastPointer;
    private Vector2 simulatedPointer;
    private Vector2 dwellAnchor;
    private Vector2 pointerVelocity;
    private float acceleration;
    private float dwellTime;
    private bool wasInside;

    internal void Update(Vector2 pointerUV, bool inside, float dt)
    {
        dt = Mathf.Clamp(dt, 0f, .1f);
        if (dt <= 0f) return;
        EnsureTexture();
        if (inside)
        {
            if (!wasInside)
            {
                lastPointer = simulatedPointer = dwellAnchor = pointerUV;
                pointerVelocity = Vector2.zero;
                acceleration = 0f;
                dwellTime = 0f;
            }
            Vector2 measured = Vector2.ClampMagnitude((pointerUV - lastPointer) / dt, 2.5f);
            Vector2 filtered = Vector2.Lerp(pointerVelocity, measured, 1f - Mathf.Exp(-14f * dt));
            float accelerationInput = Mathf.Min(1f, ((filtered - pointerVelocity) / dt).magnitude * .14f);
            acceleration = Mathf.Lerp(acceleration, accelerationInput, 1f - Mathf.Exp(-7f * dt));
            pointerVelocity = filtered;
            Vector2 drift = pointerUV - dwellAnchor;
            drift.x *= Aspect;
            if (drift.sqrMagnitude > .000784f || filtered.sqrMagnitude > .011f)
            {
                dwellAnchor = pointerUV;
                dwellTime = 0f;
            }
            else dwellTime += dt;
            lastPointer = pointerUV;
        }
        wasInside = inside;
        accumulator = Mathf.Min(accumulator + dt, StepTime * 3f);
        int steps = Mathf.FloorToInt(accumulator / StepTime);
        if (steps == 0) return;
        Vector2 start = simulatedPointer;
        for (int i = 0; i < steps; i++)
        {
            Vector2 end = inside ? Vector2.Lerp(start, pointerUV, (i + 1f) / steps) : simulatedPointer;
            Step(simulatedPointer, end, inside);
            simulatedPointer = end;
        }
        accumulator -= StepTime * steps;
        Upload();
    }

    // A thought settling or splitting launches an outward pressure wave.
    // A signed impulse supports both compression and release.
    internal void Pulse(Vector2 uv, float strength)
    {
        float amplitude = Mathf.Clamp(strength, -1f, 1f) * .16f;
        for (int y = 0; y < Height; y++)
        for (int x = 0; x < Width; x++)
        {
            int i = y * Width + x;
            Vector2 delta = CellUV(x, y) - uv;
            delta.x *= Aspect;
            float q = delta.sqrMagnitude / .0144f;
            if (q >= 1f) continue;
            float envelope = (1f - q) * (1f - q);
            cells[i].z = Mathf.Clamp(cells[i].z + amplitude * envelope, -.95f, .95f);
            cells[i].w = Mathf.Min(1f, cells[i].w + Mathf.Abs(amplitude) * envelope);
        }
    }

    internal Vector4 Sample(Vector2 uv) => SampleCells(uv.x * Width - .5f, uv.y * Height - .5f);

    internal void Bind(MaterialPropertyBlock block)
    {
        block.SetFloat(ReadyId, texture ? 1f : 0f);
        if (texture) block.SetTexture(TextureId, texture);
    }

    internal void Bind(Material material)
    {
        material.SetFloat(ReadyId, texture ? 1f : 0f);
        if (texture) material.SetTexture(TextureId, texture);
    }

    private void Step(Vector2 start, Vector2 end, bool inside)
    {
        age += StepTime;
        float sinA = Mathf.Sin(age * .19f), cosA = Mathf.Cos(age * .19f);
        float sinB = Mathf.Sin(age * .31f), cosB = Mathf.Cos(age * .31f);
        Vector2 segment = end - start;
        segment.x *= Aspect;
        float inverseLength = 1f / Mathf.Max(.000001f, segment.sqrMagnitude);
        Vector2 travel = new Vector2(pointerVelocity.x * Aspect, pointerVelocity.y);
        float speed = Mathf.Clamp01(travel.magnitude * 1.3f);
        Vector2 heading = travel / Mathf.Max(.035f, travel.magnitude);
        float dwell = inside ? Mathf.SmoothStep(0f, 1f, (dwellTime - .18f) / 1.8f) : 0f;
        float radius = .14f + .12f * speed + .08f * dwell;
        float inverseRadius = 1f / radius;

        for (int y = 0; y < Height; y++)
        for (int x = 0; x < Width; x++)
        {
            int i = y * Width + x;
            Vector4 old = cells[i];
            Vector4 advected = SampleCells(x - old.x * Width * StepTime, y - old.y * Height * StepTime);
            Vector4 left = cells[y * Width + Mathf.Max(0, x - 1)];
            Vector4 right = cells[y * Width + Mathf.Min(Width - 1, x + 1)];
            Vector4 down = cells[Mathf.Max(0, y - 1) * Width + x];
            Vector4 up = cells[Mathf.Min(Height - 1, y + 1) * Width + x];
            Vector4 average = (left + right + down + up) * .25f;
            Vector4 basis = idleBasis[i];
            float slow = basis.x * cosA + basis.y * sinA;
            float cross = basis.z * cosB + basis.w * sinB;
            Vector2 idle = new Vector2(.009f * slow + .004f * cross, -.011f * slow + .014f * cross);
            Vector2 velocity = new Vector2(
                .94f * advected.x + .045f * average.x + .015f * idle.x - .004f * (right.z - left.z) / Aspect,
                .94f * advected.y + .045f * average.y + .015f * idle.y - .004f * (up.z - down.z));
            // Damped wave on a square-cell stencil; travels past the footprint of the stroke.
            float pressure = old.z + .945f * (old.z - previousPressure[i])
                + 1.32f * (average.z - old.z) - .009f * old.z;
            float memory = advected.w * .961f + average.w * .024f;

            if (inside)
            {
                Vector2 delta = CellUV(x, y) - start;
                delta.x *= Aspect;
                delta -= segment * Mathf.Clamp01(Vector2.Dot(delta, segment) * inverseLength);
                float q2 = delta.sqrMagnitude * inverseRadius * inverseRadius;
                if (q2 < 1f)
                {
                    float weight = (1f - q2) * (1f - q2);
                    Vector2 radial = delta * inverseRadius;
                    Vector2 tangent = new Vector2(-radial.y, radial.x);
                    float side = heading.x * radial.y - heading.y * radial.x;
                    // Opposite banks of a fast stroke roll in opposite directions.
                    Vector2 impulse = heading * (.016f * speed)
                        + tangent * (side * (.037f * acceleration + .017f * speed) + .002f * dwell)
                        - radial * (.011f * dwell);
                    velocity += new Vector2(impulse.x / Aspect, impulse.y) * weight;
                    pressure += weight * (1f - 3.4f * q2) *
                        (.014f * acceleration + .005f * speed - .005f * dwell);
                    memory += (.022f * speed + .013f * acceleration + .018f * dwell) * weight;
                }
            }

            previousPressure[i] = old.z;
            velocity = Vector2.ClampMagnitude(velocity, MaxVelocity);
            next[i] = new Vector4(velocity.x, velocity.y, Mathf.Clamp(pressure, -.95f, .95f), Mathf.Clamp01(memory));
        }
        Vector4[] swap = cells;
        cells = next;
        next = swap;
    }

    private static Vector2 CellUV(int x, int y) => new Vector2((x + .5f) / Width, (y + .5f) / Height);

    private Vector4 SampleCells(float x, float y)
    {
        x = Mathf.Clamp(x, 0f, Width - 1);
        y = Mathf.Clamp(y, 0f, Height - 1);
        int left = (int)x, bottom = (int)y;
        int right = Mathf.Min(left + 1, Width - 1), top = Mathf.Min(bottom + 1, Height - 1);
        Vector4 a = Vector4.LerpUnclamped(cells[bottom * Width + left], cells[bottom * Width + right], x - left);
        Vector4 b = Vector4.LerpUnclamped(cells[top * Width + left], cells[top * Width + right], x - left);
        return Vector4.LerpUnclamped(a, b, y - bottom);
    }

    private void EnsureTexture()
    {
        if (texture) return;
        texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false, true)
        {
            name = "Upper projection gaze currents", hideFlags = HideFlags.HideAndDontSave,
            wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
        };
        for (int y = 0; y < Height; y++)
        for (int x = 0; x < Width; x++)
        {
            int i = y * Width + x;
            Vector2 point = CellUV(x, y);
            float a = point.x * 6.4f + point.y * 4.2f;
            float b = point.x * 9.1f - point.y * 5.8f + 1.7f;
            idleBasis[i] = new Vector4(Mathf.Sin(a), Mathf.Cos(a), Mathf.Sin(b), Mathf.Cos(b));
            cells[i].x = .009f * idleBasis[i].x + .004f * idleBasis[i].z;
            cells[i].y = -.011f * idleBasis[i].x + .014f * idleBasis[i].z;
        }
        Upload();
    }

    private void Upload()
    {
        for (int i = 0; i < Count; i++)
        {
            Vector4 c = cells[i];
            pixels[i] = new Color32(SignedByte(c.x / MaxVelocity), SignedByte(c.y / MaxVelocity),
                SignedByte(c.z), (byte)Mathf.RoundToInt(c.w * 255f));
        }
        texture.SetPixelData(pixels, 0);
        texture.Apply(false, false);
    }

    private static byte SignedByte(float x) => (byte)(128 + Mathf.RoundToInt(Mathf.Clamp(x, -1f, 1f) * 127f));

    public void Dispose()
    {
        if (texture)
        {
            if (Application.isPlaying) Object.Destroy(texture);
            else Object.DestroyImmediate(texture);
            texture = null;
        }
        System.Array.Clear(cells, 0, Count);
        System.Array.Clear(previousPressure, 0, Count);
        age = accumulator = dwellTime = 0f;
        wasInside = false;
    }
}
