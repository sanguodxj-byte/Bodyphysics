using System;
using System.Collections.Generic;
using UnityEngine;

namespace RatkinMihoEarTailSway
{
    /// <summary>
    /// Per-texture opaque alpha contour bounds in texture UV space [0..1] x [0..1],
    /// quantized to integer thousandths so every SA0 breast texture gets its own
    /// independent root-anchored mesh topology with zero shared/generic parameters.
    /// </summary>
    public readonly record struct SaTextureContourBounds(
        int UMinMilli,
        int UMaxMilli,
        int VMinMilli,
        int VMaxMilli)
    {
        public bool IsValid => UMaxMilli > UMinMilli + 5 && VMaxMilli > VMinMilli + 5;
        public float UMin => UMinMilli * 0.001f;
        public float UMax => UMaxMilli * 0.001f;
        public float VMin => VMinMilli * 0.001f;
        public float VMax => VMaxMilli * 0.001f;
        public float UMid => 0.5f * (UMin + UMax);
        public float Width => Mathf.Max(0.02f, UMax - UMin);
        public float Height => Mathf.Max(0.02f, VMax - VMin);
    }

    /// <summary>
    /// Extracts and permanently caches per-texture alpha contour bounds for each unique SA0
    /// breast Texture2D (race x bodyType x cup x facing). Runs once per unique texture on GPU/CPU
    /// (~0.1 ms via 64x64 RenderTexture blit for non-readable DDS/BC7 textures) with zero per-frame cost.
    /// </summary>
    internal static class SaTextureBoundsCatalog
    {
        private const int SampleRes = 64;
        private const byte AlphaThreshold = 20;

        private static readonly Dictionary<int, SaTextureContourBounds> Cache = new(256);
        private static Texture2D scratchReadTex;
        private static int[] uHist = new int[SampleRes];
        private static int[] vHist = new int[SampleRes];

        public static bool TryGetOrExtract(Texture tex, out SaTextureContourBounds bounds)
        {
            if (tex == null)
            {
                bounds = default;
                return false;
            }

            int id = tex.GetInstanceID();
            if (Cache.TryGetValue(id, out bounds))
            {
                return bounds.IsValid;
            }

            bounds = ExtractBounds(tex);
            if (Cache.Count >= 4096)
            {
                Cache.Clear();
            }
            Cache[id] = bounds;
            return bounds.IsValid;
        }

        public static void ClearRuntimeCache()
        {
            Cache.Clear();
        }

        private static SaTextureContourBounds ExtractBounds(Texture tex)
        {
            if (tex is Texture2D tex2d && tex2d.isReadable)
            {
                try
                {
                    Color32[] pixels = tex2d.GetPixels32();
                    return ComputeBoundsFromPixels(pixels, tex2d.width, tex2d.height);
                }
                catch
                {
                    // Fall through to GPU blit path
                }
            }

            return ExtractBoundsViaGpuBlit(tex);
        }

        private static SaTextureContourBounds ExtractBoundsViaGpuBlit(Texture tex)
        {
            RenderTexture prevActive = RenderTexture.active;
            RenderTexture rt = null;
            try
            {
                rt = RenderTexture.GetTemporary(
                    SampleRes,
                    SampleRes,
                    0,
                    RenderTextureFormat.ARGB32,
                    RenderTextureReadWrite.Linear);
                rt.filterMode = FilterMode.Bilinear;

                Graphics.Blit(tex, rt);
                RenderTexture.active = rt;

                if (scratchReadTex == null)
                {
                    scratchReadTex = new Texture2D(SampleRes, SampleRes, TextureFormat.RGBA32, mipChain: false, linear: true);
                }

                scratchReadTex.ReadPixels(new Rect(0, 0, SampleRes, SampleRes), 0, 0, recalculateMipMaps: false);
                Color32[] pixels = scratchReadTex.GetPixels32();
                return ComputeBoundsFromPixels(pixels, SampleRes, SampleRes);
            }
            catch
            {
                return default;
            }
            finally
            {
                RenderTexture.active = prevActive;
                if (rt != null)
                {
                    RenderTexture.ReleaseTemporary(rt);
                }
            }
        }

        private static SaTextureContourBounds ComputeBoundsFromPixels(Color32[] pixels, int w, int h)
        {
            if (pixels == null || w <= 0 || h <= 0 || pixels.Length < w * h)
            {
                return default;
            }

            Array.Clear(uHist, 0, SampleRes);
            Array.Clear(vHist, 0, SampleRes);

            int totalOpaque = 0;
            for (int y = 0; y < h; y++)
            {
                int rowOff = y * w;
                int vBin = Mathf.Clamp((int)((y + 0.5f) * SampleRes / h), 0, SampleRes - 1);
                for (int x = 0; x < w; x++)
                {
                    if (pixels[rowOff + x].a > AlphaThreshold)
                    {
                        int uBin = Mathf.Clamp((int)((x + 0.5f) * SampleRes / w), 0, SampleRes - 1);
                        uHist[uBin]++;
                        vHist[vBin]++;
                        totalOpaque++;
                    }
                }
            }

            if (totalOpaque < 4)
            {
                return default;
            }

            // 1st / 99th percentile bounds reject stray 1px alpha dust while hugging the true breast contour
            int lowCut = Mathf.Max(1, totalOpaque / 100);
            int highCut = Mathf.Max(lowCut, totalOpaque - lowCut);

            int uMinBin = FindPercentileBin(uHist, lowCut);
            int uMaxBin = FindPercentileBin(uHist, highCut);
            int vMinBin = FindPercentileBin(vHist, lowCut);
            int vMaxBin = FindPercentileBin(vHist, highCut);

            int uMinM = Mathf.Clamp(Mathf.RoundToInt((uMinBin / (float)SampleRes) * 1000f), 0, 995);
            int uMaxM = Mathf.Clamp(Mathf.RoundToInt(((uMaxBin + 1f) / SampleRes) * 1000f), uMinM + 10, 1000);
            int vMinM = Mathf.Clamp(Mathf.RoundToInt((vMinBin / (float)SampleRes) * 1000f), 0, 995);
            int vMaxM = Mathf.Clamp(Mathf.RoundToInt(((vMaxBin + 1f) / SampleRes) * 1000f), vMinM + 10, 1000);

            return new SaTextureContourBounds(uMinM, uMaxM, vMinM, vMaxM);
        }

        private static int FindPercentileBin(int[] hist, int targetCount)
        {
            int acc = 0;
            for (int i = 0; i < hist.Length; i++)
            {
                acc += hist[i];
                if (acc >= targetCount)
                {
                    return i;
                }
            }
            return hist.Length - 1;
        }
    }
}
