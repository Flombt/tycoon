// Ce que le navigateur savait du Mac et qu'Unity ne dit pas : densité de l'écran, fenêtre cachée, mouvements réduits, forme du pointeur.
using System;
using System.Runtime.InteropServices;

namespace Thock
{
    public static class Native
    {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        const string LIB = "/usr/lib/libobjc.A.dylib";
        [DllImport(LIB)] static extern IntPtr objc_getClass(string name);
        [DllImport(LIB)] static extern IntPtr sel_registerName(string name);
        [DllImport(LIB, EntryPoint = "objc_msgSend")] static extern IntPtr Get(IntPtr o, IntPtr sel);
        [DllImport(LIB, EntryPoint = "objc_msgSend")] static extern IntPtr At(IntPtr o, IntPtr sel, ulong i);
        [DllImport(LIB, EntryPoint = "objc_msgSend")] static extern double Real(IntPtr o, IntPtr sel);
        [DllImport(LIB, EntryPoint = "objc_msgSend")] static extern byte Bool(IntPtr o, IntPtr sel);
        static IntPtr S(string n) => sel_registerName(n);
        static IntPtr app, window;
        static IntPtr Window()
        {
            if (window != IntPtr.Zero) return window; app = Get(objc_getClass("NSApplication"), S("sharedApplication")); window = Get(app, S("mainWindow"));
            if (window == IntPtr.Zero) { var list = Get(app, S("windows")); if (list != IntPtr.Zero && (long)Get(list, S("count")) > 0) window = At(list, S("objectAtIndex:"), 0); }
            return window;
        }
        public static float Scale { get { try { var w = Window(); double s = w == IntPtr.Zero ? 0 : Real(w, S("backingScaleFactor")); return s >= 1 && s <= 4 ? (float)s : 1; } catch (Exception) { return 1; } } }
        public static bool Hidden { get { try { Window(); return ((long)Get(app, S("occlusionState")) & 2) == 0; } catch (Exception) { return false; } } }
        public static bool Calm { get { try { return Bool(Get(objc_getClass("NSWorkspace"), S("sharedWorkspace")), S("accessibilityDisplayShouldReduceMotion")) != 0; } catch (Exception) { return false; } } }
        public static void Cursor(string name) { try { Get(Get(objc_getClass("NSCursor"), S(name)), S("set")); } catch (Exception) { } }
        // Dernier défilement au pixel (trackpad) ou par crans (molette) : Unity donne 0,05 par pixel et 1 par cran, le navigateur 1 et 40.
        static bool precise = true;
        public static float WheelPixels { get { try { Window(); var e = Get(app, S("currentEvent")); if (e != IntPtr.Zero && (long)Get(e, S("type")) == 22) precise = Bool(e, S("hasPreciseScrollingDeltas")) != 0; } catch (Exception) { } return precise ? 20 : 40; } }
        public static bool Active { get { Window(); return Bool(app, S("isActive")) != 0; } }
        // Pincement : un observateur d'événements de l'application, écrit comme un bloc Objective-C. Il lit et laisse passer.
        [DllImport("/usr/lib/libSystem.dylib")] static extern IntPtr dlsym(IntPtr handle, string name);
        [DllImport(LIB, EntryPoint = "objc_msgSend")] static extern IntPtr Watch(IntPtr o, IntPtr sel, ulong mask, IntPtr block);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate IntPtr Seen(IntPtr block, IntPtr e);
        [AOT.MonoPInvokeCallback(typeof(Seen))] static IntPtr OnPinch(IntPtr block, IntPtr e) { try { pinch += Real(e, S("magnification")); pinches++; } catch (Exception) { } return e; }
        static readonly Seen seen = OnPinch; static double pinch; public static int pinches; static IntPtr monitor;
        public static bool WatchPinch()
        {
            if (monitor != IntPtr.Zero) return true;
            try
            {
                var isa = dlsym(new IntPtr(-2), "_NSConcreteGlobalBlock"); if (isa == IntPtr.Zero) return false; int w = IntPtr.Size; IntPtr about = Marshal.AllocHGlobal(2 * w), block = Marshal.AllocHGlobal(4 * w);
                Marshal.WriteIntPtr(about, 0, IntPtr.Zero); Marshal.WriteIntPtr(about, w, new IntPtr(4 * w)); Marshal.WriteIntPtr(block, 0, isa); Marshal.WriteInt32(block, w, 1 << 28); Marshal.WriteInt32(block, w + 4, 0); Marshal.WriteIntPtr(block, 2 * w, Marshal.GetFunctionPointerForDelegate(seen)); Marshal.WriteIntPtr(block, 3 * w, about);
                monitor = Watch(objc_getClass("NSEvent"), S("addLocalMonitorForEventsMatchingMask:handler:"), 1UL << 30, block); return monitor != IntPtr.Zero;
            }
            catch (Exception) { return false; }
        }
        public static double TakePinch() { double m = pinch; pinch = 0; return m; }
        // Contrôles : de vrais événements macOS envoyés à notre propre fenêtre, pour vérifier tout le chemin jusqu'à la frappe.
        const string CG = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics";
        [DllImport(CG)] static extern IntPtr CGEventCreateKeyboardEvent(IntPtr source, ushort key, [MarshalAs(UnmanagedType.I1)] bool down);
        [DllImport(CG)] static extern IntPtr CGEventCreateScrollWheelEvent2(IntPtr source, uint unit, uint count, int a, int b, int c);
        [DllImport(LIB, EntryPoint = "objc_msgSend")] static extern IntPtr From(IntPtr o, IntPtr sel, IntPtr a);
        [DllImport(LIB, EntryPoint = "objc_msgSend")] static extern void Post(IntPtr o, IntPtr sel, IntPtr a, byte start);
        [DllImport(CG)] static extern void CGEventSetTimestamp(IntPtr e, ulong ns);
        static double Uptime { get { return Real(Get(objc_getClass("NSProcessInfo"), S("processInfo")), S("systemUptime")); } }
        [DllImport(LIB, EntryPoint = "objc_msgSend")] static extern void Ask(IntPtr o, IntPtr sel, byte yes);
        public static void Activate() { Window(); Ask(app, S("activateIgnoringOtherApps:"), 1); }
        // Un événement fabriqué n'a pas d'heure : Unity le croirait plus ancien que le précédent et n'en retiendrait pas l'état.
        static IntPtr Dated(IntPtr e) { CGEventSetTimestamp(e, (ulong)(Uptime * 1e9)); var n = From(objc_getClass("NSEvent"), S("eventWithCGEvent:"), e); Lag = Uptime - Real(n, S("timestamp")); return n; }
        public static double Lag;
        [DllImport(CG)] static extern IntPtr CGEventCreate(IntPtr source); [DllImport(CG)] static extern void CGEventSetType(IntPtr e, uint type);
        [DllImport(CG)] static extern void CGEventSetIntegerValueField(IntPtr e, uint field, long v); [DllImport(CG)] static extern void CGEventSetDoubleValueField(IntPtr e, uint field, double v);
        // Même suite qu'un vrai geste : 29 = geste, 110 = nature (8 : zoom), 113 = grossissement, 132 = phase
        public static long SendPinch(double by, int phase) { Window(); var e = CGEventCreate(IntPtr.Zero); CGEventSetType(e, 29); CGEventSetIntegerValueField(e, 110, 8); CGEventSetIntegerValueField(e, 132, phase); CGEventSetDoubleValueField(e, 113, by); var n = Dated(e); Post(app, S("postEvent:atStart:"), n, 0); return (long)Get(n, S("type")); }
        public static void Minimize(bool on) { From(Window(), S(on ? "miniaturize:" : "deminiaturize:"), IntPtr.Zero); }
        public static void HideApp(bool on) { Window(); if (on) From(app, S("hide:"), IntPtr.Zero); else Get(app, S("unhideWithoutActivation")); }
        // Pour l'essai du gel : un coin de la fenêtre dépasse en bas à droite du bureau courant, devant les autres, sans prendre le clavier.
        // macOS la tient alors pour visible, même quand la personne travaille dans une application en plein écran.
        [DllImport(LIB, EntryPoint = "objc_msgSend")] static extern void Place(IntPtr o, IntPtr sel, double x, double y);
        [DllImport(LIB, EntryPoint = "objc_msgSend")] static extern IntPtr Set(IntPtr o, IntPtr sel, long v);
        [DllImport(CG)] static extern UIntPtr CGDisplayPixelsWide(uint display);
        public static void Front() { var w = Window(); Set(app, S("setActivationPolicy:"), 1); Set(w, S("setCollectionBehavior:"), 1 | 256); Peek(true); Get(w, S("orderFrontRegardless")); }
        public static void Peek(bool on) { Place(Window(), S("setFrameOrigin:"), (ulong)CGDisplayPixelsWide(CGMainDisplayID()) + (on ? -90.0 : 60), -780); }   // non : tout entière hors de l'écran, comme recouverte
        public static void SendKey(int key, bool down) { Window(); Post(app, S("postEvent:atStart:"), Dated(CGEventCreateKeyboardEvent(IntPtr.Zero, (ushort)key, down)), 0); }
        [StructLayout(LayoutKind.Sequential)] struct Point { public double x, y; }
        [DllImport(CG)] static extern void CGEventSetLocation(IntPtr e, Point p);
        [DllImport(CG)] static extern uint CGMainDisplayID();
        [DllImport(CG)] static extern UIntPtr CGDisplayPixelsHigh(uint display);
        // unité 0 : pixels (trackpad), 1 : crans (molette). Le point visé est donné depuis le bas gauche de la fenêtre.
        public static void SendWheel(int amount, uint unit) { var w = Window(); var e = CGEventCreateScrollWheelEvent2(IntPtr.Zero, unit, 1, amount, 0, 0); CGEventSetLocation(e, new Point { x = 200, y = (ulong)CGDisplayPixelsHigh(CGMainDisplayID()) - 600.0 }); From(w, S("sendEvent:"), Dated(e)); }
#else
        public static float Scale => 1; public static bool Hidden => false; public static float WheelPixels => 20; public static bool Active => true; public static bool Calm => false; public static void Cursor(string name) { } public static double Lag; public static void Activate() { } public static void SendKey(int key, bool down) { } public static void SendWheel(int amount, uint unit) { } public static int pinches; public static bool WatchPinch() => false; public static double TakePinch() => 0; public static long SendPinch(double by, int phase) => 0; public static void Minimize(bool on) { } public static void HideApp(bool on) { } public static void Front() { } public static void Peek(bool on) { }
#endif
    }
}
