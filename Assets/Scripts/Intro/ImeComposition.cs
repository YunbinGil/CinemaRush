#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
using System;
using System.Runtime.InteropServices;
#endif

namespace CinemaRush.Intro
{
    /// <summary>
    /// 조합 중인 글자를 버린다. Unity에는 이 기능이 없고 IME를 꺼도 조합이 남아서 Windows에 직접 요청한다.
    /// 다른 플랫폼에서는 아무것도 하지 않는다.
    /// </summary>
    internal static class ImeComposition
    {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        private const uint NotifyCompositionString = 0x0015; // NI_COMPOSITIONSTR
        private const uint CancelComposition = 0x0004;       // CPS_CANCEL

        [DllImport("user32.dll")] private static extern IntPtr GetFocus();
        [DllImport("imm32.dll")] private static extern IntPtr ImmGetContext(IntPtr window);
        [DllImport("imm32.dll")] private static extern bool ImmNotifyIME(IntPtr context, uint action, uint index, uint value);
        [DllImport("imm32.dll")] private static extern bool ImmReleaseContext(IntPtr window, IntPtr context);

        public static void Cancel()
        {
            IntPtr window = GetFocus();
            IntPtr context = ImmGetContext(window);
            if (context == IntPtr.Zero) return;
            ImmNotifyIME(context, NotifyCompositionString, CancelComposition, 0);
            ImmReleaseContext(window, context);
        }
#else
        public static void Cancel() { }
#endif
    }
}
