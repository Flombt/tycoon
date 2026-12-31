using System;
using System.Runtime.InteropServices;

namespace Vallee
{
    // Ce que le navigateur savait du Mac et qu'Unity ne dit pas : densité de l'écran, fenêtre cachée, mouvements réduits.
    public static class Native
    {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        const string LIB = "/usr/lib/libobjc.A.dylib";
        [DllImport(LIB)] static extern IntPtr objc_getClass(string name);
        [DllImport(LIB)] static extern IntPtr sel_registerName(string name);
        [DllImport(LIB, EntryPoint = "objc_msgSend")] static extern IntPtr Get(IntPtr o, IntPtr what);
        [DllImport(LIB, EntryPoint = "objc_msgSend")] static extern IntPtr At(IntPtr o, IntPtr what, ulong i);
        [DllImport(LIB, EntryPoint = "objc_msgSend")] static extern double Real(IntPtr o, IntPtr what);
        [DllImport(LIB, EntryPoint = "objc_msgSend")] static extern byte Bool(IntPtr o, IntPtr what);
        static IntPtr S(string n) => sel_registerName(n);
        static IntPtr App => Get(objc_getClass("NSApplication"), S("sharedApplication"));
        static IntPtr Window()
        {
            IntPtr w = Get(App, S("mainWindow")), all;
            return w != IntPtr.Zero ? w : (all = Get(App, S("windows"))) != IntPtr.Zero && (long)Get(all, S("count")) > 0 ? At(all, S("objectAtIndex:"), 0) : IntPtr.Zero;
        }
        // devicePixelRatio
        public static float Density { get { try { var w = Window(); double d = w == IntPtr.Zero ? 1 : Real(w, S("backingScaleFactor")); return d >= 1 && d <= 4 ? (float)d : 1; } catch (Exception) { return 1; } } }
        // document.hidden : fenêtre réduite ou entièrement recouverte
        public static bool Hidden { get { try { return ((long)Get(App, S("occlusionState")) & 2) == 0; } catch (Exception) { return false; } } }
        // prefers-reduced-motion
        public static bool Calm { get { try { return Bool(Get(objc_getClass("NSWorkspace"), S("sharedWorkspace")), S("accessibilityDisplayShouldReduceMotion")) != 0; } catch (Exception) { return false; } } }
        // Le dernier défilement venait-il d'un pavé tactile (au pixel) ou d'une molette (par crans) ? Unity donne 0,05 par pixel et 1 par cran,
        // que son interface multiplie par 3 ; le navigateur, 1 par pixel et 40 par cran. Repris de tycoon 4.
        static bool precise = true;
        public static double WheelPixels { get { try { var e = Get(App, S("currentEvent")); if (e != IntPtr.Zero && (long)Get(e, S("type")) == 22) precise = Bool(e, S("hasPreciseScrollingDeltas")) != 0; } catch (Exception) { } return (precise ? 20 : 40) / 3.0; } }
        // Pincement : un observateur d'évènements de l'application, écrit comme un bloc Objective-C. Il lit et laisse passer.
        [DllImport("/usr/lib/libSystem.dylib")] static extern IntPtr dlsym(IntPtr handle, string name);
        [DllImport(LIB, EntryPoint = "objc_msgSend")] static extern IntPtr Watch(IntPtr o, IntPtr what, ulong mask, IntPtr block);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate IntPtr Seen(IntPtr block, IntPtr e);
        [AOT.MonoPInvokeCallback(typeof(Seen))] static IntPtr OnPinch(IntPtr block, IntPtr e) { try { pinch += Real(e, S("magnification")); pinches++; } catch (Exception) { } return e; }
        static readonly Seen seen = OnPinch;
        static double pinch;
        static IntPtr monitor;
        public static int pinches;
        public static bool WatchPinch()
        {
            if (monitor != IntPtr.Zero) return true;
            try
            {
                var isa = dlsym(new IntPtr(-2), "_NSConcreteGlobalBlock");
                if (isa == IntPtr.Zero) return false;
                int w = IntPtr.Size;
                IntPtr about = Marshal.AllocHGlobal(2 * w), block = Marshal.AllocHGlobal(4 * w);
                Marshal.WriteIntPtr(about, 0, IntPtr.Zero); Marshal.WriteIntPtr(about, w, new IntPtr(4 * w));
                Marshal.WriteIntPtr(block, 0, isa); Marshal.WriteInt32(block, w, 1 << 28); Marshal.WriteInt32(block, w + 4, 0);
                Marshal.WriteIntPtr(block, 2 * w, Marshal.GetFunctionPointerForDelegate(seen)); Marshal.WriteIntPtr(block, 3 * w, about);
                monitor = Watch(objc_getClass("NSEvent"), S("addLocalMonitorForEventsMatchingMask:handler:"), 1UL << 30, block);
                return monitor != IntPtr.Zero;
            }
            catch (Exception) { return false; }
        }
        public static double TakePinch() { double m = pinch; pinch = 0; return m; }
        // Pour le scénario : la même suite d'évènements qu'un vrai geste, envoyée à notre seule application. 29 = geste, 110 = nature (8 : zoom), 113 = grossissement, 132 = phase.
        const string CG = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics";
        [DllImport(CG)] static extern IntPtr CGEventCreate(IntPtr source);
        [DllImport(CG)] static extern void CGEventSetType(IntPtr e, uint type);
        [DllImport(CG)] static extern void CGEventSetTimestamp(IntPtr e, ulong ns);
        [DllImport(CG)] static extern void CGEventSetIntegerValueField(IntPtr e, uint field, long v);
        [DllImport(CG)] static extern void CGEventSetDoubleValueField(IntPtr e, uint field, double v);
        [DllImport(LIB, EntryPoint = "objc_msgSend")] static extern IntPtr From(IntPtr o, IntPtr what, IntPtr a);
        [DllImport(LIB, EntryPoint = "objc_msgSend")] static extern void Post(IntPtr o, IntPtr what, IntPtr a, byte start);
        public static void SendPinch(double by, int phase)
        {
            var e = CGEventCreate(IntPtr.Zero);
            CGEventSetType(e, 29); CGEventSetIntegerValueField(e, 110, 8); CGEventSetIntegerValueField(e, 132, phase); CGEventSetDoubleValueField(e, 113, by);
            CGEventSetTimestamp(e, (ulong)(Real(Get(objc_getClass("NSProcessInfo"), S("processInfo")), S("systemUptime")) * 1e9));
            Post(App, S("postEvent:atStart:"), From(objc_getClass("NSEvent"), S("eventWithCGEvent:"), e), 0);
        }
#else
        public static double WheelPixels => 40 / 3.0;
        public static int pinches;
        public static bool WatchPinch() => false;
        public static double TakePinch() => 0;
        public static void SendPinch(double by, int phase) { }
        public static float Density => UnityEngine.Screen.dpi >= 180 ? 2 : 1;
        public static bool Hidden => false;
        public static bool Calm => false;
#endif
    }
}
