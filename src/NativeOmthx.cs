using System;
using System.Runtime.InteropServices;

namespace omtplugin
{
    // OMT-HX (omthx.dll on Windows, libomthx.so on Linux): hardware HEVC/H.264 inside OMT.
    // Plain OMT keeps using libomtnet; only the Hx mode goes through this C API.
    internal static class NativeOmthx
    {
        public const int ModeFull = 0;
        public const int ModeHx = 1;
        public const int QualityLow = 0;
        public const int QualityMedium = 1;
        public const int QualityHigh = 2;
        public const int CodecHevc = 0;
        public const int CodecH264 = 1;
        public const int PixelBgra = 0;
        public const int PixelUyvy = 1;

        [StructLayout(LayoutKind.Sequential)]
        public struct VideoFormat
        {
            public int Width;
            public int Height;
            public int FpsN;
            public int FpsD;
            public int Alpha;
        }

        private const string Dll = "omthx";

        [DllImport("kernel32", CharSet = CharSet.Unicode)]
        private static extern IntPtr GetModuleHandleW(string name);

        [DllImport("kernel32", CharSet = CharSet.Unicode)]
        private static extern uint GetModuleFileNameW(IntPtr module, System.Text.StringBuilder path, int size);

        [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr LoadLibraryExW(string path, IntPtr file, uint flags);

        private const uint LoadWithAlteredSearchPath = 0x00000008;

        // .NET looks for a bare DllImport name in OBS's own folder, not this plugin's. Load omthx.dll from
        // beside this module first, with its dependencies (libomt, libvmx, FFmpeg) looked for there too; a later
        // DllImport("omthx") then finds the module already loaded.
        static NativeOmthx()
        {
            if (!OperatingSystem.IsWindows()) return;
            try
            {
                IntPtr module = GetModuleHandleW("omtplugin.dll");
                var modulePath = new System.Text.StringBuilder(1024);
                if (module == IntPtr.Zero || GetModuleFileNameW(module, modulePath, modulePath.Capacity) == 0) return;
                string? dir = Path.GetDirectoryName(modulePath.ToString());
                if (dir == null) return;
                string library = Path.Combine(dir, "omthx.dll");
                if (!File.Exists(library)) return;
                if (LoadLibraryExW(library, IntPtr.Zero, LoadWithAlteredSearchPath) == IntPtr.Zero)
                {
                    libomtnet.OMTLogging.Write("NativeOmthx: cannot load " + library + " (error " +
                        System.Runtime.InteropServices.Marshal.GetLastWin32Error() + ")", "OMTOutput");
                }
            }
            catch (Exception ex)
            {
                libomtnet.OMTLogging.Write(ex.ToString(), "OMTOutput");
            }
        }

        // HX needs the native library, which ships for Windows and Linux; macOS is plain OMT for now.
        public static bool Available => OperatingSystem.IsWindows() || OperatingSystem.IsLinux();

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr omthx_c_error();

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr omthx_c_sender_open([MarshalAs(UnmanagedType.LPUTF8Str)] string name, int mode,
            int quality, int codec);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        private static extern void omthx_c_sender_close(IntPtr sender);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        private static extern int omthx_c_sender_video(IntPtr sender, ref VideoFormat format, int pixelFormat,
            IntPtr data, int stride, int premultiplied, long timestamp);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        private static extern int omthx_c_sender_video_nv12(IntPtr sender, ref VideoFormat format, IntPtr y, int yStride,
            IntPtr uv, int uvStride, int fullRange, long timestamp);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        private static extern int omthx_c_sender_audio(IntPtr sender, IntPtr planar, int sampleRate, int channels,
            int samplesPerChannel, long timestamp);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        private static extern void omthx_c_sender_keyframe(IntPtr sender);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr omthx_c_sender_address(IntPtr sender);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        private static extern int omthx_c_probe([MarshalAs(UnmanagedType.LPUTF8Str)] string address, int timeoutMs,
            out VideoFormat format, out int mode, out int codec);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr omthx_c_receiver_open([MarshalAs(UnmanagedType.LPUTF8Str)] string address, int preview);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        private static extern void omthx_c_receiver_close(IntPtr receiver);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        private static extern int omthx_c_receiver_video(IntPtr receiver, int timeoutMs, out VideoFormat format,
            out int premultiplied, out IntPtr bgra, out long timestamp);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr omthx_c_receiver_open_nv12([MarshalAs(UnmanagedType.LPUTF8Str)] string address,
            int preview);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        private static extern int omthx_c_receiver_video_nv12(IntPtr receiver, int timeoutMs, out VideoFormat format,
            out IntPtr y, out IntPtr uv, out int stride, out long timestamp);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        private static extern int omthx_c_receiver_audio(IntPtr receiver, int timeoutMs, out IntPtr planar,
            out int sampleRate, out int channels, out int samplesPerChannel, out long timestamp);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        private static extern void omthx_c_receiver_tally(IntPtr receiver, int preview, int program);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        private static extern void omthx_c_receiver_keyframe(IntPtr receiver);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr omthx_c_receiver_decoder(IntPtr receiver);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        private static extern int omthx_c_receiver_mode(IntPtr receiver);

        [StructLayout(LayoutKind.Sequential)]
        public struct ReceiverCounters
        {
            public int Mode;
            public int Codec;
            public ulong FramesReceived;
            public ulong FramesDiscarded;
            public ulong BytesReceived;
            public double DecodeMs;
        }

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        private static extern int omthx_c_receiver_get_counters(IntPtr receiver, out ReceiverCounters counters);

        public static bool ReceiverGetCounters(IntPtr receiver, out ReceiverCounters counters) =>
            omthx_c_receiver_get_counters(receiver, out counters) != 0;

        // The folder this plugin's DLLs live in. AppContext.BaseDirectory is the host exe's folder for a
        // NativeAOT plugin, so it cannot be used to find the sidecar DLLs.
        public static string ModuleDirectory()
        {
            try
            {
                IntPtr module = GetModuleHandleW("omtplugin.dll");
                var path = new System.Text.StringBuilder(1024);
                if (module != IntPtr.Zero && GetModuleFileNameW(module, path, path.Capacity) > 0)
                {
                    string? dir = Path.GetDirectoryName(path.ToString());
                    if (dir != null) return dir;
                }
            }
            catch (Exception) { }
            return AppContext.BaseDirectory;
        }

        public static string Error()
        {
            try
            {
                return Marshal.PtrToStringUTF8(omthx_c_error()) ?? "";
            }
            catch (Exception)
            {
                return "";
            }
        }

        // libomt cannot probe a sender in its own process (the probe times out and reads Full), so remember the
        // HX senders this process opened and answer for them without probing.
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<IntPtr, string> ownSenders = new();

        public static IntPtr SenderOpen(string name, int mode, int quality, int codec)
        {
            IntPtr sender = omthx_c_sender_open(name, mode, quality, codec);
            if (sender != IntPtr.Zero && mode == ModeHx) ownSenders[sender] = SenderAddress(sender);
            return sender;
        }

        public static void SenderClose(IntPtr sender)
        {
            ownSenders.TryRemove(sender, out _);
            omthx_c_sender_close(sender);
        }

        public static int SenderVideo(IntPtr sender, ref VideoFormat format, int pixelFormat, IntPtr data, int stride,
            bool premultiplied, long timestamp) =>
            omthx_c_sender_video(sender, ref format, pixelFormat, data, stride, premultiplied ? 1 : 0, timestamp);

        public static int SenderVideoNv12(IntPtr sender, ref VideoFormat format, IntPtr y, int yStride, IntPtr uv,
            int uvStride, bool fullRange, long timestamp) =>
            omthx_c_sender_video_nv12(sender, ref format, y, yStride, uv, uvStride, fullRange ? 1 : 0, timestamp);

        public static int SenderAudio(IntPtr sender, IntPtr planar, int sampleRate, int channels, int samples,
            long timestamp) =>
            omthx_c_sender_audio(sender, planar, sampleRate, channels, samples, timestamp);

        public static void SenderKeyframe(IntPtr sender) => omthx_c_sender_keyframe(sender);

        public static string SenderAddress(IntPtr sender) =>
            Marshal.PtrToStringUTF8(omthx_c_sender_address(sender)) ?? "";

        public static IntPtr ReceiverOpen(string address, bool preview = false) =>
            omthx_c_receiver_open(address, preview ? 1 : 0);

        // The decoder's own NV12 picture: no colour conversion and a third of the bytes to copy into OBS.
        public static IntPtr ReceiverOpenNv12(string address, bool preview = false) =>
            omthx_c_receiver_open_nv12(address, preview ? 1 : 0);

        public static int ReceiverVideoNv12(IntPtr receiver, int timeoutMs, out VideoFormat format, out IntPtr y,
            out IntPtr uv, out int stride, out long timestamp) =>
            omthx_c_receiver_video_nv12(receiver, timeoutMs, out format, out y, out uv, out stride, out timestamp);

        // One probe for the mode and whether the source carries alpha. known is false when nothing answered (the
        // caller then reads it as plain OMT, and must not assume a pixel layout either).
        public static bool ProbeSource(string address, int timeoutMs, out int mode, out bool alpha)
        {
            mode = ModeFull;
            alpha = false;
            try
            {
                foreach (string own in ownSenders.Values)
                {
                    if (string.Equals(own, address, StringComparison.OrdinalIgnoreCase))
                    {
                        mode = ModeHx;
                        return false;  // known sender without a probe: alpha unknown, so keep BGRA
                    }
                }
                if (omthx_c_probe(address, timeoutMs, out VideoFormat format, out mode, out _) == 1)
                {
                    alpha = format.Alpha != 0;
                    return true;
                }
            }
            catch (Exception)
            {
            }
            return false;
        }

        // What the selected source sends. A source that does not answer in time is treated as plain OMT,
        // the path that has always worked without the native library.
        public static int DetectMode(string address, int timeoutMs = 1500)
        {
            try
            {
                foreach (string own in ownSenders.Values)
                {
                    if (string.Equals(own, address, StringComparison.OrdinalIgnoreCase)) return ModeHx;
                }
                return omthx_c_probe(address, timeoutMs, out _, out int mode, out _) == 1 ? mode : ModeFull;
            }
            catch (Exception)
            {
                return ModeFull;
            }
        }

        public static void ReceiverClose(IntPtr receiver) => omthx_c_receiver_close(receiver);

        public static int ReceiverVideo(IntPtr receiver, int timeoutMs, out VideoFormat format,
            out bool premultiplied, out IntPtr bgra, out long timestamp)
        {
            int ok = omthx_c_receiver_video(receiver, timeoutMs, out format, out int premul, out bgra, out timestamp);
            premultiplied = premul != 0;
            return ok;
        }

        public static int ReceiverAudio(IntPtr receiver, int timeoutMs, out IntPtr planar, out int sampleRate,
            out int channels, out int samples, out long timestamp) =>
            omthx_c_receiver_audio(receiver, timeoutMs, out planar, out sampleRate, out channels, out samples,
                out timestamp);

        public static void ReceiverTally(IntPtr receiver, bool preview, bool program) =>
            omthx_c_receiver_tally(receiver, preview ? 1 : 0, program ? 1 : 0);

        public static void ReceiverKeyframe(IntPtr receiver) => omthx_c_receiver_keyframe(receiver);

        // What the source sent in the last frame received.
        public static int ReceiverMode(IntPtr receiver) => omthx_c_receiver_mode(receiver);

        public static string ReceiverDecoder(IntPtr receiver) =>
            Marshal.PtrToStringUTF8(omthx_c_receiver_decoder(receiver)) ?? "";
    }
}