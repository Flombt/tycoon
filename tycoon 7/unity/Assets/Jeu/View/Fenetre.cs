// La fenêtre de macOS : cachée ou non, finesse de l'écran, réglage « Réduire les animations ». Ce que le navigateur donnait tout seul.
using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace ClesEnMain
{
    public static class Fenetre
    {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        const string LIB = "/usr/lib/libobjc.A.dylib";
        [DllImport(LIB)] static extern IntPtr objc_getClass(string nom);
        [DllImport(LIB)] static extern IntPtr sel_registerName(string nom);
        [DllImport(LIB, EntryPoint = "objc_msgSend")] static extern IntPtr Dire(IntPtr objet, IntPtr message);
        [DllImport(LIB, EntryPoint = "objc_msgSend")] static extern byte Vrai(IntPtr objet, IntPtr message);
        static IntPtr Un(string classe, string message) => Dire(objc_getClass(classe), sel_registerName(message));
        // NSApplicationOcclusionStateVisible : au moins un bout de fenêtre se voit.
        public static bool Cachee { get { try { return ((long)Dire(Un("NSApplication", "sharedApplication"), sel_registerName("occlusionState")) & 2) == 0; } catch (Exception) { return false; } } }
        public static bool Calme { get { try { return Vrai(Un("NSWorkspace", "sharedWorkspace"), sel_registerName("accessibilityDisplayShouldReduceMotion")) != 0; } catch (Exception) { return false; } } }
        // Pincement du trackpad : macOS le donne à l'application, Unity ne le transmet pas. Un observateur d'événements, écrit comme un bloc Objective-C, le lit et le laisse passer.
        [DllImport(LIB, EntryPoint = "objc_msgSend")] static extern double Reel(IntPtr objet, IntPtr message);
        [DllImport(LIB, EntryPoint = "objc_msgSend")] static extern IntPtr Observer(IntPtr objet, IntPtr message, ulong masque, IntPtr bloc);
        [DllImport("/usr/lib/libSystem.dylib")] static extern IntPtr dlsym(IntPtr ou, string nom);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate IntPtr Vu(IntPtr bloc, IntPtr e);
        [AOT.MonoPInvokeCallback(typeof(Vu))] static IntPtr Pince(IntPtr bloc, IntPtr e) { try { pince += Reel(e, sel_registerName("magnification")); } catch (Exception) { } return e; }
        static readonly Vu vu = Pince; static double pince; static IntPtr observateur;
        public static void Ecouter()
        {
            if (observateur != IntPtr.Zero) return;
            try
            {
                IntPtr isa = dlsym(new IntPtr(-2), "_NSConcreteGlobalBlock"); if (isa == IntPtr.Zero) return; int m = IntPtr.Size; IntPtr fiche = Marshal.AllocHGlobal(2 * m), bloc = Marshal.AllocHGlobal(4 * m);
                Marshal.WriteIntPtr(fiche, 0, IntPtr.Zero); Marshal.WriteIntPtr(fiche, m, new IntPtr(4 * m));
                Marshal.WriteIntPtr(bloc, 0, isa); Marshal.WriteInt32(bloc, m, 1 << 28); Marshal.WriteInt32(bloc, m + 4, 0); Marshal.WriteIntPtr(bloc, 2 * m, Marshal.GetFunctionPointerForDelegate(vu)); Marshal.WriteIntPtr(bloc, 3 * m, fiche);
                observateur = Observer(objc_getClass("NSEvent"), sel_registerName("addLocalMonitorForEventsMatchingMask:handler:"), 1UL << 30, bloc);
            }
            catch (Exception) { }
        }
        // Grossissement reçu depuis le dernier appel : 0,1 pour des doigts écartés de 10 %.
        public static double Pincement() { double g = pince; pince = 0; return g; }
        // Essais : un vrai événement macOS envoyé à notre propre application. 29 = geste, 110 = nature (8 : zoom), 113 = grossissement, 132 = phase.
        const string CG = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics";
        [DllImport(CG)] static extern IntPtr CGEventCreate(IntPtr source);
        [DllImport(CG)] static extern void CGEventSetType(IntPtr e, uint type);
        [DllImport(CG)] static extern void CGEventSetTimestamp(IntPtr e, ulong ns);
        [DllImport(CG)] static extern void CGEventSetIntegerValueField(IntPtr e, uint champ, long v);
        [DllImport(CG)] static extern void CGEventSetDoubleValueField(IntPtr e, uint champ, double v);
        [DllImport(LIB, EntryPoint = "objc_msgSend")] static extern IntPtr Depuis(IntPtr objet, IntPtr message, IntPtr a);
        [DllImport(LIB, EntryPoint = "objc_msgSend")] static extern void Poster(IntPtr objet, IntPtr message, IntPtr e, byte devant);
        public static void FauxPincement(double de, int phase)
        {
            IntPtr e = CGEventCreate(IntPtr.Zero); CGEventSetType(e, 29); CGEventSetIntegerValueField(e, 110, 8); CGEventSetIntegerValueField(e, 132, phase); CGEventSetDoubleValueField(e, 113, de);
            CGEventSetTimestamp(e, (ulong)(Reel(Un("NSProcessInfo", "processInfo"), sel_registerName("systemUptime")) * 1e9));
            Poster(Un("NSApplication", "sharedApplication"), sel_registerName("postEvent:atStart:"), Depuis(objc_getClass("NSEvent"), sel_registerName("eventWithCGEvent:"), e), 0);
        }
#else
        public static bool Cachee => false;
        public static bool Calme => false;
        public static void Ecouter() { }
        public static double Pincement() => 0;
        public static void FauxPincement(double de, int phase) { }
#endif
        // Points physiques par point d'écran : 2 sur un écran Retina.
        public static float Finesse => Screen.dpi >= 180 ? 2 : 1;
    }
}
