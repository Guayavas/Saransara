using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using HablaConmigo.Core;
using UnityEngine;

namespace HablaConmigo.Data
{
    public class MediaFileManager
    {
        public const int MaxImageDimension = 512;
        public const int RecordingSampleRate = 22050;
        public const int MaxRecordingSeconds = 10;
        public const string CustomMediaFolder = "custom_media";

        private readonly string _baseDataDirectory;

        public string CustomMediaRoot => Path.Combine(_baseDataDirectory, CustomMediaFolder);

        public MediaFileManager(string baseDataDirectory = null)
        {
            _baseDataDirectory = string.IsNullOrWhiteSpace(baseDataDirectory)
                ? Path.Combine(Application.persistentDataPath, "habla_conmigo_data")
                : baseDataDirectory;
        }

        public string GetProfileMediaDirectory(string profileId)
        {
            string safeId = LocalStorageService.SanitizeFileToken(profileId);
            return Path.Combine(CustomMediaRoot, safeId);
        }

        public string ResolveSafeMediaPath(string profileId, string fileName)
        {
            if (string.IsNullOrWhiteSpace(profileId) || string.IsNullOrWhiteSpace(fileName))
            {
                return null;
            }

            string trimmed = fileName.Trim();
            if (trimmed.Contains("..") || trimmed.Contains("/") || trimmed.Contains("\\")
                || trimmed.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                return null;
            }

            string profileDir = Path.GetFullPath(GetProfileMediaDirectory(profileId));
            string fullPath = Path.GetFullPath(Path.Combine(profileDir, trimmed));
            string dirPrefix = profileDir.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal)
                ? profileDir
                : profileDir + Path.DirectorySeparatorChar;

            return fullPath.StartsWith(dirPrefix, StringComparison.OrdinalIgnoreCase) ? fullPath : null;
        }

        public static string BuildImageFileName(string cardId) =>
            $"{LocalStorageService.SanitizeFileToken(cardId)}_img_{Guid.NewGuid().ToString("N").Substring(0, 6)}.png";

        public static string BuildAudioFileName(string cardId, string suffix) =>
            $"{LocalStorageService.SanitizeFileToken(cardId)}_{LocalStorageService.SanitizeFileToken(suffix)}_{Guid.NewGuid().ToString("N").Substring(0, 6)}.wav";

        #region Images

        public static Texture2D ResizeTextureIfNeeded(Texture2D source, int maxDimension = MaxImageDimension)
        {
            if (source == null) return null;
            int srcW = source.width;
            int srcH = source.height;
            if (srcW <= 0 || srcH <= 0) return null;

            int dstW = srcW;
            int dstH = srcH;
            if (srcW > maxDimension || srcH > maxDimension)
            {
                float scale = Mathf.Min((float)maxDimension / srcW, (float)maxDimension / srcH);
                dstW = Mathf.Max(1, Mathf.RoundToInt(srcW * scale));
                dstH = Mathf.Max(1, Mathf.RoundToInt(srcH * scale));
            }

            Color32[] srcPixels = source.GetPixels32();
            var result = new Texture2D(dstW, dstH, TextureFormat.RGBA32, false);

            if (dstW == srcW && dstH == srcH)
            {
                result.SetPixels32(srcPixels);
                result.Apply(false, false);
                return result;
            }

            var dstPixels = new Color32[dstW * dstH];
            for (int y = 0; y < dstH; y++)
            {
                float v = dstH > 1 ? (float)y / (dstH - 1) * (srcH - 1) : 0f;
                int y0 = Mathf.FloorToInt(v);
                int y1 = Mathf.Min(y0 + 1, srcH - 1);
                float ty = v - y0;

                for (int x = 0; x < dstW; x++)
                {
                    float u = dstW > 1 ? (float)x / (dstW - 1) * (srcW - 1) : 0f;
                    int x0 = Mathf.FloorToInt(u);
                    int x1 = Mathf.Min(x0 + 1, srcW - 1);
                    float tx = u - x0;

                    Color32 c00 = srcPixels[y0 * srcW + x0];
                    Color32 c10 = srcPixels[y0 * srcW + x1];
                    Color32 c01 = srcPixels[y1 * srcW + x0];
                    Color32 c11 = srcPixels[y1 * srcW + x1];

                    dstPixels[y * dstW + x] = new Color32(
                        BilerpByte(c00.r, c10.r, c01.r, c11.r, tx, ty),
                        BilerpByte(c00.g, c10.g, c01.g, c11.g, tx, ty),
                        BilerpByte(c00.b, c10.b, c01.b, c11.b, tx, ty),
                        BilerpByte(c00.a, c10.a, c01.a, c11.a, tx, ty));
                }
            }

            result.SetPixels32(dstPixels);
            result.Apply(false, false);
            return result;
        }

