// Direct HLSL ps_3_0 port of ybouane/liquidglass (https://github.com/ybouane/liquidglass)
sampler2D input : register(s0);

float2 Size : register(c0);             // (width, height) in px
float4 GeometryParams : register(c1);   // (cornerRadius, zRadius, shadowPad, bevelMode)
float4 OpticsParams : register(c2);     // (refraction, chromAberration, blurAmount, fresnel)
float4 LightingParams : register(c3);   // (edgeHighlight, specular, brightness, tintStrength)
float4 ShadowColorParams : register(c4);// (shadowOpacity, shadowSpread, shadowOffsetY, saturation)
float4 StateParams : register(c5);      // (opacity, isDarkMode, hoverAmount, reserved)

float rrSDF(float2 p, float2 b, float r)
{
    float2 q = abs(p) - b + float2(r, r);
    return min(max(q.x, q.y), 0.0) + length(max(q, float2(0.0, 0.0))) - r;
}

float bevelHeight(float d, float zR)
{
    if (d <= 0.0) return 0.0;
    if (d >= zR) return zR;
    return sqrt(d * (2.0 * zR - d));
}

float3 sampleBlur8(float2 uv, float2 pxToUV, float blurRadiusPx, float2 caD)
{
    // 8-tap optical ring + center approximating ybouane/liquidglass multi-pass blur
    float2 r1 = float2(blurRadiusPx, blurRadiusPx) * pxToUV;
    float2 r2 = float2(blurRadiusPx * 1.414, 0.0) * pxToUV;
    float2 r3 = float2(0.0, blurRadiusPx * 1.414) * pxToUV;

    float3 sum = float3(
        tex2D(input, uv + caD).r,
        tex2D(input, uv).g,
        tex2D(input, uv - caD).b) * 0.22;

    sum += tex2D(input, uv + float2(r1.x, r1.y)).rgb * 0.0975;
    sum += tex2D(input, uv + float2(-r1.x, r1.y)).rgb * 0.0975;
    sum += tex2D(input, uv + float2(r1.x, -r1.y)).rgb * 0.0975;
    sum += tex2D(input, uv + float2(-r1.x, -r1.y)).rgb * 0.0975;
    sum += tex2D(input, uv + r2).rgb * 0.0975;
    sum += tex2D(input, uv - r2).rgb * 0.0975;
    sum += tex2D(input, uv + r3).rgb * 0.0975;
    sum += tex2D(input, uv - r3).rgb * 0.0975;
    return sum;
}

