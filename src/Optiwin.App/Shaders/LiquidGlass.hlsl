sampler2D input : register(s0);

float2 Size : register(c0);
float2 MousePos : register(c1);
float CornerRadius : register(c2);
float IsDarkMode : register(c3);
float HoverAmount : register(c4);

float sdRoundedBox(float2 p, float2 b, float r)
{
    float2 q = abs(p) - b + float2(r, r);
    return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - r;
}

float3 sampleBlurredOptical(float2 uv, float2 pxSize, float blurPx, float2 dispUv)
{
    float2 o = float2(blurPx, blurPx) / pxSize;

    float3 c0 = tex2D(input, uv).rgb;
    float3 c1 = tex2D(input, uv + float2(o.x, o.y)).rgb;
    float3 c2 = tex2D(input, uv + float2(-o.x, o.y)).rgb;
    float3 c3 = tex2D(input, uv + float2(o.x, -o.y)).rgb;
    float3 c4 = tex2D(input, uv + float2(-o.x, -o.y)).rgb;
    float3 baseCol = (c0 * 1.4 + c1 + c2 + c3 + c4) / 5.4;

    // Subtle chromatic dispersion on the curved liquid glass rim
    float r = tex2D(input, uv + dispUv).r;
    float b = tex2D(input, uv - dispUv).b;
    return float3(lerp(baseCol.r, r, 0.45), baseCol.g, lerp(baseCol.b, b, 0.45));
}

float4 main(float2 uv : TEXCOORD) : COLOR
{
    float2 safeSize = max(Size, float2(2.0, 2.0));
    float2 halfSize = safeSize * 0.5;
    float2 p = (uv - 0.5) * safeSize;
    float r = min(CornerRadius, min(halfSize.x, halfSize.y));

    float d = sdRoundedBox(p, halfSize, r);
    float alpha = saturate(0.5 - d);
    if (alpha <= 0.001)
    {
        return float4(0.0, 0.0, 0.0, 0.0);
    }

    // SDF surface normal pointing outward from center toward the glass rim
    float eps = 1.25;
    float dx = sdRoundedBox(p + float2(eps, 0.0), halfSize, r) - sdRoundedBox(p - float2(eps, 0.0), halfSize, r);
    float dy = sdRoundedBox(p + float2(0.0, eps), halfSize, r) - sdRoundedBox(p - float2(0.0, eps), halfSize, r);
    float2 n = normalize(float2(dx, dy) + float2(1e-5, 1e-5));

    // Curved lens rim profile (strongest near perimeter, crystal clear in center)
    float bevel = min(15.0, min(halfSize.x, halfSize.y) * 0.42);
    float edgeT = saturate(1.0 + d / max(bevel, 1.0));
    float lensCurve = pow(edgeT, 2.2);

    // Optical refraction: bends background pixels inward around the curved glass lip
    float2 refractUv = uv - n * (lensCurve * 11.0 / safeSize);
    refractUv = clamp(refractUv, float2(0.002, 0.002), float2(0.998, 0.998));

    float blurPx = lerp(3.8, 1.6, lensCurve);
    float2 dispUv = n * (lensCurve * 1.5 / safeSize);
    float3 glassBg = sampleBlurredOptical(refractUv, safeSize, blurPx, dispUv);

    // Inner bezel depth shadow for physical glass thickness
    float innerShadow = smoothstep(-7.0, -1.2, d);

    float3 tintColor;
    float tintWeight;
    if (IsDarkMode > 0.5)
    {
        // iPhone Dark Mode: sleek smoked obsidian glass (never milky/bright)
        tintColor = float3(0.048, 0.054, 0.074);
        tintWeight = lerp(0.56, 0.66, innerShadow);
    }
    else
    {
        // iPhone Light Mode: crisp translucent crystal frost
        tintColor = float3(0.95, 0.96, 0.985);
        tintWeight = lerp(0.50, 0.58, innerShadow);
    }

    float3 col = lerp(glassBg, tintColor, tintWeight);

    // Directional Fresnel rim catch-light (razor-thin, subtle in dark mode)
    float rimMask = smoothstep(-2.0, -0.35, d) * smoothstep(0.5, -0.2, d);
    float2 lightDir = normalize(float2(-0.62, -0.78));
    float dirGlint = pow(abs(dot(n, lightDir)), 2.2);

    if (IsDarkMode > 0.5)
    {
        col += rimMask * lerp(0.055, 0.28, dirGlint);
        // Micro top-edge specular sheen
        col += 0.035 * smoothstep(0.24, 0.0, uv.y) * (1.0 - edgeT);
    }
    else
    {
        col += rimMask * lerp(0.12, 0.52, dirGlint);
        col -= smoothstep(-1.4, 0.0, d) * 0.05;
        col += 0.12 * smoothstep(0.26, 0.0, uv.y) * (1.0 - edgeT);
    }

    // Interactive cursor-tracking specular glint (surface + localized rim catch)
    float2 dMouse = (uv - MousePos) * float2(safeSize.x / max(safeSize.y, 1.0), 1.0);
    float mouseSpot = exp(-dot(dMouse, dMouse) * 10.0) * HoverAmount;
    float mouseStrength = (IsDarkMode > 0.5) ? 0.08 : 0.14;
    col += mouseSpot * (mouseStrength + rimMask * 0.18);

    col = saturate(col);
    return float4(col * alpha, alpha);
}
