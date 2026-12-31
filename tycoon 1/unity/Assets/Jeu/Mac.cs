// Ce que le navigateur savait de la fenêtre et qu'Unity ne dit pas : cachée ou non, points ou pixels, mouvements réduits, titre.
using System;
using System.Runtime.InteropServices;

namespace Usine
{
    public static class Mac
    {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        const string Objc = "/usr/lib/libobjc.A.dylib";
        [DllImport(Objc)] static extern IntPtr objc_getClass(string name);
        [DllImport(Objc)] static extern IntPtr sel_registerName(string name);
        [DllImport(Objc, EntryPoint = "objc_msgSend")] static extern IntPtr Send(IntPtr self, IntPtr op);
        [DllImport(Objc, EntryPoint = "objc_msgSend")] static extern double SendDouble(IntPtr self, IntPtr op);
        [DllImport(Objc, EntryPoint = "objc_msgSend")] static extern byte SendBool(IntPtr self, IntPtr op);
        [DllImport(Objc, EntryPoint = "objc_msgSend")] static extern void SendInt(IntPtr self, IntPtr op, byte a);
        [DllImport(Objc, EntryPoint = "objc_msgSend")] static extern IntPtr Send(IntPtr self, IntPtr op, IntPtr a);
        [DllImport(Objc, EntryPoint = "objc_msgSend")] static extern IntPtr Send(IntPtr self, IntPtr op, [MarshalAs(UnmanagedType.LPUTF8Str)] string a);
        static IntPtr Op(string s) => sel_registerName(s);
        static readonly IntPtr occlusion = Op("occlusionState"), backing = Op("backingScaleFactor"), windows = Op("windows"), first = Op("firstObject");
        static readonly IntPtr app = Send(objc_getClass("NSApplication"), Op("sharedApplication"));
        static IntPtr Window => Send(Send(app, windows), first);

        public static bool Hidden => ((long)Send(app, occlusion) & 2) == 0;
        public static double Ratio { get { var w = Window; double r = w == IntPtr.Zero ? 0 : SendDouble(w, backing); return r >= 1 ? r : 1; } }
        public static bool ReducedMotion => SendBool(Send(objc_getClass("NSWorkspace"), Op("sharedWorkspace")), Op("accessibilityDisplayShouldReduceMotion")) != 0;
        // Passer devant les autres applications (l'épreuve en a besoin : sans le premier plan, Unity ignore souris et clavier).
        public static void Front() => SendInt(app, Op("activateIgnoringOtherApps:"), 1);
        // La main sur ce qui se touche, comme dans un navigateur.
        static readonly IntPtr cursors = objc_getClass("NSCursor"), hand = Send(cursors, Op("pointingHandCursor")), arrow = Send(cursors, Op("arrowCursor")), set = Op("set"), current = Op("currentCursor");
        public static bool Hand { get => Send(cursors, current) == hand; set => Send(value ? hand : arrow, Mac.set); }
        // Écartement des doigts sur le pavé tactile : Unity ne le transmet pas, l'évènement en cours si.
        static readonly IntPtr happening = Op("currentEvent"), kind = Op("type"), when = Op("timestamp"), magnification = Op("magnification"); static double pinched;
        public static double Pinch()
        {
            var e = Send(app, happening); if (e == IntPtr.Zero || (long)Send(e, kind) != 30) return 0;                       // 30 : NSEventTypeMagnify
            double t = SendDouble(e, when); if (t == pinched) return 0; pinched = t; return SendDouble(e, magnification);
        }
        public static void Title(string text) { var w = Window; if (w != IntPtr.Zero) Send(w, Op("setTitle:"), Send(objc_getClass("NSString"), Op("stringWithUTF8String:"), text)); }
#else
        public static bool Hidden => false;
        public static double Ratio => Math.Max(1, Math.Round(UnityEngine.Screen.dpi / 110));
        public static bool ReducedMotion => false;
        public static void Front() { }
        public static bool Hand { get => false; set { } }
        public static double Pinch() => 0;
        public static void Title(string text) { }
#endif
    }
}