float4 main(float2 uv : TEXCOORD) : COLOR
{
    float cornerRadius = GeometryParams.x;
    float zR = max(GeometryParams.y, 1.0);
    float shadowPad = GeometryParams.z;
    float bevelMode = GeometryParams.w;

    float u_refract = OpticsParams.x;
    float u_chroma = OpticsParams.y;
    float u_blur = OpticsParams.z;
    float u_fresnel = OpticsParams.w;

    float u_edgeHL = LightingParams.x;
    float u_spec = LightingParams.y;
    float u_brightness = LightingParams.z;
    float u_tint = LightingParams.w;

    float u_shadowAlpha = ShadowColorParams.x;
    float u_shadowSpread = ShadowColorParams.y;
    float u_shadowOffY = ShadowColorParams.z;
    float u_sat = ShadowColorParams.w;

    float u_alpha = StateParams.x;
    float isDarkMode = StateParams.y;
    float hoverAmount = StateParams.z;

    float2 safeSize = max(Size, float2(2.0, 2.0));
    float2 totalSize = safeSize + float2(shadowPad * 2.0, shadowPad * 2.0);
    float2 pxToUV = 1.0 / totalSize;
    float2 localPx = (uv - 0.5) * totalSize;
    float2 half_ = safeSize * 0.5;
    float r = min(cornerRadius, min(half_.x, half_.y));

    float sdf = rrSDF(localPx, half_, r);

    // Shadow outside panel (with shadowOffY)
    if (sdf > 0.0)
    {
        float sdfShadow = rrSDF(localPx - float2(0.0, u_shadowOffY), half_, r);
        float d = max(sdfShadow - 1.0, 0.0);
        float spread = max(u_shadowSpread, 1.0);
        float falloff = 1.0 / (spread * spread);
        float outerShadow = exp(-d * d * falloff) * 0.65;
        float contactShadow = exp(-d * 0.08 / max(spread * 0.04, 0.01)) * 0.35;
        float shadow = saturate((outerShadow + contactShadow) * u_shadowAlpha);
        return float4(0.0, 0.0, 0.0, shadow);
    }

    // Anti-aliased panel mask
    float mask = 1.0 - smoothstep(-1.5, 0.5, sdf);
    float maxD = min(half_.x, half_.y);
    float inside = -sdf;
    float edge = smoothstep(maxD * 0.35, 0.0, inside);

    // Surface normal via ybouane/liquidglass bevel height field
    float e = 2.0;
    float dC = inside;
    float dR = -rrSDF(localPx + float2(e, 0.0), half_, r);
    float dL = -rrSDF(localPx - float2(e, 0.0), half_, r);
    float dD = -rrSDF(localPx + float2(0.0, e), half_, r);
    float dU = -rrSDF(localPx - float2(0.0, e), half_, r);
    float hC = bevelHeight(dC, zR);
    float hR = bevelHeight(dR, zR);
    float hL = bevelHeight(dL, zR);
    float hD = bevelHeight(dD, zR);
    float hU = bevelHeight(dU, zR);
    float2 hGrad = float2(hR - hL, hD - hU) / (2.0 * e);
    float3 N = normalize(float3(-hGrad.x, -hGrad.y, 1.0));

    float depth = smoothstep(0.0, zR, inside);

    // Dual-surface biconvex or dome refraction
    float ior = 1.5;
    float refrPow = 1.0 - 1.0 / ior;
    float thickness = hC * 2.0;
    float thickNorm = thickness / max(zR * 2.0, 1.0);
    float2 refrPx;
    if (bevelMode < 0.5)
    {
        float2 exitRefr = hGrad * refrPow;
        float2 entryRefr = hGrad * refrPow;
        float2 throughRefr = entryRefr * thickNorm * 0.5;
        refrPx = (exitRefr + entryRefr + throughRefr) * u_refract * 30.0;
        float2 centerDir = -localPx / max(half_, float2(1.0, 1.0));
        refrPx += centerDir * u_refract * 4.0 * depth;
    }
    else
    {
        refrPx = -localPx * u_refract * depth * 0.35;
    }
    float2 refr = refrPx * pxToUV;

    // Chromatic aberration
    float caS = u_chroma * 18.0 * (edge * 0.7 + 0.3) * 2.0;
    float2 caD = N.xy * caS * pxToUV;
    float2 baseUv = clamp(uv + refr, float2(0.001, 0.001), float2(0.999, 0.999));

    float3 sharp = float3(
        tex2D(input, baseUv + caD).r,
        tex2D(input, baseUv).g,
        tex2D(input, baseUv - caD).b);

    float3 col = sharp;
    if (u_blur > 0.005)
    {
        float3 blurCol = sampleBlur8(baseUv, pxToUV, u_blur * 13.5, caD);
        float edgeMix = saturate(u_blur * 1.45) * (1.0 - edge * 0.20);
        col = lerp(sharp, blurCol, edgeMix);
    }

    // Brightness
    col *= 1.0 + u_brightness;

    // Subtle smoked-frost body blend so text over dense cards stays clean without brightening
    float3 glassBody = (isDarkMode > 0.5) ? float3(0.05, 0.06, 0.085) : float3(0.95, 0.96, 0.98);
    col = lerp(col, glassBody, (isDarkMode > 0.5) ? 0.16 : 0.12);

    // Saturation
    float lum = dot(col, float3(0.299, 0.587, 0.114));
    col = lerp(float3(lum, lum, lum), col, 1.0 + u_sat);

    // Cool glass tint & subtle depth lift
    col = lerp(col, col * float3(0.92, 0.95, 1.05), u_tint);
    col *= 1.0 + 0.06 * depth;

    // Fresnel
    float fres = pow(1.0 - abs(N.z), 4.0) * u_fresnel;

    // Multi-light Blinn-Phong specular highlights (Y-inverted for DX coord space)
    float3 V = float3(0.0, 0.0, 1.0);
    float3 L1 = normalize(float3(0.4, -0.7, 1.0));
    float sp1 = pow(max(dot(N, normalize(L1 + V)), 0.0), 90.0);
    float3 L2 = normalize(float3(-0.3, 0.5, 1.0));
    float sp2 = pow(max(dot(N, normalize(L2 + V)), 0.0), 50.0) * 0.3;
    float3 L3 = normalize(float3(0.1, -0.3, 1.0));
    float spB = pow(max(dot(N, L3), 0.0), 6.0) * 0.1;
    float3 L4 = normalize(float3(0.0, -0.9, 0.4));
    float sp4 = pow(max(dot(N, normalize(L4 + V)), 0.0), 120.0) * 0.6;
    float totalSpec = (sp1 + sp2 + spB + sp4) * (u_spec + hoverAmount * 0.06);

    // Top-biased inner stroke highlight
    float borderWidth = 1.5;
    float innerStroke = smoothstep(-borderWidth - 1.0, -borderWidth, sdf)
                      * (1.0 - smoothstep(-1.0, 0.0, sdf));
    float topBias = 0.5 + 0.5 * (-localPx.y / max(half_.y, 1.0));
    innerStroke *= (0.4 + 0.6 * topBias);

    // Edge highlight & inner glow
    float rim = edge * u_edgeHL * 0.22;
    float innerGlow = smoothstep(5.0, 0.0, inside) * u_edgeHL * 0.15;

    // Environment-like reflection
    float envRefl = (-N.y * 0.5 + 0.5) * fres * 0.08;

    // Composite
    float3 fin = col;
    fin += totalSpec;
    fin += rim + innerGlow;
    fin += innerStroke * u_edgeHL * 0.55;
    fin += envRefl;
    float fresnelWhiteWeight = (isDarkMode > 0.5) ? 0.14 : 0.22;
    fin = lerp(fin, float3(1.0, 1.0, 1.0), fres * fresnelWhiteWeight);

    float outAlpha = mask * u_alpha;
    return float4(saturate(fin) * outAlpha, outAlpha);
}