        private static byte BilerpByte(byte c00, byte c10, byte c01, byte c11, float tx, float ty)
        {
            float top = Mathf.Lerp(c00, c10, tx);
            float bottom = Mathf.Lerp(c01, c11, tx);
            return (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(top, bottom, ty)), 0, 255);
        }

        public bool SaveImageFromFile(string profileId, string fileName, string sourceFilePath, out string error)
        {
            error = null;
            if (string.IsNullOrWhiteSpace(sourceFilePath) || !File.Exists(sourceFilePath))
            {
                error = "No se encontró el archivo de imagen seleccionado.";
                return false;
            }

            try
            {
                byte[] rawBytes = File.ReadAllBytes(sourceFilePath);
                return SaveImageFromBytes(profileId, fileName, rawBytes, out error);
            }
            catch (Exception ex)
            {
                error = $"No se pudo leer la imagen: {ex.Message}";
                return false;
            }
        }

        public bool SaveImageFromBytes(string profileId, string fileName, byte[] rawBytes, out string error)
        {
            error = null;
            if (rawBytes == null || rawBytes.Length == 0)
            {
                error = "La imagen está vacía.";
                return false;
            }

            Texture2D normalized = null;
            try
            {
                normalized = DecodeAndNormalizeImageBytes(rawBytes, MaxImageDimension);
                if (normalized == null)
                {
                    error = "Formato de imagen no válido. Usa PNG o JPG.";
                    return false;
                }

                return SaveImageFromTexture(profileId, fileName, normalized, out error);
            }
            finally
            {
                DestroyUnityObject(normalized);
            }
        }

        public static int ReadJpegExifOrientation(byte[] bytes)
        {
            if (bytes == null || bytes.Length < 4 || bytes[0] != 0xFF || bytes[1] != 0xD8)
            {
                return 1;
            }

            int pos = 2;
            while (pos + 4 <= bytes.Length)
            {
                if (bytes[pos] != 0xFF) break;
                byte marker = bytes[pos + 1];
                pos += 2;

                if (marker == 0xD9 || marker == 0xDA) break; // EOI / SOS
                if (marker == 0x01 || (marker >= 0xD0 && marker <= 0xD7)) continue; // Standalone markers

                int segLen = (bytes[pos] << 8) | bytes[pos + 1];
                if (segLen < 2 || pos + segLen > bytes.Length) break;

                if (marker == 0xE1 && segLen >= 16)
                {
                    int exifStart = pos + 2;
                    bool hasExifHeader =
                        bytes[exifStart] == 'E' &&
                        bytes[exifStart + 1] == 'x' &&
                        bytes[exifStart + 2] == 'i' &&
                        bytes[exifStart + 3] == 'f' &&
                        bytes[exifStart + 4] == 0 &&
                        bytes[exifStart + 5] == 0;

                    if (hasExifHeader)
                    {
                        int tiffStart = exifStart + 6;
                        int tiffEnd = pos + segLen;
                        if (tiffStart + 8 > tiffEnd) return 1;

                        bool littleEndian = bytes[tiffStart] == 'I' && bytes[tiffStart + 1] == 'I';
                        bool bigEndian = bytes[tiffStart] == 'M' && bytes[tiffStart + 1] == 'M';
                        if (!littleEndian && !bigEndian) return 1;

                        int ifdOffset = ReadInt32(bytes, tiffStart + 4, littleEndian);
                        int ifdPos = tiffStart + ifdOffset;
                        if (ifdPos < tiffStart || ifdPos + 2 > tiffEnd) return 1;

                        int entryCount = ReadUInt16(bytes, ifdPos, littleEndian);
                        int entryPos = ifdPos + 2;
                        for (int i = 0; i < entryCount; i++, entryPos += 12)
                        {
                            if (entryPos + 12 > tiffEnd) break;
                            int tag = ReadUInt16(bytes, entryPos, littleEndian);
                            if (tag == 0x0112)
                            {
                                int orientation = ReadUInt16(bytes, entryPos + 8, littleEndian);
                                return (orientation >= 1 && orientation <= 8) ? orientation : 1;
                            }
                        }
                        return 1;
                    }
                }

                pos += segLen;
            }

            return 1;
        }

        private static int ReadUInt16(byte[] data, int offset, bool littleEndian)
        {
            return littleEndian
                ? (data[offset] | (data[offset + 1] << 8))
                : ((data[offset] << 8) | data[offset + 1]);
        }

        private static int ReadInt32(byte[] data, int offset, bool littleEndian)
        {
            if (littleEndian)
            {
                return data[offset]
                    | (data[offset + 1] << 8)
                    | (data[offset + 2] << 16)
                    | (data[offset + 3] << 24);
            }
            return (data[offset] << 24)
                | (data[offset + 1] << 16)
                | (data[offset + 2] << 8)
                | data[offset + 3];
        }

        public static Color32[] TransformPixels(
            Color32[] src,
            int w,
            int h,
            int rotationClockwiseDeg,
            bool flipVertical,
            bool flipHorizontal,
            out int dstW,
            out int dstH)
        {
            int angle = ((rotationClockwiseDeg % 360) + 360) % 360;
            bool swap = angle == 90 || angle == 270;
            dstW = swap ? h : w;
            dstH = swap ? w : h;

            var dst = new Color32[dstW * dstH];
            for (int y = 0; y < h; y++)
            {
                int sy = flipVertical ? (h - 1 - y) : y;
                for (int x = 0; x < w; x++)
                {
                    int sx = flipHorizontal ? (w - 1 - x) : x;
                    int dx;
                    int dy;
                    switch (angle)
                    {
                        case 90:
                            dx = y;
                            dy = w - 1 - x;
                            break;
                        case 180:
                            dx = w - 1 - x;
                            dy = h - 1 - y;
                            break;
                        case 270:
                            dx = h - 1 - y;
                            dy = x;
                            break;
                        default:
                            dx = x;
                            dy = y;
                            break;
                    }
                    dst[dy * dstW + dx] = src[sy * w + sx];
                }
            }
            return dst;
        }

        public static Texture2D ApplyExifOrientation(Texture2D source, int exifOrientation)
        {
            if (source == null || exifOrientation <= 1 || exifOrientation > 8) return source;

            int rotCw = 0;
            bool flipH = false;
            bool flipV = false;
            switch (exifOrientation)
            {
                case 2:
                    flipH = true;
                    break;
                case 3:
                    rotCw = 180;
                    break;
                case 4:
                    flipV = true;
                    break;
                case 5:
                    rotCw = 90;
                    flipV = true;
                    break;
                case 6:
                    rotCw = 90;
                    break;
                case 7:
                    rotCw = 270;
                    flipV = true;
                    break;
                case 8:
                    rotCw = 270;
                    break;
            }

            Color32[] pixels = TransformPixels(
                source.GetPixels32(),
                source.width,
                source.height,
                rotCw,
                flipV,
                flipH,
                out int dstW,
                out int dstH);

            var oriented = new Texture2D(dstW, dstH, TextureFormat.RGBA32, false);
            oriented.SetPixels32(pixels);
            oriented.Apply(false, false);
            return oriented;
        }

        public static Texture2D DecodeAndNormalizeImageBytes(byte[] rawBytes, int maxDimension = MaxImageDimension)
        {
            if (rawBytes == null || rawBytes.Length == 0) return null;

            int exifOrientation = ReadJpegExifOrientation(rawBytes);
            var decoded = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!ImageConversion.LoadImage(decoded, rawBytes, false))
            {
                DestroyUnityObject(decoded);
                return null;
            }

            Texture2D oriented = ApplyExifOrientation(decoded, exifOrientation);
            if (oriented != decoded)
            {
                DestroyUnityObject(decoded);
            }

            if (oriented.width <= maxDimension && oriented.height <= maxDimension)
            {
                return oriented;
            }

            Texture2D resized = ResizeTextureIfNeeded(oriented, maxDimension);
            DestroyUnityObject(oriented);
            return resized;
        }

        public bool SaveImageFromTexture(string profileId, string fileName, Texture2D source, out string error)
        {
            error = null;
            string targetPath = ResolveSafeMediaPath(profileId, fileName);
            if (targetPath == null)
            {
                error = "Ruta de archivo local no válida.";
                return false;
            }
            if (source == null)
            {
                error = "No hay imagen para guardar.";
                return false;
            }

            Texture2D resized = null;
            try
            {
                resized = ResizeTextureIfNeeded(source, MaxImageDimension);
                byte[] pngBytes = ImageConversion.EncodeToPNG(resized);
                WriteBytesAtomic(targetPath, pngBytes);
                return true;
            }
            catch (Exception ex)
            {
                error = $"Error al guardar imagen local: {ex.Message}";
                return false;
            }
            finally
            {
                DestroyUnityObject(resized);
            }
        }

        public Sprite LoadSprite(string profileId, string fileName)
        {
            string path = ResolveSafeMediaPath(profileId, fileName);
            if (path == null || !File.Exists(path)) return null;

            try
            {
                byte[] bytes = File.ReadAllBytes(path);
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!ImageConversion.LoadImage(tex, bytes, false))
                {
                    DestroyUnityObject(tex);
                    return null;
                }

                tex.wrapMode = TextureWrapMode.Clamp;
                tex.name = Path.GetFileNameWithoutExtension(fileName);
                return Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[MediaFileManager] Error cargando imagen '{fileName}': {ex.Message}");
                return null;
            }
        }

        public static Texture2D GenerateTestPhotoTexture(string seedLabel, Color accentColor)
        {
            const int size = MaxImageDimension;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];

            int hash = string.IsNullOrEmpty(seedLabel) ? 17 : seedLabel.GetHashCode();
            Color bg = Color.Lerp(new Color(0.969f, 0.957f, 0.925f, 1f), accentColor, 0.22f);
            Color shirt = Color.Lerp(accentColor, new Color(0.290f, 0.565f, 0.886f, 1f), (Mathf.Abs(hash) % 3) * 0.25f);
            Color skin = new Color(0.945f, 0.808f, 0.678f, 1f);
            Color hair = (Mathf.Abs(hash) % 2 == 0)
                ? new Color(0.29f, 0.21f, 0.16f, 1f)
                : new Color(0.56f, 0.36f, 0.20f, 1f);
            Color dark = new Color(0.173f, 0.227f, 0.278f, 1f);

            Vector2 headCenter = new Vector2(0.5f, 0.58f);
            Vector2 bodyCenter = new Vector2(0.5f, 0.14f);
            Vector2 hairCenter = new Vector2(0.5f, 0.65f);
            Vector2 leftEye = new Vector2(0.42f, 0.59f);
            Vector2 rightEye = new Vector2(0.58f, 0.59f);
            Vector2 smileCenter = new Vector2(0.5f, 0.525f);

            for (int y = 0; y < size; y++)
            {
                float ny = (float)y / (size - 1);
                for (int x = 0; x < size; x++)
                {
                    float nx = (float)x / (size - 1);
                    Vector2 p = new Vector2(nx, ny);
                    Color c = bg;

                    // Soft circular frame halo
                    float frameDist = Vector2.Distance(p, new Vector2(0.5f, 0.5f));
                    if (frameDist < 0.44f && frameDist > 0.415f)
                    {
                        c = accentColor;
                    }

                    // Shoulders
                    Vector2 bScaled = new Vector2((nx - bodyCenter.x) / 0.29f, (ny - bodyCenter.y) / 0.26f);
                    if (bScaled.sqrMagnitude <= 1f && ny <= 0.42f)
                    {
                        c = shirt;
                    }

                    // Hair behind/top of head
                    Vector2 hScaled = new Vector2((nx - hairCenter.x) / 0.19f, (ny - hairCenter.y) / 0.16f);
                    if (hScaled.sqrMagnitude <= 1f)
                    {
                        c = hair;
                    }

                    // Face circle
                    if (Vector2.Distance(p, headCenter) <= 0.16f)
                    {
                        c = skin;
                    }

                    // Rosy cheeks
                    if (Vector2.Distance(p, new Vector2(0.39f, 0.53f)) <= 0.025f || Vector2.Distance(p, new Vector2(0.61f, 0.53f)) <= 0.025f)
                    {
                        c = Color.Lerp(skin, new Color(0.949f, 0.549f, 0.490f, 1f), 0.45f);
                    }

                    // Eyes
                    if (Vector2.Distance(p, leftEye) <= 0.018f || Vector2.Distance(p, rightEye) <= 0.018f)
                    {
                        c = dark;
                    }

                    // Gentle smile arc
                    float sd = Vector2.Distance(p, smileCenter);
                    if (ny < smileCenter.y - 0.01f && sd >= 0.048f && sd <= 0.064f && Mathf.Abs(nx - 0.5f) < 0.058f)
                    {
                        c = dark;
                    }

                    pixels[y * size + x] = c;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return tex;
        }

        public static Texture2D CaptureWebCamTexture(WebCamTexture cam, int maxDimension = MaxImageDimension)
        {
            if (cam == null || cam.width <= 16 || cam.height <= 16) return null;

            Color32[] dst = TransformPixels(
                cam.GetPixels32(),
                cam.width,
                cam.height,
                cam.videoRotationAngle,
                cam.videoVerticallyMirrored,
                false,
                out int dstW,
                out int dstH);

            var rawTex = new Texture2D(dstW, dstH, TextureFormat.RGBA32, false);
            rawTex.SetPixels32(dst);
            rawTex.Apply(false, false);
            if (dstW <= maxDimension && dstH <= maxDimension)
            {
                return rawTex;
            }

            Texture2D resized = ResizeTextureIfNeeded(rawTex, maxDimension);
            DestroyUnityObject(rawTex);
            return resized;
        }

        #endregion

        #region Microphone & WAV Audio

        public static bool StartMicrophoneRecording(out string deviceName, out AudioClip recordingClip, out string error)
        {
            deviceName = null;
            recordingClip = null;
            error = null;

            string[] devices = Microphone.devices;
            if (devices == null || devices.Length == 0)
            {
                error = "No se encontró un micrófono conectado en este dispositivo.";
                return false;
            }

            deviceName = devices[0];
            try
            {
                recordingClip = Microphone.Start(deviceName, false, MaxRecordingSeconds, RecordingSampleRate);
                if (recordingClip == null)
                {
                    error = "No se pudo iniciar la grabación de micrófono.";
                    return false;
                }
                return true;
            }
            catch (Exception ex)
            {
                error = $"Error iniciando micrófono: {ex.Message}";
                return false;
            }
        }

        public bool StopAndSaveRecording(
            string deviceName,
            AudioClip recordingClip,
            float elapsedSeconds,
            string profileId,
            string fileName,
            out AudioClip savedClip,
            out string error)
        {
            savedClip = null;
            error = null;

            if (recordingClip == null)
            {
                if (!string.IsNullOrEmpty(deviceName) && Microphone.IsRecording(deviceName))
                {
                    Microphone.End(deviceName);
                }
                error = "No hay una grabación activa.";
                return false;
            }

            // Read position BEFORE calling Microphone.End (Unity resets it on End).
            int pos = Microphone.GetPosition(deviceName);
            bool stillRecording = Microphone.IsRecording(deviceName);
            if (stillRecording)
            {
                Microphone.End(deviceName);
            }

            int totalFrames = recordingClip.samples;
            int capturedFrames;
            if (pos > 0)
            {
                capturedFrames = Mathf.Min(pos, totalFrames);
            }
            else if (elapsedSeconds >= MaxRecordingSeconds - 0.15f)
            {
                capturedFrames = totalFrames;
            }
            else
            {
                capturedFrames = Mathf.Clamp(Mathf.RoundToInt(elapsedSeconds * recordingClip.frequency), 0, totalFrames);
            }

            if (capturedFrames < 256)
            {
                error = "La grabación fue muy corta. Mantén unos segundos e intenta de nuevo.";
                return false;
            }

            int channels = Mathf.Max(1, recordingClip.channels);
            var rawInterleaved = new float[capturedFrames * channels];
            recordingClip.GetData(rawInterleaved, 0);

            int maxTargetSamples = MaxRecordingSeconds * RecordingSampleRate;
            float[] mono = DownmixAndResampleToMono(rawInterleaved, channels, recordingClip.frequency, RecordingSampleRate, maxTargetSamples);
            if (mono.Length == 0)
            {
                error = "No se capturó audio válido.";
                return false;
            }

            if (!SaveMonoSamplesAsWav(mono, RecordingSampleRate, profileId, fileName, out error))
            {
                return false;
            }

            savedClip = AudioClip.Create(Path.GetFileNameWithoutExtension(fileName), mono.Length, 1, RecordingSampleRate, false);
            savedClip.SetData(mono, 0);
            return true;
        }

        public bool SaveAudioClipAsWav(AudioClip clip, string profileId, string fileName, out string error)
        {
            error = null;
            if (clip == null || clip.samples <= 0)
            {
                error = "El clip de audio está vacío.";
                return false;
            }

            int channels = Mathf.Max(1, clip.channels);
            var interleaved = new float[clip.samples * channels];
            clip.GetData(interleaved, 0);
            float[] mono = DownmixAndResampleToMono(interleaved, channels, clip.frequency, RecordingSampleRate, MaxRecordingSeconds * RecordingSampleRate);
            return SaveMonoSamplesAsWav(mono, RecordingSampleRate, profileId, fileName, out error);
        }

        public bool SaveMonoSamplesAsWav(float[] monoSamples, int sampleRate, string profileId, string fileName, out string error)
        {
            error = null;
            string targetPath = ResolveSafeMediaPath(profileId, fileName);
            if (targetPath == null)
            {
                error = "Ruta de archivo de audio no válida.";
                return false;
            }

            try
            {
                byte[] wavBytes = EncodeWavMono16Bit(monoSamples, sampleRate);
                WriteBytesAtomic(targetPath, wavBytes);
                return true;
            }
            catch (Exception ex)
            {
                error = $"Error al guardar audio local: {ex.Message}";
                return false;
            }
        }

        public AudioClip LoadAudioClip(string profileId, string fileName)
        {
            string path = ResolveSafeMediaPath(profileId, fileName);
            if (path == null || !File.Exists(path)) return null;

            try
            {
                byte[] wavBytes = File.ReadAllBytes(path);
                return DecodeWavToAudioClip(wavBytes, Path.GetFileNameWithoutExtension(fileName));
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[MediaFileManager] Error cargando audio '{fileName}': {ex.Message}");
                return null;
            }
        }

        public bool GenerateTestVoiceWav(string profileId, string fileName, float baseFreq, out AudioClip clip, out string error)
        {
            clip = null;
            const float duration = 0.9f;
            int sampleCount = Mathf.RoundToInt(RecordingSampleRate * duration);
            var samples = new float[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / RecordingSampleRate;
                float p = (float)i / sampleCount;
                float env = Mathf.Clamp01(p / 0.08f) * Mathf.Clamp01((1f - p) / 0.35f);
                float freq = p < 0.5f ? baseFreq : baseFreq * 1.25f;
                samples[i] = Mathf.Clamp(Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.45f, -0.95f, 0.95f);
            }

            if (!SaveMonoSamplesAsWav(samples, RecordingSampleRate, profileId, fileName, out error))
            {
                return false;
            }

            clip = AudioClip.Create(Path.GetFileNameWithoutExtension(fileName), samples.Length, 1, RecordingSampleRate, false);
            clip.SetData(samples, 0);
            return true;
        }

        public static float[] DownmixAndResampleToMono(
            float[] interleaved,
            int sourceChannels,
            int sourceSampleRate,
            int targetSampleRate,
            int maxSamples)
        {
            if (interleaved == null || interleaved.Length == 0 || sourceChannels <= 0 || sourceSampleRate <= 0 || targetSampleRate <= 0)
            {
                return Array.Empty<float>();
            }

            int sourceFrames = interleaved.Length / sourceChannels;
            if (sourceFrames <= 0) return Array.Empty<float>();

            var sourceMono = new float[sourceFrames];
            float invChannels = 1f / sourceChannels;
            for (int f = 0; f < sourceFrames; f++)
            {
                float sum = 0f;
                int baseIdx = f * sourceChannels;
                for (int c = 0; c < sourceChannels; c++)
                {
                    sum += interleaved[baseIdx + c];
                }
                sourceMono[f] = Mathf.Clamp(sum * invChannels, -1f, 1f);
            }

            int targetFrames = sourceSampleRate == targetSampleRate
                ? sourceFrames
                : Mathf.Max(1, (int)Math.Round((long)sourceFrames * (double)targetSampleRate / sourceSampleRate));

            if (maxSamples > 0 && targetFrames > maxSamples)
            {
                targetFrames = maxSamples;
            }

            if (sourceSampleRate == targetSampleRate && targetFrames == sourceFrames)
            {
                return sourceMono;
            }

            var resampled = new float[targetFrames];
            double ratio = (double)sourceSampleRate / targetSampleRate;
            for (int i = 0; i < targetFrames; i++)
            {
                double srcPos = i * ratio;
                int i0 = Mathf.Clamp((int)Math.Floor(srcPos), 0, sourceFrames - 1);
                int i1 = Mathf.Min(i0 + 1, sourceFrames - 1);
                float t = (float)(srcPos - i0);
                resampled[i] = Mathf.Lerp(sourceMono[i0], sourceMono[i1], t);
            }
            return resampled;
        }

        public static byte[] EncodeWavMono16Bit(float[] monoSamples, int sampleRate)
        {
            if (monoSamples == null) monoSamples = Array.Empty<float>();
            if (sampleRate <= 0) sampleRate = RecordingSampleRate;

            int dataByteCount = monoSamples.Length * 2;
            using var ms = new MemoryStream(44 + dataByteCount);
            using var bw = new BinaryWriter(ms, Encoding.ASCII);

            bw.Write(Encoding.ASCII.GetBytes("RIFF"));
            bw.Write(36 + dataByteCount);
            bw.Write(Encoding.ASCII.GetBytes("WAVE"));
            bw.Write(Encoding.ASCII.GetBytes("fmt "));
            bw.Write(16); // PCM chunk size
            bw.Write((short)1); // Audio format: PCM
            bw.Write((short)1); // Channels: mono
            bw.Write(sampleRate);
            bw.Write(sampleRate * 2); // Byte rate
            bw.Write((short)2); // Block align
            bw.Write((short)16); // Bits per sample
            bw.Write(Encoding.ASCII.GetBytes("data"));
            bw.Write(dataByteCount);

            for (int i = 0; i < monoSamples.Length; i++)
            {
                short pcm = (short)Mathf.RoundToInt(Mathf.Clamp(monoSamples[i], -1f, 1f) * 32767f);
                bw.Write(pcm);
            }

            return ms.ToArray();
        }

        public static AudioClip DecodeWavToAudioClip(byte[] wavBytes, string clipName)
        {
            if (wavBytes == null || wavBytes.Length < 44) return null;
            if (Encoding.ASCII.GetString(wavBytes, 0, 4) != "RIFF" || Encoding.ASCII.GetString(wavBytes, 8, 4) != "WAVE")
            {
                return null;
            }

            int pos = 12;
            short channels = 0;
            int sampleRate = 0;
            short bitsPerSample = 0;
            int dataOffset = -1;
            int dataSize = 0;

            while (pos + 8 <= wavBytes.Length)
            {
                string chunkId = Encoding.ASCII.GetString(wavBytes, pos, 4);
                int chunkSize = BitConverter.ToInt32(wavBytes, pos + 4);
                int payloadOffset = pos + 8;

                if (chunkSize < 0 || payloadOffset + chunkSize > wavBytes.Length)
                {
                    break;
                }

                if (chunkId == "fmt " && chunkSize >= 16)
                {
                    channels = BitConverter.ToInt16(wavBytes, payloadOffset + 2);
                    sampleRate = BitConverter.ToInt32(wavBytes, payloadOffset + 4);
                    bitsPerSample = BitConverter.ToInt16(wavBytes, payloadOffset + 14);
                }
                else if (chunkId == "data")
                {
                    dataOffset = payloadOffset;
                    dataSize = chunkSize;
                    break;
                }

                pos = payloadOffset + chunkSize + (chunkSize & 1);
            }

            if (channels <= 0 || sampleRate <= 0 || bitsPerSample != 16 || dataOffset < 0 || dataSize <= 0)
            {
                return null;
            }

            int totalPcmSamples = dataSize / 2;
            int frames = totalPcmSamples / channels;
            if (frames <= 0) return null;

            var samples = new float[totalPcmSamples];
            for (int i = 0; i < totalPcmSamples; i++)
            {
                short pcm = BitConverter.ToInt16(wavBytes, dataOffset + i * 2);
                samples[i] = pcm / 32768f;
            }

            AudioClip clip = AudioClip.Create(clipName ?? "custom_audio", frames, channels, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        #endregion

        #region Cleanup & Runtime WordCard Loading

        public void DeleteMediaFile(string profileId, string fileName)
        {
            string path = ResolveSafeMediaPath(profileId, fileName);
            if (path == null || !File.Exists(path)) return;

            try
            {
                File.Delete(path);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[MediaFileManager] No se pudo borrar archivo '{fileName}': {ex.Message}");
            }
        }

        public void DeleteCardMedia(string profileId, CustomCardRecord record)
        {
            if (record == null || string.IsNullOrWhiteSpace(profileId)) return;
            DeleteMediaFile(profileId, record.imageFileName);
            DeleteMediaFile(profileId, record.voiceAudioFileName);
            DeleteMediaFile(profileId, record.clueAudioFileName);
        }

        public void DeleteProfileMedia(string profileId)
        {
            if (string.IsNullOrWhiteSpace(profileId)) return;
            string dir = GetProfileMediaDirectory(profileId);
            if (!Directory.Exists(dir)) return;

            try
            {
                Directory.Delete(dir, true);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[MediaFileManager] No se pudo borrar carpeta multimedia del perfil '{profileId}': {ex.Message}");
            }
        }

        public static string NormalizeComparisonWord(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
            string decomposed = raw.Trim().Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(decomposed.Length);
            bool lastWasSpace = false;

            for (int i = 0; i < decomposed.Length; i++)
            {
                char c = decomposed[i];
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
                {
                    continue;
                }
                if (char.IsWhiteSpace(c))
                {
                    if (!lastWasSpace)
                    {
                        sb.Append(' ');
                        lastWasSpace = true;
                    }
                    continue;
                }
                sb.Append(char.ToLowerInvariant(c));
                lastWasSpace = false;
            }
            return sb.ToString().Trim();
        }

        public static List<WordCardSO> MergeWithBaseCards(
            List<WordCardSO> baseCards,
            List<WordCardSO> customCards,
            HashSet<string> replacedBaseCardIds,
            WordCategory? categoryFilter = null)
        {
            var result = new List<WordCardSO>();
            var customCategoryWords = new HashSet<string>();

            if (customCards != null)
            {
                for (int i = 0; i < customCards.Count; i++)
                {
                    WordCardSO c = customCards[i];
                    if (c == null) continue;
                    string norm = NormalizeComparisonWord(c.displayWord);
                    if (norm.Length > 0)
                    {
                        customCategoryWords.Add($"{(int)c.category}:{norm}");
                    }
                    if (!categoryFilter.HasValue || c.category == categoryFilter.Value)
                    {
                        result.Add(c);
                    }
                }
            }

            if (baseCards != null)
            {
                for (int i = 0; i < baseCards.Count; i++)
                {
                    WordCardSO b = baseCards[i];
                    if (b == null) continue;
                    if (categoryFilter.HasValue && b.category != categoryFilter.Value) continue;
                    if (replacedBaseCardIds != null && !string.IsNullOrEmpty(b.id) && replacedBaseCardIds.Contains(b.id)) continue;

                    string norm = NormalizeComparisonWord(b.displayWord);
                    if (norm.Length > 0 && customCategoryWords.Contains($"{(int)b.category}:{norm}")) continue;

                    result.Add(b);
                }
            }

            return result;
        }

        public static List<WordCardSO> LoadCustomWordCards(LocalStorageService storage, string profileId)
        {
            return LoadCustomWordCards(storage, profileId, out _);
        }

        public static List<WordCardSO> LoadCustomWordCards(
            LocalStorageService storage,
            string profileId,
            out HashSet<string> replacedBaseCardIds)
        {
            replacedBaseCardIds = new HashSet<string>();
            var result = new List<WordCardSO>();
            if (storage == null || string.IsNullOrWhiteSpace(profileId)) return result;

            CustomCardsStoreData store = storage.LoadCustomCards(profileId);
            if (store.cards == null || store.cards.Count == 0) return result;

            var media = new MediaFileManager(storage.DataDirectory);
            for (int i = 0; i < store.cards.Count; i++)
            {
                CustomCardRecord rec = store.cards[i];
                if (rec == null || string.IsNullOrWhiteSpace(rec.displayWord)) continue;

                if (!string.IsNullOrWhiteSpace(rec.replacesBaseCardId))
                {
                    replacedBaseCardIds.Add(rec.replacesBaseCardId.Trim());
                }

                var card = ScriptableObject.CreateInstance<WordCardSO>();
                card.name = $"Custom_{rec.id}";
                card.id = string.IsNullOrWhiteSpace(rec.id) ? $"custom_{i}" : rec.id;
                card.displayWord = rec.displayWord.Trim();
                card.ttsText = card.displayWord;
                card.category = rec.category;
                card.minStarLevel = StarLevel.OneStar;
                card.isCustom = true;
                card.image = media.LoadSprite(profileId, rec.imageFileName);
                card.voiceClip = media.LoadAudioClip(profileId, rec.voiceAudioFileName);
                card.clueAudioClip = media.LoadAudioClip(profileId, rec.clueAudioFileName);
                card.includeInMagicBoxQuiz = card.image != null && card.clueAudioClip != null;
                result.Add(card);
            }

            return result;
        }

        public static void DestroyRuntimeWordCards(List<WordCardSO> runtimeCards)
        {
            if (runtimeCards == null) return;
            for (int i = 0; i < runtimeCards.Count; i++)
            {
                WordCardSO card = runtimeCards[i];
                if (card == null) continue;

                if (card.image != null)
                {
                    Texture2D tex = card.image.texture;
                    DestroyUnityObject(card.image);
                    DestroyUnityObject(tex);
                }
                DestroyUnityObject(card.voiceClip);
                DestroyUnityObject(card.clueAudioClip);
                DestroyUnityObject(card);
            }
            runtimeCards.Clear();
        }

        private static void WriteBytesAtomic(string targetPath, byte[] bytes)
        {
            string dir = Path.GetDirectoryName(targetPath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            string tmpPath = targetPath + ".tmp";
            File.WriteAllBytes(tmpPath, bytes);
            File.Copy(tmpPath, targetPath, true);
            File.Delete(tmpPath);
        }

        private static void DestroyUnityObject(UnityEngine.Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(obj);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(obj);
            }
        }

        #endregion
    }
}
